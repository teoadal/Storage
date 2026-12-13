namespace Storage;

/// <summary>
/// Настройки подключения и взаимодействия с S3-совместимым хранилищем.
/// </summary>
public sealed class S3Settings
{
	/// <summary>
	/// Идентификатор ключа доступа (Access Key ID) для аутентификации в S3.
	/// </summary>
	public required string AccessKey { get; init; }

	/// <summary>
	/// Имя бакета, с которым будет работать клиент.
	/// </summary>
	public required string Bucket { get; init; }

	/// <summary>
	/// Адрес хоста S3-хранилища (например, "localhost" или "storage.yandexcloud.net").
	/// </summary>
	public required string EndPoint { get; init; }

	/// <summary>
	/// Порт подключения к S3-хранилищу. Если не задан, используется стандартный порт протокола.
	/// </summary>
	public int? Port { get; init; }

	/// <summary>
	/// Регион S3-хранилища, используемый при формировании подписи запроса (по умолчанию "us-east-1").
	/// </summary>
	public string Region { get; init; } = "us-east-1";

	/// <summary>
	/// Секретный ключ доступа (Secret Access Key) для подписи запросов.
	/// </summary>
	public required string SecretKey { get; init; }

	/// <summary>
	/// Имя сервиса для подписи AWS Signature V4 (по умолчанию "s3").
	/// </summary>
	public string Service { get; init; } = "s3";

	/// <summary>
	/// Флаг использования протокола HTTP/2 при отправке запросов.
	/// </summary>
	public bool UseHttp2 { get; init; }

	/// <summary>
	/// Флаг использования защищенного соединения HTTPS.
	/// </summary>
	public required bool UseHttps { get; init; }

	/// <summary>
	/// Режим ответа S3 при пакетном удалении объектов.
	/// </summary>
	public BatchDeleteMode BatchDeleteMode { get; init; } = BatchDeleteMode.Verbose;
}
