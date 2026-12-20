namespace FootballClub.Features.TestData;

/// <summary>Configuration section <c>TestDataCleanup</c>.</summary>
public sealed class TestDataCleanupOptions
{
    public const string Section = "TestDataCleanup";

    /// <summary>Only data older than this is deleted, so a test run in progress keeps its data.</summary>
    public TimeSpan MinimumAge { get; init; } = TimeSpan.FromMinutes(30);

    /// <summary>Wait after startup before the first run.</summary>
    public TimeSpan Delay { get; init; } = TimeSpan.FromMinutes(5);

    public TimeSpan Period { get; init; } = TimeSpan.FromHours(1);
}
