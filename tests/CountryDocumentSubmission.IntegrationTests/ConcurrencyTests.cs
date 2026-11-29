using CountryDocumentSubmission.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static CountryDocumentSubmission.Infrastructure.Persistence.SeedData;

namespace CountryDocumentSubmission.IntegrationTests;

public class ConcurrencyTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Row_version_changes_on_every_update()
    {
        var created = await factory.ClientFor(BgEditor).CreateSubmissionOkAsync();

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var submission = await db.Submissions.SingleAsync(s => s.Id == created.Id);
        var before = submission.RowVersion;

        submission.ChangeTitle("Updated title");
        await db.SaveChangesAsync();

        Assert.NotEqual(before, submission.RowVersion);
    }

    [Fact]
    public async Task Second_writer_with_a_stale_copy_is_rejected()
    {
        var created = await factory.ClientFor(BgEditor).CreateSubmissionOkAsync();

        using var firstScope = factory.Services.CreateScope();
        using var secondScope = factory.Services.CreateScope();
        var first = firstScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var second = secondScope.ServiceProvider.GetRequiredService<AppDbContext>();

        var firstCopy = await first.Submissions.SingleAsync(s => s.Id == created.Id);
        var secondCopy = await second.Submissions.SingleAsync(s => s.Id == created.Id);

        firstCopy.Submit(BgReviewer);
        await first.SaveChangesAsync();

        secondCopy.Cancel("Changed my mind");
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());

        using var verifyScope = factory.Services.CreateScope();
        var stored = await verifyScope.ServiceProvider.GetRequiredService<AppDbContext>()
            .Submissions.SingleAsync(s => s.Id == created.Id);
        Assert.Equal(Domain.Enums.SubmissionStatus.PendingReview, stored.Status);
    }
}
