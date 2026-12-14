using Amazon.S3;
using Amazon.S3.Model;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using Minio;
using Minio.DataModel.Args;
using Storage.Benchmark.Utils;

namespace Storage.Benchmark;

[SimpleJob(RuntimeMoniker.Net80)]
[MeanColumn]
[MemoryDiagnoser]
public class BatchDeleteBenchmark
{
	private const int KeysCount = 1000;

	private string _bucket = null!;
	private CancellationToken _cancellation;
	private string[] _keys = null!;
	private List<KeyVersion> _awsKeys = null!;
	private List<string> _minioKeys = null!;

	private IAmazonS3 _amazonClient = null!;
	private IMinioClient _minioClient = null!;
	private S3Client _s3VerboseClient = null!;
	private S3Client _s3QuietClient = null!;

	[GlobalSetup]
	public void Config()
	{
		var config = BenchmarkHelper.ReadConfiguration();
		var settings = BenchmarkHelper.ReadSettings(config);

		_bucket = settings.Bucket;
		_cancellation = default;

		_keys = new string[KeysCount];
		_awsKeys = new List<KeyVersion>(KeysCount);
		_minioKeys = new List<string>(KeysCount);

		for (var i = 0; i < KeysCount; i++)
		{
			var key = $"batch-delete/привет-как-дела-{i}-{Guid.NewGuid()}.txt";
			_keys[i] = key;
			_awsKeys.Add(new KeyVersion { Key = key });
			_minioKeys.Add(key);
		}

		_amazonClient = BenchmarkHelper.CreateAWSClient(settings);
		_minioClient = BenchmarkHelper.CreateMinioClient(settings);

		_s3VerboseClient = BenchmarkHelper.CreateStoragesClient(new S3Settings
		{
			AccessKey = settings.AccessKey,
			Bucket = settings.Bucket,
			EndPoint = settings.EndPoint,
			Port = settings.Port,
			Region = settings.Region,
			SecretKey = settings.SecretKey,
			Service = settings.Service,
			UseHttp2 = settings.UseHttp2,
			UseHttps = settings.UseHttps,
			BatchDeleteMode = BatchDeleteMode.Verbose
		});

		_s3QuietClient = BenchmarkHelper.CreateStoragesClient(new S3Settings
		{
			AccessKey = settings.AccessKey,
			Bucket = settings.Bucket,
			EndPoint = settings.EndPoint,
			Port = settings.Port,
			Region = settings.Region,
			SecretKey = settings.SecretKey,
			Service = settings.Service,
			UseHttp2 = settings.UseHttp2,
			UseHttps = settings.UseHttps,
			BatchDeleteMode = BatchDeleteMode.Quiet
		});

		BenchmarkHelper.EnsureBucketExists(_s3VerboseClient, _cancellation);
	}

	[GlobalCleanup]
	public void Clear()
	{
		_s3VerboseClient.Dispose();
		_s3QuietClient.Dispose();
		_amazonClient.Dispose();
		_minioClient.Dispose();
	}

	[Benchmark]
	public async Task<int> Aws()
	{
		var response = await _amazonClient.DeleteObjectsAsync(
			new DeleteObjectsRequest
			{
				BucketName = _bucket,
				Objects = _awsKeys
			},
			_cancellation);

		return response.DeletedObjects.Count;
	}

	[Benchmark]
	public async Task<int> Minio()
	{
		var errors = await _minioClient.RemoveObjectsAsync(
			new RemoveObjectsArgs()
				.WithBucket(_bucket)
				.WithObjects(_minioKeys),
			_cancellation);

		return errors.Count;
	}

	[Benchmark(Baseline = true)]
	public async Task<int> StorageVerbose()
	{
		var result = await _s3VerboseClient.DeleteFiles(_keys, _cancellation);
		return result.Deleted.Count;
	}

	[Benchmark]
	public async Task<int> StorageQuiet()
	{
		var result = await _s3QuietClient.DeleteFiles(_keys, _cancellation);
		return result.Errors.Count;
	}
}
