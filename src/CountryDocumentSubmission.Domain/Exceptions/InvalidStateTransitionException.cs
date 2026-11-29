namespace CountryDocumentSubmission.Domain.Exceptions;

public sealed class InvalidStateTransitionException(string message) : DomainException(message);
