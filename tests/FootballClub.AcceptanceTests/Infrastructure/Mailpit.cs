using System.Net.Http.Json;
using System.Text.Json;

namespace FootballClub.AcceptanceTests.Infrastructure;

/// <summary>Reads the mail Mailpit caught from the site, through Mailpit's HTTP API.</summary>
public static class Mailpit
{
    private static readonly HttpClient Client = new();

    /// <summary>Waits for a message whose text contains <paramref name="text"/> and returns its summary.</summary>
    public static async Task<JsonElement> WaitForMessageAsync(string text, TimeSpan timeout)
    {
        DateTimeOffset until = DateTimeOffset.UtcNow + timeout;
        while (true)
        {
            JsonElement result = await Client.GetFromJsonAsync<JsonElement>(Url($"api/v1/search?query={Uri.EscapeDataString(text)}"));
            JsonElement messages = result.GetProperty("messages");
            if (messages.GetArrayLength() > 0)
            {
                return messages[0];
            }

            if (DateTimeOffset.UtcNow > until)
            {
                throw new TimeoutException($"No mail containing {text} reached Mailpit within {timeout}.");
            }

            await Task.Delay(TimeSpan.FromSeconds(2));
        }
    }

    /// <summary>The plain text body of a message.</summary>
    public static async Task<string> TextAsync(string id)
    {
        JsonElement message = await Client.GetFromJsonAsync<JsonElement>(Url($"api/v1/message/{id}"));
        return message.GetProperty("Text").GetString() ?? string.Empty;
    }

    private static Uri Url(string path) =>
        new(TestSettings.MailpitUrl ?? throw new InvalidOperationException("MAILPIT_URL is not set."), path);
}
