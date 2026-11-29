using CountryDocumentSubmission.Domain.Enums;

namespace CountryDocumentSubmission.Domain.Entities;

public class UserCountryRole
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User? User { get; set; }
    public Guid CountryId { get; set; }
    public Country? Country { get; set; }
    public Role Role { get; set; }
}
