namespace Storage;

/// <summary>
/// Результат пакетного удаления объектов.
/// </summary>
public sealed class DeleteResult
{
	/// <summary>
	/// Успешно удалённые ключи (пустой массив в режиме <see cref="BatchDeleteMode.Quiet"/>).
	/// </summary>
	public IReadOnlyList<string> Deleted { get; init; } = [];

	/// <summary>
	/// Ошибки удаления отдельных объектов.
	/// </summary>
	public IReadOnlyList<DeleteError> Errors { get; init; } = [];

	/// <summary>
	/// Были ли ошибки при удалении.
	/// </summary>
	public bool HasErrors => Errors.Count > 0;
}
