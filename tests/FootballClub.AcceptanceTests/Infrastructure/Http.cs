namespace FootballClub.AcceptanceTests.Infrastructure;

/// <summary>
/// One shared HttpClient for the plain HTTP tests. Redirects are not followed, so a test can assert on them.
/// </summary>
public static class Http
{
    public static HttpClient Client { get; } = Create();

    public static async Task<(HttpResponseMessage Response, string Body)> GetAsync(string path, CancellationToken cancellationToken = default)
    {
        HttpResponseMessage response = await Client.GetAsync(TestSettings.Url(path), cancellationToken);
        string body = await response.Content.ReadAsStringAsync(cancellationToken);
        return (response, body);
    }

    private static HttpClient Create()
    {
        var handler = new SocketsHttpHandler { AllowAutoRedirect = false };
        if (TestSettings.IsLocal(TestSettings.BaseUrl))
        {
            // The local dev certificate is self-signed.
            handler.SslOptions.RemoteCertificateValidationCallback = (_, _, _, _) => true;
        }

        var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(60) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("FootballClub.AcceptanceTests/1.0");
        return client;
    }
}
