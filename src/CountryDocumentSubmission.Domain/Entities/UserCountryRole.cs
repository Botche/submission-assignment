using CountryDocumentSubmission.Domain.Enums;

namespace CountryDocumentSubmission.Domain.Entities;

public class UserCountryRole
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int CountryId { get; set; }
    public Role Role { get; set; }

    public User? User { get; set; }
    public Country? Country { get; set; }
}
