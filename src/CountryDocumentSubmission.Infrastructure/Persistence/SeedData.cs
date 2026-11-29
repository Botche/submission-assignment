using CountryDocumentSubmission.Domain.Entities;
using CountryDocumentSubmission.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CountryDocumentSubmission.Infrastructure.Persistence;

/// <summary>Fictional users and countries. Listed in the README for use with the X-User-Id header.</summary>
public static class SeedData
{
    public const int Bulgaria = 1;
    public const int Romania = 2;

    public const int BgEditor = 1;
    public const int BgReviewer = 2;
    public const int BgReviewer2 = 3;
    public const int RoEditor = 4;
    public const int RoReviewer = 5;
    public const int BgEditorAndReviewer = 6;
    public const int MultiCountryReviewer = 7;

    public static void Apply(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Country>().HasData(
            new Country { Id = Bulgaria, Code = "BG", Name = "Bulgaria" },
            new Country { Id = Romania, Code = "RO", Name = "Romania" });

        modelBuilder.Entity<User>().HasData(
            new User { Id = BgEditor, Name = "Elena Petrova" },
            new User { Id = BgReviewer, Name = "Ivan Georgiev" },
            new User { Id = BgReviewer2, Name = "Maria Dimitrova" },
            new User { Id = RoEditor, Name = "Andrei Popescu" },
            new User { Id = RoReviewer, Name = "Ioana Ionescu" },
            new User { Id = BgEditorAndReviewer, Name = "Nikolai Stoyanov" },
            new User { Id = MultiCountryReviewer, Name = "Sofia Marin" });

        modelBuilder.Entity<UserCountryRole>().HasData(
            new UserCountryRole { Id = 1, UserId = BgEditor, CountryId = Bulgaria, Role = Role.Editor },
            new UserCountryRole { Id = 2, UserId = BgReviewer, CountryId = Bulgaria, Role = Role.Reviewer },
            new UserCountryRole { Id = 3, UserId = BgReviewer2, CountryId = Bulgaria, Role = Role.Reviewer },
            new UserCountryRole { Id = 4, UserId = RoEditor, CountryId = Romania, Role = Role.Editor },
            new UserCountryRole { Id = 5, UserId = RoReviewer, CountryId = Romania, Role = Role.Reviewer },
            new UserCountryRole { Id = 6, UserId = BgEditorAndReviewer, CountryId = Bulgaria, Role = Role.Editor },
            new UserCountryRole { Id = 7, UserId = BgEditorAndReviewer, CountryId = Bulgaria, Role = Role.Reviewer },
            new UserCountryRole { Id = 8, UserId = MultiCountryReviewer, CountryId = Bulgaria, Role = Role.Reviewer },
            new UserCountryRole { Id = 9, UserId = MultiCountryReviewer, CountryId = Romania, Role = Role.Reviewer });
    }
}
