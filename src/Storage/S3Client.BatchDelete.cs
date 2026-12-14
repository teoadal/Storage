using Storage.Utils;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Storage;

/// <summary>
/// Функции пакетного удаления объектов.
/// </summary>
public sealed partial class S3Client
{
	private const int MaxDeleteBatchSize = 1000;

	/// <summary>
	/// Пакетно удаляет объекты из S3-хранилища (до 1000 ключей за один HTTP-запрос).
	/// </summary>
	/// <param name="fileNames">Список имён файлов для удаления.</param>
	/// <param name="ct">Токен отмены операции.</param>
	/// <returns>Результат пакетного удаления.</returns>
	public Task<BatchDeleteResult> DeleteFiles(IEnumerable<string> fileNames, CancellationToken ct = default)
	{
		ArgumentNullException.ThrowIfNull(fileNames);
		return DeleteFilesCore(fileNames, ct);
	}

	private async Task<BatchDeleteResult> DeleteFilesCore(IEnumerable<string> fileNames, CancellationToken ct)
	{
		var keys = fileNames as IReadOnlyList<string> ?? fileNames.ToArray();
		if (keys.Count == 0)
		{
			return new BatchDeleteResult();
		}

		// Оптимизация: если ключей <= 1000 (самый частый случай), не аллоцируем промежуточные списки.
		if (keys.Count <= MaxDeleteBatchSize)
		{
			return await DeleteBatch(keys, 0, keys.Count, ct).ConfigureAwait(false);
		}

		var deleted = _deleteMode == BatchDeleteMode.Verbose ? new List<string>(keys.Count) : null;
		var errors = new List<BatchDeleteError>();

		for (var start = 0; start < keys.Count; start += MaxDeleteBatchSize)
		{
			var end = Math.Min(start + MaxDeleteBatchSize, keys.Count);
			var batchResult = await DeleteBatch(keys, start, end, ct).ConfigureAwait(false);

			if (deleted is not null && batchResult.Deleted.Count > 0)
			{
				deleted.AddRange(batchResult.Deleted);
			}

			if (batchResult.Errors.Count > 0)
			{
				errors.AddRange(batchResult.Errors);
			}
		}

		return new BatchDeleteResult
		{
			Deleted = deleted is not null ? deleted.ToArray() : [],
			Errors = errors.Count > 0 ? errors.ToArray() : []
		};
	}

	private async Task<BatchDeleteResult> DeleteBatch(IReadOnlyList<string> keys, int start, int end, CancellationToken ct)
	{
		var url = $"{_bucket}?delete";
		var xmlBody = BuildDeleteXml(keys, start, end);

		var byteCount = Encoding.UTF8.GetByteCount(xmlBody);
		var payloadBytes = ArrayPool.Rent<byte>(byteCount);

		try
		{
			var (request, payloadHash) = BuildDeleteRequest(url, xmlBody, payloadBytes);
			using (request)
			{
				using var response = await Send(request, payloadHash, ct).ConfigureAwait(false);
				if (response.StatusCode != HttpStatusCode.OK)
				{
					Errors.UnexpectedResult(response);
				}

				await using var responseStream = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
				var (deleted, errs) = ParseDeleteResult(responseStream, _deleteMode);

				return new BatchDeleteResult
				{
					Deleted = deleted,
					Errors = errs
				};
			}
		}
		finally
		{
			ArrayPool.Return(payloadBytes);
		}
	}

	private (HttpRequestMessage Request, string PayloadHash) BuildDeleteRequest(string url, string xmlBody, byte[] payloadBytes)
	{
		var encodedLength = Encoding.UTF8.GetBytes(xmlBody, payloadBytes);
		var payloadSpan = payloadBytes.AsSpan(0, encodedLength);

		var md5Hash = MD5.HashData(payloadSpan);
		var payloadHash = HashHelper.GetPayloadHash(payloadSpan, ArrayPool);

		var request = new HttpRequestMessage(HttpMethod.Post, new Uri(url, UriKind.Absolute));
		var content = new ByteArrayContent(payloadBytes, 0, encodedLength);
		content.Headers.ContentType = new MediaTypeHeaderValue("application/xml") { CharSet = "utf-8" };
		content.Headers.ContentMD5 = md5Hash;
		request.Content = content;

		return (request, payloadHash);
	}

	private string BuildDeleteXml(IReadOnlyList<string> keys, int start, int end)
	{
		var builder = StringUtils.GetBuilder();

		builder.Append(_deleteMode == BatchDeleteMode.Quiet
			? "<Delete><Quiet>true</Quiet>"
			: "<Delete><Quiet>false</Quiet>");

		for (var i = start; i < end; i++)
		{
			builder.Append("<Object><Key>");
			builder.AppendXmlEscaped(keys[i]);
			builder.Append("</Key></Object>");
		}

		builder.Append("</Delete>");

		return builder.Flush();
	}

	internal static (string[] deleted, BatchDeleteError[] errors) ParseDeleteResult(Stream responseStream, BatchDeleteMode mode)
	{
		var deleted = mode == BatchDeleteMode.Verbose ? new List<string>() : null;
		List<BatchDeleteError>? errors = null;

		var settings = new XmlReaderSettings
		{
			IgnoreWhitespace = true,
			IgnoreComments = true,
			DtdProcessing = DtdProcessing.Prohibit
		};

		using var reader = XmlReader.Create(responseStream, settings);

		var inDeleted = false;
		var inError = false;
		string? currentTag = null;
		var key = string.Empty;
		var code = string.Empty;
		string? message = null;

		while (reader.Read())
		{
			switch (reader.NodeType)
			{
				case XmlNodeType.Element:
					currentTag = reader.LocalName;
					if (currentTag == "Deleted")
					{
						inDeleted = true;
						key = string.Empty;
					}
					else if (currentTag == "Error")
					{
						inError = true;
						key = string.Empty;
						code = string.Empty;
						message = null;
					}
					break;

				case XmlNodeType.Text:
					if (inDeleted && currentTag == "Key")
					{
						key = reader.Value;
					}
					else if (inError)
					{
						switch (currentTag)
						{
							case "Key": key = reader.Value; break;
							case "Code": code = reader.Value; break;
							case "Message": message = reader.Value; break;
						}
					}
					break;

				case XmlNodeType.EndElement:
					if (inDeleted && reader.LocalName == "Deleted")
					{
						if (deleted is not null && !string.IsNullOrEmpty(key))
						{
							deleted.Add(key);
						}

						inDeleted = false;
					}
					else if (inError && reader.LocalName == "Error")
					{
						errors ??= [];
						errors.Add(new BatchDeleteError
						{
							Key = key,
							Code = code,
							Message = message
						});

						inError = false;
					}

					currentTag = null;
					break;
			}
		}

		return (
			deleted is { Count: > 0 } ? deleted.ToArray() : [],
			errors is { Count: > 0 } ? errors.ToArray() : []
		);
	}
}
