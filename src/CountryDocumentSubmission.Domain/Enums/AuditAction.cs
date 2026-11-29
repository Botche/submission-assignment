namespace CountryDocumentSubmission.Domain.Enums;

public enum AuditAction
{
    Created = 1,
    DocumentUploaded = 2,
    TitleChanged = 3,
    Submitted = 4,
    Approved = 5,
    Returned = 6,
    Distributed = 7,
    Cancelled = 8
}
