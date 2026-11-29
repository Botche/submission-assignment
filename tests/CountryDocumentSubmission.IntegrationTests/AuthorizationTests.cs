using System.Net;
using CountryDocumentSubmission.Application.Dtos;
using static CountryDocumentSubmission.Infrastructure.Persistence.SeedData;

namespace CountryDocumentSubmission.IntegrationTests;

public class AuthorizationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _bgEditor = factory.ClientFor(BgEditor);
    private readonly HttpClient _bgReviewer = factory.ClientFor(BgReviewer);

    private async Task<SubmissionDto> PendingReviewAsync(Guid? reviewerId = null)
    {
        reviewerId ??= BgReviewer;
        var s = await _bgEditor.CreateSubmissionOkAsync();
        await (await _bgEditor.PostActionAsync(s.Id, "submit", new { reviewerId })).EnsureStatusAsync(HttpStatusCode.OK);
        return s;
    }

    [Theory]
    [InlineData(null)]
    [InlineData("99999999-9999-9999-9999-999999999999")]
    [InlineData("not-a-guid")]
    public async Task Missing_or_unknown_user_returns_401(string? userId)
    {
        var client = factory.CreateClient();
        if (userId is not null) client.DefaultRequestHeaders.Add("X-User-Id", userId);

        await (await client.GetAsync("/api/v1/submissions")).EnsureStatusAsync(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Reviewer_cannot_create_or_submit()
    {
        await (await _bgReviewer.CreateSubmissionAsync()).EnsureStatusAsync(HttpStatusCode.Forbidden);

        var s = await _bgEditor.CreateSubmissionOkAsync();
        await (await _bgReviewer.PostActionAsync(s.Id, "submit", new { reviewerId = BgReviewer2 }))
            .EnsureStatusAsync(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Editor_cannot_create_in_another_country()
    {
        await (await _bgEditor.CreateSubmissionAsync("RO")).EnsureStatusAsync(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Editor_cannot_approve_or_return()
    {
        var s = await PendingReviewAsync();

        await (await _bgEditor.PostActionAsync(s.Id, "approve", new { })).EnsureStatusAsync(HttpStatusCode.Forbidden);
        await (await _bgEditor.PostActionAsync(s.Id, "return", new { comment = "No" })).EnsureStatusAsync(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Non_assigned_reviewer_in_same_country_cannot_decide()
    {
        var s = await PendingReviewAsync(BgReviewer);
        var otherReviewer = factory.ClientFor(BgReviewer2);

        await (await otherReviewer.PostActionAsync(s.Id, "approve", new { })).EnsureStatusAsync(HttpStatusCode.Forbidden);
        await (await otherReviewer.PostActionAsync(s.Id, "return", new { comment = "No" })).EnsureStatusAsync(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Users_from_another_country_get_404()
    {
        var s = await PendingReviewAsync();
        var roReviewer = factory.ClientFor(RoReviewer);
        var roEditor = factory.ClientFor(RoEditor);

        await (await roReviewer.GetAsync($"/api/v1/submissions/{s.Id}")).EnsureStatusAsync(HttpStatusCode.NotFound);
        await (await roReviewer.GetAsync($"/api/v1/submissions/{s.Id}/history")).EnsureStatusAsync(HttpStatusCode.NotFound);
        await (await roReviewer.GetAsync($"/api/v1/submissions/{s.Id}/documents/1/content")).EnsureStatusAsync(HttpStatusCode.NotFound);
        await (await roReviewer.PostActionAsync(s.Id, "approve", new { })).EnsureStatusAsync(HttpStatusCode.NotFound);
        await (await roEditor.PostActionAsync(s.Id, "cancel", new { reason = "x" })).EnsureStatusAsync(HttpStatusCode.NotFound);
    }

    public static TheoryData<Guid> IneligibleReviewers => new() { RoReviewer, RoEditor, BgEditor, Guid.NewGuid() };

    [Theory]
    [MemberData(nameof(IneligibleReviewers))]
    public async Task Submitting_to_an_ineligible_reviewer_returns_400(Guid reviewerId)
    {
        var s = await _bgEditor.CreateSubmissionOkAsync();

        await (await _bgEditor.PostActionAsync(s.Id, "submit", new { reviewerId })).EnsureStatusAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task User_with_both_roles_cannot_review_own_submission()
    {
        var both = factory.ClientFor(BgEditorAndReviewer);
        var s = await both.CreateSubmissionOkAsync();

        await (await both.PostActionAsync(s.Id, "submit", new { reviewerId = BgEditorAndReviewer }))
            .EnsureStatusAsync(HttpStatusCode.BadRequest);

        var reviewers = await both.GetOkAsync<List<ReviewerDto>>("/api/v1/countries/BG/reviewers");
        Assert.DoesNotContain(reviewers, r => r.Id == BgEditorAndReviewer);
    }

    [Fact]
    public async Task User_with_both_roles_can_review_someone_elses_submission()
    {
        var s = await PendingReviewAsync(BgEditorAndReviewer);
        var both = factory.ClientFor(BgEditorAndReviewer);

        await (await both.PostActionAsync(s.Id, "approve", new { })).EnsureStatusAsync(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Multi_country_reviewer_can_review_in_each_country()
    {
        var roSubmission = await factory.ClientFor(RoEditor).CreateSubmissionOkAsync("RO");
        await factory.ClientFor(RoEditor).PostActionAsync(roSubmission.Id, "submit", new { reviewerId = MultiCountryReviewer });

        await (await factory.ClientFor(MultiCountryReviewer).PostActionAsync(roSubmission.Id, "approve", new { }))
            .EnsureStatusAsync(HttpStatusCode.OK);
    }

    [Fact]
    public async Task List_only_returns_submissions_from_the_users_countries()
    {
        var bg = await _bgEditor.CreateSubmissionOkAsync("BG");
        var ro = await factory.ClientFor(RoEditor).CreateSubmissionOkAsync("RO");

        var bgList = await _bgReviewer.GetOkAsync<List<SubmissionSummaryDto>>("/api/v1/submissions");
        Assert.Contains(bgList, x => x.Id == bg.Id);
        Assert.All(bgList, x => Assert.Equal("BG", x.CountryCode));

        var roList = await factory.ClientFor(RoReviewer).GetOkAsync<List<SubmissionSummaryDto>>("/api/v1/submissions");
        Assert.Contains(roList, x => x.Id == ro.Id);
        Assert.All(roList, x => Assert.Equal("RO", x.CountryCode));

        var both = await factory.ClientFor(MultiCountryReviewer).GetOkAsync<List<SubmissionSummaryDto>>("/api/v1/submissions");
        Assert.Contains(both, x => x.Id == bg.Id);
        Assert.Contains(both, x => x.Id == ro.Id);
    }

    [Fact]
    public async Task Reviewer_cannot_change_title()
    {
        var s = await _bgEditor.CreateSubmissionOkAsync();

        await (await _bgReviewer.PatchTitleAsync(s.Id, "Hijacked")).EnsureStatusAsync(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Eligible_reviewers_are_the_countrys_reviewers()
    {
        var reviewers = await _bgEditor.GetOkAsync<List<ReviewerDto>>("/api/v1/countries/bg/reviewers");

        Assert.Equal(
            new HashSet<Guid> { BgReviewer, BgReviewer2, BgEditorAndReviewer, MultiCountryReviewer },
            reviewers.Select(r => r.Id).ToHashSet());
    }

    [Fact]
    public async Task Eligible_reviewers_of_another_country_return_404()
    {
        await (await _bgEditor.GetAsync("/api/v1/countries/RO/reviewers")).EnsureStatusAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task List_can_be_filtered_by_status()
    {
        var pending = await PendingReviewAsync();
        var draft = await _bgEditor.CreateSubmissionOkAsync();

        var list = await _bgEditor.GetOkAsync<List<SubmissionSummaryDto>>("/api/v1/submissions?status=PendingReview");
        Assert.Contains(list, x => x.Id == pending.Id);
        Assert.DoesNotContain(list, x => x.Id == draft.Id);
    }
}
