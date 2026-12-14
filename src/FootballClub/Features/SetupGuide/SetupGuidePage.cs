using System.Text.Encodings.Web;

namespace FootballClub.Features.SetupGuide;

/// <summary>The setup guide as plain HTML. It needs nothing from Umbraco, so it renders even on an empty site.</summary>
internal static class SetupGuidePage
{
    public static string Render(string requestedHost)
    {
        // The Host header comes from the client: encode it before it goes into the page.
        string host = HtmlEncoder.Default.Encode(string.IsNullOrWhiteSpace(requestedHost) ? "this address" : requestedHost);
        return $$"""
<!DOCTYPE html>
<html lang="en">
<head>
    <meta charset="utf-8">
    <meta name="viewport" content="width=device-width, initial-scale=1">
    <meta name="robots" content="noindex, nofollow">
    <title>No club on this address</title>
    <style>
        :root { color-scheme: light dark; --ink: #1b264f; --accent: #283a97; --soft: #fff0ea; --card: #fff; --line: #e6d6cf; }
        * { box-sizing: border-box; }
        body { margin: 0; font: 17px/1.6 Lato, system-ui, -apple-system, "Segoe UI", sans-serif; color: var(--ink); background: var(--soft); }
        main { max-width: 46rem; margin: 0 auto; padding: 3.5rem 1.5rem 4rem; }
        h1 { font-size: 2rem; line-height: 1.2; margin: 0 0 .75rem; }
        h2 { font-size: 1.15rem; margin: 2.25rem 0 .5rem; }
        p, li { margin: 0 0 .6rem; }
        ol { padding-left: 1.3rem; }
        code { font: .92em ui-monospace, SFMono-Regular, Menlo, monospace; background: var(--card); border: 1px solid var(--line); border-radius: 4px; padding: .05em .35em; overflow-wrap: anywhere; }
        .host { font-weight: 700; color: var(--accent); }
        .note { border-left: 4px solid var(--accent); background: var(--card); padding: .8rem 1rem; border-radius: 0 6px 6px 0; }
        @media (prefers-color-scheme: dark) {
            :root { --ink: #f3ece8; --soft: #141b38; --accent: #f5c1bc; --card: #1b264f; --line: #2c3a6b; }
        }
    </style>
</head>
<body>
<main>
    <h1>No club is set up for this address</h1>
    <p>You reached <code class="host">{{host}}</code>, but no club on this site answers on it. Every club is a root node in the backoffice with its own hostnames, and this address isn't one of them.</p>

    <h2>Give a club this address</h2>
    <ol>
        <li>Point the domain at the site: create a DNS record (usually a <code>CNAME</code>) to the environment's Umbraco Cloud hostname.</li>
        <li>Add the hostname to the environment in the Umbraco Cloud portal, so Cloud serves it and issues its certificate.</li>
        <li>Sign in to the backoffice at <code>/umbraco</code> on this address. Open <strong>Content</strong>, open the actions of the club's root node and choose <strong>Culture and Hostnames</strong>.</li>
        <li>Add <code>{{host}}</code> with the Danish language and <code>{{host}}/en</code> with English, then save. The club answers on it right away, without a restart.</li>
    </ol>

    <h2>A new club</h2>
    <p>Create a root node of type <strong>Home</strong>, or copy an existing club and change its name, colors and crest. Then give it hostnames as above. Its editor group and media folder are created when it's saved.</p>

    <h2>Local development</h2>
    <p>Locally every club answers on <code>http://&lt;club&gt;.localhost:27424</code> and <code>https://&lt;club&gt;.localhost:44389</code>. The <code>--hosts</code> option of <code>tools/multiclub/generate_clubs.py</code> decides which hostnames the generated clubs get.</p>

    <p class="note">Don't add a hostname without a host (only <code>/</code> or <code>/en</code>). It matches every address and wins over the clubs' own hostnames, so every club would show the same site.</p>
</main>
</body>
</html>
""";
    }
}
