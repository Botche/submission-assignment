using System.Net;
using System.Security.Cryptography;
using System.Text;
using CountryDocumentSubmission.Application.Dtos;
using CountryDocumentSubmission.Domain.Enums;
using static CountryDocumentSubmission.Infrastructure.Persistence.SeedData;

namespace CountryDocumentSubmission.IntegrationTests;

public class WorkflowTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _editor = factory.ClientFor(BgEditor);
    private readonly HttpClient _reviewer = factory.ClientFor(BgReviewer);

    [Fact]
    public async Task Happy_path_completes_and_audits_every_step_in_order()
    {
        var s = await _editor.CreateSubmissionOkAsync();

        await (await _editor.PostActionAsync(s.Id, "submit", new { reviewerId = BgReviewer })).EnsureStatusAsync(HttpStatusCode.OK);
        await (await _reviewer.PostActionAsync(s.Id, "approve", new { comment = "Looks good" })).EnsureStatusAsync(HttpStatusCode.OK);
        await (await _editor.PostActionAsync(s.Id, "distribute", new { recipient = "Regional office" })).EnsureStatusAsync(HttpStatusCode.OK);

        var final = await _editor.GetOkAsync<SubmissionDto>($"/api/v1/submissions/{s.Id}");
        Assert.Equal(SubmissionStatus.Completed, final.Status);
        Assert.Equal("Regional office", final.RecipientName);
        Assert.Equal(s.CurrentDocument.Id, final.ApprovedDocumentId);
        Assert.Equal(DateTimeKind.Utc, final.CreatedAt.Kind);
        Assert.Equal(DateTimeKind.Utc, final.CompletedAt!.Value.Kind);

        var history = await _editor.GetOkAsync<List<AuditEntryDto>>($"/api/v1/submissions/{s.Id}/history");
        Assert.Equal(
            [AuditAction.Created, AuditAction.Submitted, AuditAction.Approved, AuditAction.Distributed],
            history.Select(h => h.Action));
        Assert.All(history, h => Assert.Equal(s.CurrentDocument.Id, h.DocumentId));
        Assert.Equal(BgReviewer, history[1].ReviewerId);
    }

    [Fact]
    public async Task Return_and_resubmit_keeps_every_version_and_approves_the_latest()
    {
        var s = await _editor.CreateSubmissionOkAsync(content: "%PDF original");
        var v1 = s.CurrentDocument;

        await _editor.PostActionAsync(s.Id, "submit", new { reviewerId = BgReviewer });
        await (await _reviewer.PostActionAsync(s.Id, "return", new { comment = "Add the cost table" })).EnsureStatusAsync(HttpStatusCode.OK);
        await (await _editor.UploadVersionAsync(s.Id, "%PDF revised")).EnsureStatusAsync(HttpStatusCode.Created);
        await (await _editor.PostActionAsync(s.Id, "submit", new { reviewerId = BgReviewer })).EnsureStatusAsync(HttpStatusCode.OK);
        await (await _reviewer.PostActionAsync(s.Id, "approve", new { })).EnsureStatusAsync(HttpStatusCode.OK);

        var documents = await _editor.GetOkAsync<List<DocumentDto>>($"/api/v1/submissions/{s.Id}/documents");
        Assert.Equal([1, 2], documents.Select(d => d.Version));
        var v2 = documents[1];

        Assert.Equal(v1, documents[0]);
        Assert.Equal("%PDF original", await _editor.GetStringAsync($"/api/v1/submissions/{s.Id}/documents/1/content"));
        Assert.Equal("%PDF revised", await _editor.GetStringAsync($"/api/v1/submissions/{s.Id}/documents/2/content"));

        var final = await _editor.GetOkAsync<SubmissionDto>($"/api/v1/submissions/{s.Id}");
        Assert.Equal(SubmissionStatus.Approved, final.Status);
        Assert.Equal(v2.Id, final.ApprovedDocumentId);

        var history = await _editor.GetOkAsync<List<AuditEntryDto>>($"/api/v1/submissions/{s.Id}/history");
        Assert.Equal(
            [
                (AuditAction.Created, 1), (AuditAction.Submitted, 1), (AuditAction.Returned, 1),
                (AuditAction.DocumentUploaded, 2), (AuditAction.Submitted, 2), (AuditAction.Approved, 2)
            ],
            history.Select(h => (h.Action, h.DocumentVersion ?? 0)));
        Assert.Equal("Add the cost table", history[2].Comment);
    }

    [Fact]
    public async Task Approved_document_is_locked()
    {
        var s = await _editor.CreateSubmissionOkAsync();
        await _editor.PostActionAsync(s.Id, "submit", new { reviewerId = BgReviewer });
        await _reviewer.PostActionAsync(s.Id, "approve", new { });

        await (await _editor.UploadVersionAsync(s.Id, "%PDF sneaky")).EnsureStatusAsync(HttpStatusCode.Conflict);
        await (await _editor.PostActionAsync(s.Id, "cancel", new { reason = "Changed mind" })).EnsureStatusAsync(HttpStatusCode.Conflict);

        var documents = await _editor.GetOkAsync<List<DocumentDto>>($"/api/v1/submissions/{s.Id}/documents");
        Assert.Single(documents);
    }

    [Fact]
    public async Task Concurrent_uploads_never_fail_with_500_or_duplicate_versions()
    {
        var s = await _editor.CreateSubmissionOkAsync();

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 5).Select(i => factory.ClientFor(BgEditor).UploadVersionAsync(s.Id, $"%PDF {i}")));

        Assert.All(responses, r => Assert.Contains(r.StatusCode, new[] { HttpStatusCode.Created, HttpStatusCode.Conflict }));

        var documents = await _editor.GetOkAsync<List<DocumentDto>>($"/api/v1/submissions/{s.Id}/documents");
        var created = responses.Count(r => r.StatusCode == HttpStatusCode.Created);
        Assert.Equal(Enumerable.Range(1, created + 1), documents.Select(d => d.Version));

        var current = await _editor.GetOkAsync<SubmissionDto>($"/api/v1/submissions/{s.Id}");
        Assert.Equal(documents[^1].Id, current.CurrentDocument.Id);
    }

    [Fact]
    public async Task Title_can_be_changed_while_draft_and_is_audited()
    {
        var s = await _editor.CreateSubmissionOkAsync();

        await (await _editor.PatchTitleAsync(s.Id, "  Revised title  ")).EnsureStatusAsync(HttpStatusCode.OK);

        var updated = await _editor.GetOkAsync<SubmissionDto>($"/api/v1/submissions/{s.Id}");
        Assert.Equal("Revised title", updated.Title);

        var history = await _editor.GetOkAsync<List<AuditEntryDto>>($"/api/v1/submissions/{s.Id}/history");
        Assert.Equal(AuditAction.TitleChanged, history[^1].Action);
    }

    [Fact]
    public async Task Title_is_locked_while_pending_review()
    {
        var s = await _editor.CreateSubmissionOkAsync();
        await _editor.PostActionAsync(s.Id, "submit", new { reviewerId = BgReviewer });

        await (await _editor.PatchTitleAsync(s.Id, "Too late")).EnsureStatusAsync(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Invalid_transitions_return_409()
    {
        var s = await _editor.CreateSubmissionOkAsync();

        await (await _editor.PostActionAsync(s.Id, "distribute", new { recipient = "Anyone" })).EnsureStatusAsync(HttpStatusCode.Conflict);

        await _editor.PostActionAsync(s.Id, "submit", new { reviewerId = BgReviewer });
        await _reviewer.PostActionAsync(s.Id, "approve", new { });
        await (await _reviewer.PostActionAsync(s.Id, "approve", new { })).EnsureStatusAsync(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Return_without_comment_is_rejected()
    {
        var s = await _editor.CreateSubmissionOkAsync();
        await _editor.PostActionAsync(s.Id, "submit", new { reviewerId = BgReviewer });

        await (await _reviewer.PostActionAsync(s.Id, "return", new { comment = " " })).EnsureStatusAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Cancel_before_approval_requires_reason_and_is_terminal()
    {
        var s = await _editor.CreateSubmissionOkAsync();

        await (await _editor.PostActionAsync(s.Id, "cancel", new { reason = "" })).EnsureStatusAsync(HttpStatusCode.BadRequest);
        await (await _editor.PostActionAsync(s.Id, "cancel", new { reason = "Duplicate" })).EnsureStatusAsync(HttpStatusCode.OK);
        await (await _editor.PostActionAsync(s.Id, "submit", new { reviewerId = BgReviewer })).EnsureStatusAsync(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Server_computes_size_and_hash()
    {
        const string content = "%PDF-1.7 real content";
        var form = HttpClientExtensions.PdfForm(content);
        form.Add(new StringContent("Title"), "title");
        form.Add(new StringContent("BG"), "countryCode");
        form.Add(new StringContent("deadbeef"), "sha256");
        form.Add(new StringContent("1"), "sizeBytes");

        var response = await _editor.PostAsync("/api/v1/submissions", form);
        await response.EnsureStatusAsync(HttpStatusCode.Created);
        var s = await System.Net.Http.Json.HttpContentJsonExtensions.ReadFromJsonAsync<SubmissionDto>(response.Content, ApiFactory.Json);

        var bytes = Encoding.UTF8.GetBytes(content);
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(bytes)), s!.CurrentDocument.Sha256);
        Assert.Equal(bytes.Length, s.CurrentDocument.SizeBytes);
        Assert.Equal("application/pdf", s.CurrentDocument.ContentType);
    }

    [Fact]
    public async Task Create_without_file_returns_400()
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent("No file"), "title" },
            { new StringContent("BG"), "countryCode" }
        };

        await (await _editor.PostAsync("/api/v1/submissions", form)).EnsureStatusAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_with_disallowed_file_type_returns_400()
    {
        var form = HttpClientExtensions.PdfForm("MZ...", "malware.exe");
        form.Add(new StringContent("Title"), "title");
        form.Add(new StringContent("BG"), "countryCode");

        await (await _editor.PostAsync("/api/v1/submissions", form)).EnsureStatusAsync(HttpStatusCode.BadRequest);
    }
}
