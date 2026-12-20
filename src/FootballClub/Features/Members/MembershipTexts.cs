using System.Globalization;
using Umbraco.Cms.Core.Dictionary;

namespace FootballClub.Features.Members;

/// <summary>
/// Membership texts from the Umbraco dictionary, with built-in Danish and English fallbacks. Dictionary items are
/// imported with content from the uSync dashboard, so a new text works before that import has run.
/// </summary>
public sealed class MembershipTexts(ICultureDictionaryFactory cultureDictionaryFactory)
{
    public const string AlreadyRegistered = "Member.AlreadyRegistered";
    public const string JoinIntro = "Member.JoinIntro";
    public const string Join = "Member.Join";
    public const string TooManySignUps = "Member.TooManySignUps";

    private static readonly Dictionary<string, (string Danish, string English)> Fallbacks = new()
    {
        [AlreadyRegistered] = ("Du har allerede en konto. Log ind for at blive medlem af klubben.", "You already have an account. Log in to join the club."),
        [JoinIntro] = ("Du er logget ind, men er ikke medlem af {0}. Vil du være medlem? Klubben får dit navn og din e-mail.", "You're logged in, but not a member of {0}. Do you want to join? The club gets your name and email."),
        [Join] = ("Bliv medlem", "Join the club"),
        [TooManySignUps] = ("Der er oprettet for mange konti herfra. Prøv igen om lidt.", "Too many accounts have been created from here. Try again later."),
    };

    /// <summary>The text in the current request's culture.</summary>
    public string Get(string key, params object[] args)
    {
        string? text = cultureDictionaryFactory.CreateDictionary()[key];
        if (string.IsNullOrWhiteSpace(text) && Fallbacks.TryGetValue(key, out var fallback))
        {
            text = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "da" ? fallback.Danish : fallback.English;
        }

        return args.Length == 0 ? text ?? key : string.Format(CultureInfo.CurrentCulture, text ?? key, args);
    }
}
