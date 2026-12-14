namespace Storage;

/// <summary>
/// Результат пакетного удаления объектов.
/// </summary>
public sealed class BatchDeleteResult
{
	/// <summary>
	/// Успешно удалённые ключи (пустой массив в режиме <see cref="BatchDeleteMode.Quiet"/>).
	/// </summary>
	public IReadOnlyList<string> Deleted { get; init; } = [];

	/// <summary>
	/// Ошибки удаления отдельных объектов.
	/// </summary>
	public IReadOnlyList<BatchDeleteError> Errors { get; init; } = [];

	/// <summary>
	/// Были ли ошибки при удалении.
	/// </summary>
	public bool HasErrors => Errors.Count > 0;
}
