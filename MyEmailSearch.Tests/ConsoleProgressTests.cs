using MyEmailSearch.Commands;
using MyEmailSearch.Indexing;

namespace MyEmailSearch.Tests;

public class ConsoleProgressTests
{
    private const string FileName = "1702900000.abc123@mail.example.com.myhost.eml";

    private static string Report(bool redirected)
    {
        var writer = new StringWriter { NewLine = "\n" };
        var progress = new ConsoleProgress(writer, redirected);
        for (var i = 1; i <= 3; i++)
        {
            progress.Report(new IndexingProgress(i, 3, "/home/someone/Documents/mail/account/INBOX/cur/" + FileName));
        }

        return writer.ToString();
    }

    [Test]
    public async Task Redirected_WritesSparseLinesWithoutCarriageReturns()
    {
        var output = Report(redirected: true);

        await Assert.That(output).DoesNotContain("\r");
        await Assert.That(output).DoesNotContain("2/3");
        await Assert.That(output).Contains("Processing: 3/3");
        await Assert.That(output.EndsWith('\n')).IsTrue();
    }

    [Test]
    public async Task Interactive_RewritesOneLineAndShowsTheFileName()
    {
        var output = Report(redirected: false);

        await Assert.That(output.StartsWith('\r')).IsTrue();
        await Assert.That(output).Contains(FileName);
        await Assert.That(output).DoesNotContain("\n");
    }
}
