using CountryDocumentSubmission.Domain.Entities;
using CountryDocumentSubmission.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CountryDocumentSubmission.Infrastructure.Persistence;

public static class SeedData
{
    public static readonly Guid Bulgaria = new("00000000-0000-0000-0002-000000000001");
    public static readonly Guid Romania = new("00000000-0000-0000-0002-000000000002");

    public static readonly Guid BgEditor = new("00000000-0000-0000-0001-000000000001");
    public static readonly Guid BgReviewer = new("00000000-0000-0000-0001-000000000002");
    public static readonly Guid BgReviewer2 = new("00000000-0000-0000-0001-000000000003");
    public static readonly Guid RoEditor = new("00000000-0000-0000-0001-000000000004");
    public static readonly Guid RoReviewer = new("00000000-0000-0000-0001-000000000005");
    public static readonly Guid BgEditorAndReviewer = new("00000000-0000-0000-0001-000000000006");
    public static readonly Guid MultiCountryReviewer = new("00000000-0000-0000-0001-000000000007");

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
            new UserCountryRole { Id = new Guid("00000000-0000-0000-0003-000000000001"), UserId = BgEditor, CountryId = Bulgaria, Role = Role.Editor },
            new UserCountryRole { Id = new Guid("00000000-0000-0000-0003-000000000002"), UserId = BgReviewer, CountryId = Bulgaria, Role = Role.Reviewer },
            new UserCountryRole { Id = new Guid("00000000-0000-0000-0003-000000000003"), UserId = BgReviewer2, CountryId = Bulgaria, Role = Role.Reviewer },
            new UserCountryRole { Id = new Guid("00000000-0000-0000-0003-000000000004"), UserId = RoEditor, CountryId = Romania, Role = Role.Editor },
            new UserCountryRole { Id = new Guid("00000000-0000-0000-0003-000000000005"), UserId = RoReviewer, CountryId = Romania, Role = Role.Reviewer },
            new UserCountryRole { Id = new Guid("00000000-0000-0000-0003-000000000006"), UserId = BgEditorAndReviewer, CountryId = Bulgaria, Role = Role.Editor },
            new UserCountryRole { Id = new Guid("00000000-0000-0000-0003-000000000007"), UserId = BgEditorAndReviewer, CountryId = Bulgaria, Role = Role.Reviewer },
            new UserCountryRole { Id = new Guid("00000000-0000-0000-0003-000000000008"), UserId = MultiCountryReviewer, CountryId = Bulgaria, Role = Role.Reviewer },
            new UserCountryRole { Id = new Guid("00000000-0000-0000-0003-000000000009"), UserId = MultiCountryReviewer, CountryId = Romania, Role = Role.Reviewer });
    }
}
