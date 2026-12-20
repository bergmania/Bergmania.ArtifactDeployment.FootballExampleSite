using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Persistence.Querying;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Infrastructure.BackgroundJobs;
using Umbraco.Forms.Core.Models;
using Umbraco.Forms.Core.Persistence.Dtos;
using Umbraco.Forms.Core.Services;

namespace FootballClub.Features.TestData;

/// <summary>
/// Deletes what the acceptance tests leave behind: member accounts and form entries with a
/// <see cref="TestEmails"/> address, once they are older than <see cref="TestDataCleanupOptions.MinimumAge"/>.
/// </summary>
public sealed class TestDataCleanupJob(
    IMemberService memberService,
    IFormService formService,
    IRecordService recordService,
    TimeProvider timeProvider,
    IOptions<TestDataCleanupOptions> options,
    ILogger<TestDataCleanupJob> logger) : IRecurringBackgroundJob
{
    private const int PageSize = 200;

    public TimeSpan Period => options.Value.Period;

    public TimeSpan Delay => options.Value.Delay;

    public ServerRole[] ServerRoles => [ServerRole.Single, ServerRole.SchedulingPublisher];

    public event EventHandler PeriodChanged { add { } remove { } }

    public async Task RunJobAsync()
    {
        DateTime cutoff = timeProvider.GetUtcNow().UtcDateTime - options.Value.MinimumAge;
        int members = DeleteMembers(cutoff);
        int entries = await DeleteFormEntriesAsync(cutoff);
        if (members > 0 || entries > 0)
        {
            logger.LogInformation("Deleted {MemberCount} test members and {EntryCount} test form entries", members, entries);
        }
    }

    private int DeleteMembers(DateTime cutoff)
    {
        // Collect first: deleting while paging would shift the pages.
        List<IMember> old = [];
        long page = 0;
        long total;
        do
        {
            IEnumerable<IMember> batch = memberService.FindByEmail(TestEmails.Prefix, page++, PageSize, out total, StringPropertyMatchType.StartsWith);
            old.AddRange(batch.Where(m => TestEmails.IsTestEmail(m.Email) && m.CreateDate < cutoff));
        }
        while (page * PageSize < total);

        foreach (IMember member in old)
        {
            memberService.Delete(member);
        }

        return old.Count;
    }

    private async Task<int> DeleteFormEntriesAsync(DateTime cutoff)
    {
        int deleted = 0;
        foreach (Form form in formService.Get().Where(f => f.AllFields.Any(field => field.Alias == "email")))
        {
            List<Record> old = recordService.GetAllRecords(form, true)
                .Where(r => r.Created < cutoff && TestEmails.IsTestEmail(r.GetRecordFieldByAlias("email")?.ValuesAsString()))
                .ToList();
            foreach (Record record in old)
            {
                await recordService.DeleteAsync(record, form);
                deleted++;
            }
        }

        return deleted;
    }
}
