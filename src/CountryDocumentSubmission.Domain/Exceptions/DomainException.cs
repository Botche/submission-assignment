namespace CountryDocumentSubmission.Domain.Exceptions;

public abstract class DomainException(string message) : Exception(message);

/// <summary>The requested action is not allowed in the submission's current status (maps to 409).</summary>
public sealed class InvalidStateTransitionException(string message) : DomainException(message);

/// <summary>Input does not satisfy a domain rule, e.g. a missing comment (maps to 400).</summary>
public sealed class DomainValidationException(string message) : DomainException(message);
