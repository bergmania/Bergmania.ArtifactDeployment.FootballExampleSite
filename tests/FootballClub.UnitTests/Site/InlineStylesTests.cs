using FootballClub.Features.Site;

namespace FootballClub.UnitTests.Site;

public sealed class InlineStylesTests
{
    [Test]
    public async Task Minify_CommentsAndWhitespace_AreDropped()
    {
        string css = "/* header */\n.a {\n  color: red;\n}\n\n/* multi\n line */ .b { margin: 0 }\n";

        await Assert.That(InlineStyles.Minify(css)).IsEqualTo(".a { color: red; } .b { margin: 0 }");
    }

    [Test]
    public async Task Minify_ClosingTag_CannotEndTheStyleElement()
    {
        string minified = InlineStyles.Minify(".a::after { content: '</style><script>' }");

        await Assert.That(minified).DoesNotContain("</");
    }
}
