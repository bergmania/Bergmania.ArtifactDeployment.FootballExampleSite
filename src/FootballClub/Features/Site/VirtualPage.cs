namespace FootballClub.Features.Site;

/// <summary>
/// A page every club has without a content node of its own. It renders on the club's home node, so its view hands
/// the layout what that node can't: a title, a description and its URL per culture.
/// </summary>
public sealed record VirtualPage(string Title, string Description, Func<string, string> Url)
{
    /// <summary>The <c>ViewData</c> key the layout reads.</summary>
    public const string ViewDataKey = "VirtualPage";
}
