using CountryDocumentSubmission.Application.Exceptions;
using CountryDocumentSubmission.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;

namespace CountryDocumentSubmission.Api.Errors;

/// <summary>The single place where exceptions are translated to HTTP status codes (as ProblemDetails).</summary>
public sealed class ApiExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            ValidationException or DomainValidationException => (StatusCodes.Status400BadRequest, "Invalid request"),
            ForbiddenException => (StatusCodes.Status403Forbidden, "Forbidden"),
            NotFoundException => (StatusCodes.Status404NotFound, "Not found"),
            InvalidStateTransitionException => (StatusCodes.Status409Conflict, "Invalid state transition"),
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "Concurrent update"),
            _ => (0, string.Empty)
        };

        if (status == 0) return false; // Unknown error: let the default handler return 500.

        var detail = exception is DbUpdateConcurrencyException
            ? "The submission was changed by another request. Reload and try again."
            : exception.Message;

        context.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = { Status = status, Title = title, Detail = detail }
        });
    }
}
