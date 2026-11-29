using CountryDocumentSubmission.Api.Contracts;
using CountryDocumentSubmission.Application.Dtos;
using CountryDocumentSubmission.Application.Services;
using CountryDocumentSubmission.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace CountryDocumentSubmission.Api.Controllers;

/// <summary>Thin HTTP adapter: binds input, calls the Application layer, shapes the response.</summary>
[ApiController]
[Route("api/v1/submissions")]
[Produces("application/json")]
public sealed class SubmissionsController(SubmissionService workflow, SubmissionQueries queries) : ControllerBase
{
    [HttpPost]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<SubmissionDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromForm] CreateSubmissionForm form, CancellationToken ct)
    {
        var id = await workflow.CreateAsync(form.CountryCode, form.Title, ToUpload(form.File), ct);
        return CreatedAtAction(nameof(Get), new { submissionId = id }, await queries.GetAsync(id, ct));
    }

    [HttpGet]
    public Task<IReadOnlyList<SubmissionSummaryDto>> List([FromQuery] SubmissionStatus? status, CancellationToken ct) =>
        queries.ListAsync(status, ct);

    [HttpGet("{submissionId:guid}")]
    public Task<SubmissionDto> Get(Guid submissionId, CancellationToken ct) => queries.GetAsync(submissionId, ct);

    [HttpPatch("{submissionId:guid}")]
    public async Task<SubmissionDto> ChangeTitle(Guid submissionId, ChangeTitleRequest request, CancellationToken ct)
    {
        await workflow.ChangeTitleAsync(submissionId, request.Title, ct);
        return await queries.GetAsync(submissionId, ct);
    }

    [HttpPost("{submissionId:guid}/documents")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<DocumentDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> UploadDocument(Guid submissionId, [FromForm] UploadDocumentForm form, CancellationToken ct)
    {
        var document = await workflow.UploadDocumentAsync(submissionId, ToUpload(form.File), ct);
        return CreatedAtAction(nameof(GetDocumentContent), new { submissionId, version = document.Version }, document);
    }

    [HttpGet("{submissionId:guid}/documents")]
    public Task<IReadOnlyList<DocumentDto>> ListDocuments(Guid submissionId, CancellationToken ct) =>
        queries.ListDocumentsAsync(submissionId, ct);

    [HttpGet("{submissionId:guid}/documents/{version:int}/content")]
    [Produces("application/octet-stream")]
    public async Task<IActionResult> GetDocumentContent(Guid submissionId, int version, CancellationToken ct)
    {
        var content = await queries.GetDocumentContentAsync(submissionId, version, ct);
        return File(content.Content, content.ContentType, content.FileName);
    }

    [HttpPost("{submissionId:guid}/submit")]
    public async Task<SubmissionDto> Submit(Guid submissionId, SubmitRequest request, CancellationToken ct)
    {
        await workflow.SubmitAsync(submissionId, request.ReviewerId, ct);
        return await queries.GetAsync(submissionId, ct);
    }

    [HttpPost("{submissionId:guid}/approve")]
    public async Task<SubmissionDto> Approve(Guid submissionId, ApproveRequest? request, CancellationToken ct)
    {
        await workflow.ApproveAsync(submissionId, request?.Comment, ct);
        return await queries.GetAsync(submissionId, ct);
    }

    [HttpPost("{submissionId:guid}/return")]
    public async Task<SubmissionDto> Return(Guid submissionId, ReturnRequest request, CancellationToken ct)
    {
        await workflow.ReturnAsync(submissionId, request.Comment, ct);
        return await queries.GetAsync(submissionId, ct);
    }

    [HttpPost("{submissionId:guid}/distribute")]
    public async Task<SubmissionDto> Distribute(Guid submissionId, DistributeRequest request, CancellationToken ct)
    {
        await workflow.DistributeAsync(submissionId, request.Recipient, ct);
        return await queries.GetAsync(submissionId, ct);
    }

    [HttpPost("{submissionId:guid}/cancel")]
    public async Task<SubmissionDto> Cancel(Guid submissionId, CancelRequest request, CancellationToken ct)
    {
        await workflow.CancelAsync(submissionId, request.Reason, ct);
        return await queries.GetAsync(submissionId, ct);
    }

    [HttpGet("{submissionId:guid}/history")]
    public Task<IReadOnlyList<AuditEntryDto>> History(Guid submissionId, CancellationToken ct) =>
        queries.GetHistoryAsync(submissionId, ct);

    private static FileUpload? ToUpload(IFormFile? file) =>
        file is null ? null : new FileUpload(file.FileName, file.ContentType, file.Length, file.OpenReadStream());
}
