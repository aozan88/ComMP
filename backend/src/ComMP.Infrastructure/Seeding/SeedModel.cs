namespace ComMP.Infrastructure.Seeding;

/// <summary>Shape of deployments/&lt;product&gt;/seed/seed.json. All data is fictional (synthetic demo data only).</summary>
public sealed class SeedFile
{
    public required SeedOrganization Organization { get; init; }
    public List<SeedUnit> Branches { get; init; } = [];
    public List<SeedUnit> SubOrganizations { get; init; } = [];
    public List<SeedPerson> People { get; init; } = [];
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
