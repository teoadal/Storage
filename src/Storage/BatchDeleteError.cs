namespace Storage;

/// <summary>
/// Информация об ошибке удаления отдельного объекта при пакетном удалении.
/// </summary>
public sealed class BatchDeleteError
{
	/// <summary>
	/// Ключ объекта, который не удалось удалить.
	/// </summary>
	public required string Key { get; init; }

	/// <summary>
	/// Код ошибки S3.
	/// </summary>
	public required string Code { get; init; }

	/// <summary>
	/// Описание ошибки.
	/// </summary>
	public string? Message { get; init; }
}
