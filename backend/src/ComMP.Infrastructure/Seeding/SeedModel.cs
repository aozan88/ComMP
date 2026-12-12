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
