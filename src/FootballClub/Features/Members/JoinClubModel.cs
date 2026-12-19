using Umbraco.Cms.Web.Common.PublishedModels;

namespace FootballClub.Features.Members;

/// <summary>The offer to join a club, for a signed-in member who isn't in it yet.</summary>
public sealed record JoinClubModel(Home Home, string RedirectUrl);
