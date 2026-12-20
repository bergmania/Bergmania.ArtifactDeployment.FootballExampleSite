using FootballClub.Features.Matches;
using Microsoft.AspNetCore.Http;

namespace FootballClub.UnitTests.Matches;

public sealed class PagingTests
{
    private static Paging From(string query)
    {
        DefaultHttpContext context = new();
        context.Request.QueryString = new QueryString(query);
        return Paging.From(context.Request, pageSize: 20);
    }

    [Test]
    [Arguments("", 1)]
    [Arguments("?page=3", 3)]
    [Arguments("?page=0", 1)]
    [Arguments("?page=-2", 1)]
    [Arguments("?page=abc", 1)]
    [Arguments("?page=2.5", 1)]
    public async Task From_QueryString_ReadsPageOrFallsBackToFirst(string query, int expected)
    {
        await Assert.That(From(query).Page).IsEqualTo(expected);
    }

    [Test]
    [Arguments(0, 1)]
    [Arguments(20, 1)]
    [Arguments(21, 2)]
    public async Task PageCount_Total_RoundsUpAndIsAtLeastOne(int total, int expected)
    {
        await Assert.That(From("").PageCount(total)).IsEqualTo(expected);
    }

    [Test]
    public async Task IsBeyond_PageAfterTheLast_IsTrue()
    {
        await Assert.That(From("?page=3").IsBeyond(41)).IsFalse();
        await Assert.That(From("?page=4").IsBeyond(41)).IsTrue();
    }

    [Test]
    public async Task Skip_ThirdPage_SkipsTwoPages()
    {
        await Assert.That(From("?page=3").Skip).IsEqualTo(40);
    }
}
