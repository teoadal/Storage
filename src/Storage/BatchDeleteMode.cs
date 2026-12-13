namespace Storage;

/// <summary>
/// Режим ответа S3 при пакетном удалении объектов.
/// </summary>
public enum BatchDeleteMode
{
	/// <summary>
	/// Стандартный режим (&lt;Quiet&gt;false&lt;/Quiet&gt;): S3 возвращает и список удалённых ключей, и список ошибок.
	/// </summary>
	Verbose = 0,

	/// <summary>
	/// Тихий режим S3 (&lt;Quiet&gt;true&lt;/Quiet&gt;): S3 не возвращает список удалённых ключей (экономия трафика и памяти),
	/// возвращаются только ошибки удаления.
	/// </summary>
	Quiet = 1
}
