using Storage.Utils;
using System.Text;

namespace Storage.Tests.Utils;

public sealed class StringUtilsShould
{
	[Fact]
	public void EscapeXmlSpecialCharacters()
	{
		var builder = StringUtils.GetBuilder();
		builder.AppendXmlEscaped("a & b < c > d \" e ' f");
		var result = builder.Flush();

		result
			.Should().Be("a &amp; b &lt; c &gt; d &quot; e &apos; f");
	}

	[Fact]
	public void KeepPlainTextUnchangedWhenEscapingXml()
	{
		const string input = "folder/sub-folder/file_123.txt";

		var builder = StringUtils.GetBuilder();
		builder.AppendXmlEscaped(input);
		var result = builder.Flush();

		result
			.Should().Be(input);
	}
}
