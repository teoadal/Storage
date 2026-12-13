using System.Text;

namespace Storage.Tests.Utils;

public sealed class DeleteResultParserShould
{
	[Fact]
	public void ParseDeletedAndErrorsInVerboseMode()
	{
		const string xml = """
			<?xml version="1.0" encoding="UTF-8"?>
			<DeleteResult xmlns="http://amazonaws.com">
				<Deleted>
					<Key>folder/ok-1.txt</Key>
				</Deleted>
				<Deleted>
					<Key>folder/a &amp; b.txt</Key>
				</Deleted>
				<Error>
					<Key>folder/locked.txt</Key>
					<Code>AccessDenied</Code>
					<Message>Access Denied</Message>
				</Error>
			</DeleteResult>
			""";

		using var stream = new MemoryStream(Encoding.UTF8.GetBytes(xml));
		var (deleted, errors) = S3Client.ParseDeleteResult(stream, BatchDeleteMode.Verbose);

		deleted
			.Should().BeEquivalentTo(["folder/ok-1.txt", "folder/a & b.txt"]);

		errors
			.Should().HaveCount(1);

		errors[0].Key
			.Should().Be("folder/locked.txt");

		errors[0].Code
			.Should().Be("AccessDenied");

		errors[0].Message
			.Should().Be("Access Denied");
	}

	[Fact]
	public void ParseOnlyErrorsInQuietMode()
	{
		const string xml = """
			<?xml version="1.0" encoding="UTF-8"?>
			<DeleteResult xmlns="http://amazonaws.com">
				<Error>
					<Key>broken.txt</Key>
					<Code>InternalError</Code>
					<Message>Something went wrong</Message>
				</Error>
			</DeleteResult>
			""";

		using var stream = new MemoryStream(Encoding.UTF8.GetBytes(xml));
		var (deleted, errors) = S3Client.ParseDeleteResult(stream, BatchDeleteMode.Quiet);

		deleted
			.Should().BeEmpty();

		errors
			.Should().HaveCount(1);

		errors[0].Key
			.Should().Be("broken.txt");
	}

	[Fact]
	public void ParseEmptyDeleteResultInQuietMode()
	{
		const string xml = """
		<?xml version="1.0" encoding="UTF-8"?>
		<DeleteResult xmlns="http://amazonaws.com" />
		""";

		using var stream = new MemoryStream(Encoding.UTF8.GetBytes(xml));
		var (deleted, errors) = S3Client.ParseDeleteResult(stream, BatchDeleteMode.Quiet);

		deleted
			.Should().BeEmpty();

		errors
			.Should().BeEmpty();
	}
}
