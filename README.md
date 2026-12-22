# Football club demo site

A bilingual (Danish and English) football club website on Umbraco 17, deployed to Umbraco Cloud with artifact deployments and the Umbraco CLI. It's a working example of a full pipeline: push to `main`, deploy to dev and test it, then promote the same artifact to live through a deployment slot.

The club, players, sponsors and results are fictional. The design, styles, scripts and images are original and MIT licensed.

## What's in it

- **Umbraco 17.8** on .NET 10, with every text editable in the backoffice (content or dictionary items).
- **uSync** as the source of truth for document types, content, dictionary, media items, forms and automations.
- **Umbraco Forms** for the contact form and the newsletter signup, and **Umbraco Automate** for what happens after a submission: each club gets its own copy by email.
- **Members**: register, log in, log out and a protected members area.
- **Spam and brute-force protection**: each IP address may make 60 form posts a minute and create 20 member accounts an hour (`SpamProtection` in `appsettings.json`, `Features/Security/PostLimits.cs`). The sign-up form has a honeypot field, like Umbraco Forms' own. Five wrong passwords lock a member account for 15 minutes, not Umbraco's default 30 days, so nobody can lock a member out for a month just by knowing their email.
- **Map** on the contact page with [Bergmania.OpenStreetMap](https://github.com/bergmania/Bergmania.OpenStreetMap).
- **Front end** without a framework: one stylesheet (`club.css`, inlined minified in each page head so nothing blocks the first paint), one small script (`club.js`) and inline [Lucide](https://lucide.dev) icons. Assets get a cache buster and a one-year immutable cache. At startup Umbraco seeds all published pages except matches, and all media, into its cache, so a fresh deployment answers its first visitors without loading pages from the database one by one.
- **Matches** come from a light in-memory schedule per club (`Features/Matches`), so the front page and the fixtures and results pages load only the matches they show. The fixtures and results pages show 20 at a time with `?page=N` (`Matches:PageSize`).
- **Acceptance tests** with [TUnit](https://tunit.dev) and Playwright, run against each deployed environment.

## Run it locally

The site runs locally through the Aspire AppHost, the same way Umbraco Cloud runs it: SQL Server, media in blob storage (the Azurite emulator) and Mailpit to catch every mail the site sends. There's no SQLite setup: under concurrent writes it hung member sign-ups that work fine on SQL Server, so local runs would test something production never sees.

You need the .NET 10 SDK and Docker Desktop. On Apple Silicon, turn on "Use Rosetta for x86_64/amd64 emulation", because the SQL Server image only exists for amd64.

1. Copy `src/FootballClub/appsettings.Local.example.json` to `appsettings.Local.json` in the same folder and fill in an `HMACSecretKey` (64 random bytes, base64). The file is git-ignored.
2. Run the AppHost:

   ```bash
   dotnet run --project src/FootballClub.AppHost
   ```

3. Open http://havnebyen-fc.localhost:27424 (or any other club, see [Many clubs on one install](#many-clubs-on-one-install)).

The console prints a link to the Aspire dashboard, with the site's logs, traces and links to Havnebyen FC, Egeby FC and the backoffice. The first run installs Umbraco into a new SQL Server database and imports the settings from uSync, like Umbraco Cloud does. Import the content (clubs, media, forms, dictionary, automations) once from the uSync dashboard. The acceptance tests' Aspire run imports everything on its own. The containers and their data volumes are persistent, so later runs start fast. Running `src/FootballClub` on its own stops at startup and tells you to use the AppHost.

The backoffice is at http://localhost:27424/umbraco. The user is `admin@footballclub.local`; the AppHost generates the password on the first run and keeps it in its user secrets, so open the `umbraco-admin-password` parameter in the dashboard to see it. An address without a club, such as http://no-club.localhost:27424, shows the setup guide. Mailpit's inbox is linked from the `mailpit` resource.

To start over with an empty database, stop the AppHost and remove the `sql-*` and `storage-*` containers and their volumes in Docker Desktop.

## Repository layout

| Path | What |
|---|---|
| `src/FootballClub` | The Umbraco site. Code lives in feature folders under `Features/`. |
| `src/FootballClub.AppHost` | The Aspire AppHost, the only way to run the site locally: SQL Server, Azurite, Mailpit and the site. Never deployed. |
| `src/FootballClub.ServiceDefaults` | OpenTelemetry and health checks for the Aspire dashboard. Only active under the AppHost, never on Umbraco Cloud. |
| `src/FootballClub/uSync/v17` | Schema, content, dictionary and media items. |
| `src/FootballClub/wwwroot/media` | The media files. uSync carries the items, not the files, so they ship with the artifact. |
| `tests/FootballClub.AcceptanceTests` | TUnit + Playwright tests that run against a deployed site. |
| `tools/media/generate_media.py` | Draws every image in `wwwroot/media` (needs Pillow). |
| `.github/workflows` | The deployment pipeline. |

## Branches

GitHub flow: `main` is always deployable, and every change reaches it through a pull request.

- Branch from `main` for each change (`feature/...`, `fix/...`, `docs/...`) and keep the branch short-lived.
- `main` is protected: no direct pushes, also not for admins. A pull request can be merged once `Build` (build and unit tests) and `Aspire tests` are green. No approval is required.
- Pull requests are squash-merged, and the branch is deleted after the merge.
- A merge to `main` starts the pipeline below. A hotfix is just a short `fix/` branch.
- Dependabot's pull requests follow the same rules; the pipeline merges the green minor and patch ones itself.

## Deployment pipeline

One workflow, `pipeline.yml`, takes every push to `main` from build to live. Before anything is deployed, it runs the unit tests and the whole acceptance suite against the Aspire stack. Live waits for your approval, except for Dependabot updates.

### Dependabot updates

Dependabot (`.github/dependabot.yml`) checks every day at 09:00 Copenhagen time and opens one pull request with every new minor and patch version of the NuGet packages, and one for the GitHub Actions. Majors are left to you. Dependabot security updates are on too: when an advisory for one of the packages is published, Dependabot opens a pull request at once instead of waiting for 09:00, and the same rules merge it. When a Dependabot pull request is green (build, unit tests and the Aspire suite), the "Merge the Dependabot update" job merges it and starts the pipeline on `main` with live `auto`: the update goes through dev and the live slot to live without approvals. Red slot tests reject the slot instead of waiting for "Swap anyway". A failed test after the swap still waits for you to approve the rollback.

The merge job only merges minor and patch updates whose commits are all Dependabot's, and only the commit the tests ran on. The automatic run deploys through the `live-slot-auto` environment, which GitHub creates on first use without protection rules. The "Check for an automatic live deployment" job (`.github/scripts/check-auto-live.sh`) only allows it when the merge job started the run (as `github-actions[bot]`) on `main` for the commit it merged, and GitHub's API shows that every commit since the last one let onto live is a merged Dependabot pull request. Otherwise the run falls back to `live-slot` and waits for your approval, so a build of yours that waits for live never rides along with an update. Give `live-slot-auto` a deployment branch rule for `main` in the repository settings for a second lock.

```mermaid
flowchart LR
    push[Push to main] --> build[Build] --> upload[Upload artifact]
    upload --> devslot[Deploy to dev slot] --> testdevslot[Smoke test on dev slot]
    testdevslot -- pass --> devswap[Swap into dev] --> testdev[Tests on dev]
    testdevslot -- fail --> devreject[Reject dev slot]
    testdev --> gslot{{Approve live-slot}} --> slot[Deploy to live slot] --> testslot[Tests on slot]
    testslot -- pass --> swap[Swap] --> testlive[Tests on live]
    testslot -- fail --> ganyway{{Approve live: swap anyway}} --> swap
    ganyway -- rejected --> reject[Reject the slot]
    testslot -- fail --> reject[Reject slot]
    testlive -- fail --> grollback{{Approve live-rollback}} --> rollback[New run: previous artifact via slot]
```

Dev goes through its own deployment slot without any approval: the artifact lands on dev's slot, the setup guide smoke test runs against the slot's preview URL, and a green result swaps it into dev. A red result rejects the slot, so dev keeps the version it had and the run stops before live. The pipeline asks Cloud for the slot's address, so it needs no variable for it. Then the full suite, writes included, runs against dev.

After the dev tests pass, the run waits at **Live via slot**. Click **Review deployments** and approve it to go live. Leave it waiting if the build should stay on dev; a later run doesn't need it, and a run left waiting isn't marked as failed.

- **Live via slot**: deploys to live's deployment slot and runs the read-only tests against the slot while live keeps serving the old version. Green tests swap at once, so the slot can't expire while it waits for someone. Red tests stop at **Swap anyway**, which waits for an approval on `live`: approve it to swap regardless (for a test you know is flaky), reject it to reject the slot. Live is untouched until the swap. Decide within about two hours, or Cloud expires the slot.
- **Breaking changes**: when the old and new code can't run side by side on the same database, for example after a breaking change to document types, run **Promote an artifact to live (manual)** with mode `direct` and the run's artifact ID. It deploys straight to live, which is unavailable while it restarts.

After the swap, the read-only tests run against live. If they fail, a **Roll back live** box waits for approval on `live-rollback`. Approving it starts **Promote an artifact to live (manual)** with the artifact live ran before, through the slot, so the rollback has no downtime. That new run asks for its own approvals and tests the old version on the slot before it swaps back. Pull requests only build.

Each slot shares its environment's database and media storage, so the tests never create data there. Anything that runs at startup, such as the media file sync, already touches that environment while the slot boots.

To promote an older artifact, for example to roll back, run **Promote an artifact to live (manual)** (`promote-live.yml`) from the Actions tab with the artifact ID and a mode.

### Setting up the pipeline

In the GitHub repository settings:

1. **Secret** `UMBRACO_CLOUD_API_KEY`: the CI/CD API key from the Umbraco Cloud portal (Configuration > CI/CD Flow).
2. **Variables**:
   - `UMBRACO_CLOUD_PROJECT_ID`: the Cloud project ID.
   - `DEV_URL`: for example `https://dev-<project>.<region>.umbraco.io`. No club has it, so the tests check the setup guide there.
   - `LIVE_URL`: live's Cloud hostname, for the same check on live.
   - `LIVE_SLOT_URL`: the slot's preview URL, for example `https://prewarm-<project>.<region>.umbraco.io`. The slot only answers there, so it only gets the setup guide tests as a smoke test before the swap.
   - `DEV_CLUB_URL` and `LIVE_CLUB_URL`: one club's own hostname on dev and on live, `https://havnebyen-fc.clubs.dev.cloud.bergmania.dk` and `https://havnebyen-fc.clubs.cloud.bergmania.dk`. The full suite runs against it. Every club is equal, so any club with a hostname on that environment will do. The tests fail with a message until these are set.
   - `DEV_SECOND_CLUB_URL` (optional): another club's hostname on dev, for example `https://egeby-fc.clubs.dev.cloud.bergmania.dk`. The tests that span two clubs, such as joining a second club with an existing account, are skipped without it.
3. **Environments** `dev`, `live-slot`, `live` and `live-rollback`, each limited to the `main` branch. Add yourself as a required reviewer on the three live ones. Those approvals are the manual guard before anything reaches production.

The pipeline deploys with `--no-schema-extraction` because the site doesn't use Umbraco Deploy.

### Content changes and uSync

uSync imports settings (document types, data types and so on) at every startup, but content, dictionary items, media items, forms and automations only on the first boot of an empty database. That keeps editors' changes safe. When a release changes content, dictionary items or automations, run a uSync import of those in the backoffice of each existing environment after deploying. The acceptance test `Get_Home_HasDictionaryLabels` fails when an environment is missing dictionary items.

Hostnames (Culture and Hostnames) are content too. A release that moves hostnames, such as the one that took the Cloud hostnames away from Havnebyen FC and gave them to no club, needs a full import (Media, then Content, which includes the domains) on dev after the deploy, and on live only after the swap. Until then the Cloud hostname keeps showing the club it had, and the setup guide tests fail there.

## Running the tests

The tests need a running site and a Chromium for Playwright:

```bash
dotnet build tests/FootballClub.AcceptanceTests
```

```bash
pwsh tests/FootballClub.AcceptanceTests/bin/Debug/net10.0/playwright.ps1 install chromium
```

```bash
SITE_URL=http://havnebyen-fc.localhost:27424 CLUB_SITE_URL=http://egeby-fc.localhost:27424 NO_CLUB_SITE_URL=http://no-club.localhost:27424 dotnet run --project tests/FootballClub.AcceptanceTests
```

`SITE_URL` is a club on its own hostname. `NO_CLUB_SITE_URL` is an address without a club, for the setup guide tests; they're skipped without it.

Set `SITE_ALLOW_WRITES=true` to also run the tests that create a member and a contact form entry. Only do that against local or dev.

The tests write with `acceptance-{guid}@example.test` addresses. `.test` is a reserved domain, so no real visitor has one. The site deletes members and form entries with such an address once an hour, when they're older than 30 minutes (`Features/TestData`, configured under `TestDataCleanup`). Automate's run history and any emails the runs sent aren't cleaned up.

Or let the tests start the whole Aspire stack themselves (see [Run it locally](#run-it-locally)). Stop a running AppHost first, since both use the same ports:

```bash
SITE_RUN_ASPIRE=true dotnet run --project tests/FootballClub.AcceptanceTests
```

That points `SITE_URL`, `CLUB_SITE_URL` and `NO_CLUB_SITE_URL` at the local clubs, allows writes, and stops the stack when the tests finish. It also shows three matches a page, so the pager is tested, and checks the mail the site sends through Mailpit.

The unit tests need no site:

```bash
dotnet run --project tests/FootballClub.UnitTests
```

## Watching a swap for downtime

`tools/probe/swap_probe.py` (Python 3, no packages) requests a URL four times a second and logs who answered each request: status, time, the build (from the script's cache buster) and the headers that show whether Cloudflare, IIS or the app produced the answer. Answers other than 200 also get every header and the start of the body. Cookie values are never logged.

Start it before the swap and stop it with Ctrl+C a minute after:

```bash
python3 tools/probe/swap_probe.py run https://berg-artifact.secent01.umbraco.io/ swap.jsonl
```

```bash
python3 tools/probe/swap_probe.py analyze swap.jsonl
```

The analysis shows when the version switched, and for each error who sent it. `server: cloudflare` with a Cloudflare error page means the edge couldn't reach the origin. `x-powered-by: ASP.NET` with an IIS page means the App Service answered. A page from the site itself means the app did. Compare the time of the errors with the version switch to see whether the old or the new build was involved.

## Many clubs on one install

Every club is a root node of type `home` with its own hostnames. The views find their club from the page they render, so one set of document types and templates serves all of them. All clubs are equal: Havnebyen FC is set up exactly like the generated ones (its own hostnames, colours, media folder and editor group), and no club owns the addresses the platform gives the site (`localhost`, the Cloud hostnames). There are no host-less domains (`/`), because a host-less domain matches every hostname and would win over a club's own.

**Setup guide.** An address that no club has as a hostname shows a page on how to give a club that address (DNS, the Cloud portal, Culture and Hostnames), with 200 on `/` and 404 on every other path. It's plain HTML from `Features/SetupGuide`, not a content node, so no editor can remove it. On a site with no published content at all, such as a new environment before uSync has imported the clubs, Umbraco shows its own "No published content" page instead of routing; `Umbraco:CMS:Global:NoNodesViewPath` points it at `Views/SetupGuide/NoNodes.cshtml`, which shows the same guide with the same status codes. `/umbraco`, the Umbraco ID sign-in callbacks, static files and `/media` still work on those addresses. A content finder that runs first ends routing with a 404 for any request without a matching hostname, so such an address never falls back to a club.

`tools/multiclub/generate_clubs.py` writes 100 extra clubs as uSync files. Each is a copy of the Havnebyen FC club with its own keys, name, crest (`wwwroot/media/club-crests`), primary and accent colour, entry under "Klubber", hostnames and media folder:

```bash
python3 tools/multiclub/generate_clubs.py --count 100
```

The files land under `uSync/v17` with names starting `club-`, and a rerun replaces them. Content and media aren't imported at startup, so import them once from the uSync dashboard, or start the site with a full import (a few minutes for 100 clubs):

```bash
uSync__Settings__ImportAtStartup=All dotnet run --project src/FootballClub --launch-profile Umbraco.Web.UI
```

On a new environment with an empty database, uSync's first boot imports only the Settings group (`FirstBootGroup: Settings`). A first boot that imported all 101 clubs ran for minutes and kept the site from starting. The uSync dashboard import times out on Umbraco Cloud for 101 clubs ("500 - The request timed out"), so for a new environment set `ImportAtStartup` to `All` with `BackgroundStartup: true` for one deploy: the site starts at once and uSync imports in the background. Set `ImportAtStartup` back to `Settings` afterwards, or every restart overwrites editors' changes. The acceptance tests only wait for Umbraco's readiness endpoint (`/umbraco/api/health/ready`), not for the import, so they fail until the clubs are in.

On Umbraco Cloud the clubs are imported by hand from the uSync dashboard (Import, Content), never at startup: a full import holds startup back about two minutes, which would lengthen the cold start after every swap. Import on dev first, and on live only after the swap. The live deployment slot shares live's database, so anything imported there is live at once.

**Hostnames.** Every club, Havnebyen FC included, gets these four hostnames, each also with `/en` for English. The list is `HOSTS` in the generator.

| Where | Hostname |
|---|---|
| Local | `<club>.localhost:27424` and `<club>.localhost:44389` |
| Live | `<club>.clubs.cloud.bergmania.dk` |
| Dev | `<club>.clubs.dev.cloud.bergmania.dk` |

DNS has wildcard CNAMEs `*.clubs.cloud.bergmania.dk` and `*.clubs.dev.cloud.bergmania.dk` pointing at `dns.umbraco.io`, so a new club needs no DNS change. Umbraco Cloud doesn't take wildcard hostnames, so add each club's hostname in the portal (Configuration > Hostnames) on its environment. Until you do, the hostname gets no certificate on Cloud. Dev and live import the same domain files, so each environment also holds the other's hostnames; they do nothing where the portal doesn't route them.

Locally each club answers on `http://<club>.localhost:27424`. The development certificate only covers `localhost`, so hosts ending in `.localhost` aren't redirected to https. Every other host still is.

To include a club in the acceptance tests, set `CLUB_SITE_URL` as well, for example `CLUB_SITE_URL=http://egeby-fc.localhost:27424`. Without it the club tests are skipped.

- **Colours:** the home node's "Primary colour" and "Accent colour" (Settings tab) override `--pitch` and `--coral` in `club.css`. Only `#rrggbb` values are used.
- **Media:** every club has a root media folder with its own name, holding its crest and a copy of each image the site uses. Each copy has its own file under `wwwroot/media/club-media/<club>`, so deleting one club's media never removes a file another club shows. About 45 MB for 100 clubs.
- **Editors:** at startup and when a club's root is saved, `Features/Clubs` makes a "<club> editors" user group whose content start node is that club and whose media start node is the club's own root media folder (found by a key derived from the club's key, and created when missing; without a usable folder the group loses the Media section rather than see every club's media), with the Editors group's sections and permissions. Add a user to the group and they see only their own club and its media.
- **Shared:** document types, templates, dictionary, forms, the opponent clubs and their crests, and member accounts. One account signs in on every club's site, but each club has its own member group (for example "Havnebyen FC members"), and a club's members' area only opens for its group. Registering on a club puts the account in that club's group; a signed-in member of another club is offered to join on the login page. The groups and the access rules are made in code (`Features/Members`), since uSync doesn't carry them.
- **Search engines and link previews:** each club serves its own `/robots.txt` and `/sitemap.xml` (`Features/Seo`), with both languages and hreflang links. Every page has a canonical URL, a description (the page's SEO description, else its teaser or intro, else the club's text) and Open Graph tags for link previews.
- **Images** go through the resizer as WebP in a few widths (`srcset`), so an editor's full-size upload never reaches the browser as is (`Features/Site/ImageExtensions.cs`).
- **Club colours** are adjusted for contrast (`Features/Site/ClubTheme.cs`): the primary colour is darkened until text on it reads at 4.5:1, and text on the accent colour is ink or white, whichever reads better.
- **Privacy page:** every club has one, linked from the footer, the contact form and the sign-up form. To write its own, a club makes a content page and picks it as "Privacy page" on its home node (Settings tab), in one language or both. Until then `/privatliv/` and `/en/privacy/` show the standard text (`Features/Privacy`), and with a page of its own they redirect to it. The standard text says what the code does with personal data, so it lives in `Views/Partials/Privacy` and ships with the code. Update it when a form, a cookie or an external service changes. `Privacy:Controller` and `Privacy:ContactEmail` name who is responsible; without them it names the club and its email. It's a draft until it has been legally reviewed, and the page says so.
- **Security headers** (`Features/Security`): `nosniff`, a referrer policy, a permissions policy, `frame-ancestors 'self'` and HSTS on https. A full Content-Security-Policy is still to come.
- **Form emails per club:** the contact form and the newsletter signup are shared, but the Automate automations `contactSubmitted` and `newsletterSignup` send each entry to the club it was posted on. The custom action "Get club for form entry" (`Features/FormEmails`) finds the club from the page the form sat on and returns its name and the email address on its home page. A club with no email address fails the run, which shows in the automation's run log.

If a startup import is stopped halfway, uSync keeps its startup status as running and skips every later startup import ("Startup is already running"). Run the import from the uSync dashboard instead.

## Regenerating the images

```bash
python3 tools/media/generate_media.py
```

The script keeps every file's path and pixel size, so the media items in uSync keep pointing at them. On Umbraco Cloud, the media sync at startup replaces a file in blob storage only when it's byte for byte a file an earlier version shipped (listed in `Features/MediaFiles/replaceable-media.sha256`). Add the old hashes there when you replace images that are already deployed.

## License

MIT, see [LICENSE](LICENSE). Third-party parts are listed in [NOTICE.md](NOTICE.md).
