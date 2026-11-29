namespace CountryDocumentSubmission.Domain.Entities;

public class User
{
    public int Id { get; set; }
    public required string Name { get; set; }

    public List<UserCountryRole> CountryRoles { get; set; } = [];
}
