using ComMP.Domain.Common;

namespace ComMP.Domain.Organization;

/// <summary>
/// The organization this deployment serves (Aktiffelsefe in ComMP-AF, Budox in ComMP-Budox).
/// Named OrganizationUnit to keep it apart from the module namespace.
/// </summary>
public sealed class OrganizationUnit : Entity
{
    private OrganizationUnit() { Name = Slug = TimeZone = string.Empty; }

    public OrganizationUnit(Guid id, string name, string slug, string timeZone) : base(id)
    {
        Name = Guard.Required(name, nameof(Name));
        Slug = Guard.Required(slug, nameof(Slug), 64);
        TimeZone = Guard.Required(timeZone, nameof(TimeZone), 64);
    }

    public string Name { get; private set; }

    public string Slug { get; private set; }

    /// <summary>IANA time zone for rendering local times; storage is UTC.</summary>
    public string TimeZone { get; private set; }

    public void Rename(string name) => Name = Guard.Required(name, nameof(Name));
}
