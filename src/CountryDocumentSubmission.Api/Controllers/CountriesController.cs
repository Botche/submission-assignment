using CountryDocumentSubmission.Application.Dtos;
using CountryDocumentSubmission.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace CountryDocumentSubmission.Api.Controllers;

[ApiController]
[Route("api/v1/countries")]
[Produces("application/json")]
public sealed class CountriesController(SubmissionQueries queries) : ControllerBase
{
    /// <summary>Reviewers the caller can assign a submission to in this country.</summary>
    [HttpGet("{countryCode}/reviewers")]
    public Task<IReadOnlyList<ReviewerDto>> Reviewers(string countryCode, CancellationToken ct) =>
        queries.GetEligibleReviewersAsync(countryCode, ct);
}
