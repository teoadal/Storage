using System.Text;

namespace Storage.Tests;

public sealed class BatchDeleteShould : IClassFixture<StorageFixture>
{
	private const string TextContentType = "text/plain";

	private readonly S3Client _client;
	private readonly CancellationToken _ct;
	private readonly StorageFixture _fixture;

	public BatchDeleteShould(StorageFixture fixture)
	{
		_ct = CancellationToken.None;
		_client = fixture.S3Client;
		_fixture = fixture;
	}

	[Fact]
	public async Task DeleteMultipleFilesInVerboseMode()
	{
		var fileNames = new[]
		{
			_fixture.Create<string>(),
			_fixture.Create<string>(),
			_fixture.Create<string>()
		};

		foreach (var fileName in fileNames)
		{
			await CreateTestFile(fileName);
		}

		var result = await _client.DeleteFiles(fileNames, _ct);

		result.HasErrors
			.Should().BeFalse();

		result.Errors
			.Should().BeEmpty();

		result.Deleted
			.Should().BeEquivalentTo(fileNames);

		foreach (var fileName in fileNames)
		{
			var exists = await _client.IsFileExists(fileName, _ct);
			exists
				.Should().BeFalse();
		}
	}

	[Fact]
	public async Task DeleteMultipleFilesInQuietMode()
	{
		// don't dispose it
		var quietClient = TestHelper.CloneClient(
			_fixture,
			bucket: _fixture.Settings.Bucket,
			batchDeleteMode: BatchDeleteMode.Quiet);

		var fileNames = new[]
		{
			_fixture.Create<string>(),
			_fixture.Create<string>(),
			_fixture.Create<string>()
		};

		foreach (var fileName in fileNames)
		{
			await CreateTestFile(fileName);
		}

		var result = await quietClient.DeleteFiles(fileNames, _ct);

		result.HasErrors
			.Should().BeFalse();

		result.Errors
			.Should().BeEmpty();

		result.Deleted
			.Should().BeEmpty();

		foreach (var fileName in fileNames)
		{
			var exists = await _client.IsFileExists(fileName, _ct);
			exists
				.Should().BeFalse();
		}
	}

	[Fact]
	public async Task DeleteMoreThanThousandFilesInBatches()
	{
		const int totalFiles = 1005;
		var prefix = _fixture.Create<string>();
		var fileNames = new string[totalFiles];

		for (var i = 0; i < totalFiles; i++)
		{
			fileNames[i] = $"{prefix}/file-{i}.txt";
		}

		await Parallel.ForEachAsync(
			fileNames,
			new ParallelOptions { MaxDegreeOfParallelism = 32, CancellationToken = _ct },
			async (fileName, token) =>
			{
				using var stream = new MemoryStream("x"u8.ToArray());
				await _client.UploadFile(fileName, TextContentType, stream, token);
			});

		var result = await _client.DeleteFiles(fileNames, _ct);

		result.HasErrors
			.Should().BeFalse();

		result.Deleted
			.Should().HaveCount(totalFiles);

		(await _client.IsFileExists(fileNames[0], _ct))
			.Should().BeFalse();

		(await _client.IsFileExists(fileNames[^1], _ct))
			.Should().BeFalse();
	}

	[Fact]
	public async Task DeleteFilesWithSpecialCharactersAndCyrillic()
	{
		var prefix = _fixture.Create<string>();
		var fileNames = new[]
		{
			$"{prefix}/папка/файл & тест <1>.txt",
			$"{prefix}/кавычки \"два\" и 'три'.txt"
		};

		foreach (var fileName in fileNames)
		{
			await CreateTestFile(fileName);
		}

		var result = await _client.DeleteFiles(fileNames, _ct);

		result.HasErrors
			.Should().BeFalse();

		result.Deleted
			.Should().BeEquivalentTo(fileNames);

		foreach (var fileName in fileNames)
		{
			var exists = await _client.IsFileExists(fileName, _ct);
			exists
				.Should().BeFalse();
		}
	}

	[Fact]
	public async Task ReturnEmptyResultWhenCollectionIsEmpty()
	{
		var result = await _client.DeleteFiles(Array.Empty<string>(), _ct);

		result.HasErrors
			.Should().BeFalse();

		result.Deleted
			.Should().BeEmpty();

		result.Errors
			.Should().BeEmpty();
	}

	[Fact]
	public async Task SucceedWhenDeletingNonExistentFiles()
	{
		var fileNames = new[]
		{
			_fixture.Create<string>(),
			_fixture.Create<string>()
		};

		var result = await _client.DeleteFiles(fileNames, _ct);

		result.HasErrors
			.Should().BeFalse();
	}

	[Fact]
	public async Task ThrowArgumentNullExceptionWhenCollectionIsNull()
	{
		var act = () => _client.DeleteFiles(null!, _ct);

		await act
			.Should().ThrowAsync<ArgumentNullException>();
	}

	[Fact]
	public async Task ThrowWhenBucketDoesNotExist()
	{
		// don't dispose it
		var notExistsBucketClient = TestHelper.CloneClient(_fixture);
		var fileNames = new[] { _fixture.Create<string>() };

		var act = () => notExistsBucketClient.DeleteFiles(fileNames, _ct);

		await act
			.Should().ThrowAsync<Exception>();
	}

	[Fact]
	public async Task ThrowWhenCancellationRequested()
	{
		using var cts = new CancellationTokenSource();
		await cts.CancelAsync();

		var act = () => _client.DeleteFiles(["file.txt"], cts.Token);

		await act
			.Should().ThrowAsync<OperationCanceledException>();
	}

	private async Task CreateTestFile(string fileName)
	{
		using var stream = new MemoryStream(Encoding.UTF8.GetBytes("test-content"));
		var uploaded = await _client.UploadFile(fileName, TextContentType, stream, _ct);

		uploaded
			.Should().BeTrue();
	}
}
