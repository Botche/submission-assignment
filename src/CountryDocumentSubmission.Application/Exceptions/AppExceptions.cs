namespace CountryDocumentSubmission.Application.Exceptions;

/// <summary>Missing resource, or one in a country the caller cannot see (maps to 404).</summary>
public sealed class NotFoundException(string message) : Exception(message);

/// <summary>The caller can see the resource but lacks the role for the action (maps to 403).</summary>
public sealed class ForbiddenException(string message) : Exception(message);

/// <summary>Invalid request input (maps to 400).</summary>
public sealed class ValidationException(string message) : Exception(message);
