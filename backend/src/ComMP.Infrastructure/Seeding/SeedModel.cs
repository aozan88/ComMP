namespace ComMP.Infrastructure.Seeding;

/// <summary>Shape of deployments/&lt;product&gt;/seed/seed.json. All data is fictional (synthetic demo data only).</summary>
public sealed class SeedFile
{
    public required SeedOrganization Organization { get; init; }
    public List<SeedUnit> Branches { get; init; } = [];
    public List<SeedUnit> SubOrganizations { get; init; } = [];
    public List<SeedPerson> People { get; init; } = [];
    public List<SeedCourse> Courses { get; init; } = [];
    public List<SeedEvent> Events { get; init; } = [];
    public SeedFinance? Finance { get; init; }
    public SeedContent? Content { get; init; }
}

public sealed class SeedFinance
{
    public List<SeedAccount> Accounts { get; init; } = [];
    public List<SeedPurpose> Purposes { get; init; } = [];
    public List<SeedPlan> Plans { get; init; } = [];
    public List<SeedObligation> Obligations { get; init; } = [];
}

public sealed class SeedAccount
{
    public required string Key { get; init; }
    public required string Name { get; init; }
    public required string LegalRecipient { get; init; }
    public required string Currency { get; init; }
}

public sealed class SeedPurpose
{
    public required string Key { get; init; }
    public required string Name { get; init; }
    public required string Category { get; init; }
    public required string Account { get; init; }
    public string? SubOrganization { get; init; }
}

public sealed class SeedPlan
{
    public required string Key { get; init; }
    public required string Purpose { get; init; }
    public required string Name { get; init; }
    public decimal Amount { get; init; }
    public required string Currency { get; init; }
    public string Recurrence { get; init; } = "Monthly";
    public string? Course { get; init; }
}

public sealed class SeedObligation
{
    public required string Key { get; init; }
    public required string Person { get; init; }
    public required string Plan { get; init; }

    /// <summary>Due date relative to the seeding day; negative is in the past.</summary>
    public int DueInDays { get; init; }

    /// <summary>Cash, Pos or BankTransfer: seeds a paid obligation with a staff-recorded payment.</summary>
    public string? PaidBy { get; init; }
    public string? RecordedBy { get; init; }
}

public sealed class SeedCourse
{
    public required string Key { get; init; }
    public required string Title { get; init; }
    public string? Description { get; init; }
    public string? Schedule { get; init; }
    public required string Branch { get; init; }
    public string? SubOrganization { get; init; }
    public string? Instructor { get; init; }
    public int? Capacity { get; init; }

    /// <summary>Start relative to the seeding day, so the demo always looks current.</summary>
    public int StartsInDays { get; init; }
    public List<string> Enrolments { get; init; } = [];
}

public sealed class SeedEvent
{
    public required string Key { get; init; }
    public required string Type { get; init; }
    public required string Title { get; init; }
    public string? Description { get; init; }
    public string? Location { get; init; }
    public string? Branch { get; init; }
    public string? SubOrganization { get; init; }
    public string? Course { get; init; }
    public int StartsInDays { get; init; }

    /// <summary>Start time, UTC hour.</summary>
    public int Hour { get; init; } = 16;
    public int DurationHours { get; init; } = 2;
    public string Visibility { get; init; } = "Public";
    public string RegistrationMode { get; init; } = "Open";
    public int? Capacity { get; init; }
    public required string CreatedBy { get; init; }
    public List<SeedRegistration> Registrations { get; init; } = [];
}

public sealed class SeedRegistration
{
    public required string Person { get; init; }

    /// <summary>Invited, Requested or Confirmed.</summary>
    public required string Status { get; init; }
}

public sealed class SeedOrganization
{
    public required string Name { get; init; }
    public required string Slug { get; init; }
    public required string TimeZone { get; init; }
}

public sealed class SeedUnit
{
    public required string Key { get; init; }
    public required string Name { get; init; }
    public string? City { get; init; }
}

public sealed class SeedPerson
{
    public required string Key { get; init; }
    public required string GivenName { get; init; }
    public required string FamilyName { get; init; }
    public string Language { get; init; } = "tr";
    public string? Email { get; init; }
    public string? Phone { get; init; }

    /// <summary>Creates a login with the e-mail (or phone).</summary>
    public bool Account { get; init; }

    public List<SeedRelationship> Relationships { get; init; } = [];
    public List<SeedRole> Roles { get; init; } = [];

    /// <summary>Branch key that registered a lead who has no relationship yet.</summary>
    public string? RegisteredBranch { get; init; }

    public string? Source { get; init; }

    /// <summary>Key of the staff member responsible for following up.</summary>
    public string? Responsible { get; init; }

    public List<SeedFollowUp> FollowUps { get; init; } = [];
}

/// <summary>A follow-up recorded <see cref="DaysAgo"/> days before seeding; dates stay relative so the demo always looks current.</summary>
public sealed class SeedFollowUp
{
    public required string Author { get; init; }
    public int DaysAgo { get; init; }
    public string? Engagement { get; init; }
    public string? ParticipationTendency { get; init; }
    public string? DevelopmentStage { get; init; }
    public string? Action { get; init; }
    public List<string> Observations { get; init; } = [];
    public int? NextInDays { get; init; }
    public required string Summary { get; init; }
    public string? PrivateNote { get; init; }
}

public sealed class SeedRelationship
{
    public required string Type { get; init; }
    public string? SubOrganization { get; init; }
    public string? DefaultBranch { get; init; }
}

public sealed class SeedRole
{
    public required string Role { get; init; }

    /// <summary>Organization, Branch or SubOrganization.</summary>
    public required string Scope { get; init; }

    /// <summary>Branch or sub-organization key; empty for Organization.</summary>
    public string? ScopeKey { get; init; }
}

public sealed class SeedContent
{
    public List<SeedMedia> Media { get; init; } = [];
    public List<SeedContentItem> Items { get; init; } = [];
}

/// <summary>A generated, synthetic illustration (no photo, no real person): drawn at seed time.</summary>
public sealed class SeedMedia
{
    public required string Key { get; init; }

    /// <summary>portrait, event or calm: the shape that is drawn.</summary>
    public required string Art { get; init; }
    public required string Primary { get; init; }
    public required string Accent { get; init; }
    public required string AltText { get; init; }
    public string Creator { get; init; } = "ComMP demo (synthetic illustration)";
    public string Licence { get; init; } = "OwnWork";
    public string? LicenceDetail { get; init; }
    public List<string> AllowedChannels { get; init; } = [];
    public int? ReviewInDays { get; init; }
    public string? EvidenceReference { get; init; }
}

public sealed class SeedContentItem
{
    public required string Key { get; init; }
    public required string Kind { get; init; }
    public string? SubOrganization { get; init; }
    public required string Title { get; init; }
    public string? Body { get; init; }
    public required string Language { get; init; }
    public string? Category { get; init; }
    public string? Quote { get; init; }
    public string? QuoteAuthor { get; init; }
    public string? SourceCredit { get; init; }
    public string TextLicence { get; init; } = "OwnWork";
    public string? CtaLabel { get; init; }
    public string? CtaUrl { get; init; }
    public string? Event { get; init; }
    public string? Image { get; init; }
    public List<string> Channels { get; init; } = [];
    public bool Published { get; init; }
    public required string CreatedBy { get; init; }
}
