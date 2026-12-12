using ComMP.Domain.Common;

namespace ComMP.Domain.Organization;

/// <summary>
/// A program or unit inside the organization with its own public identity (GEA inside AF, D-17).
/// Not a separate tenant: same data boundary, same people.
/// </summary>
public sealed class SubOrganization : Entity
{
    private SubOrganization() { Name = Slug = string.Empty; }

    public SubOrganization(Guid id, Guid organizationId, string name, string slug) : base(id)
    {
        OrganizationId = organizationId;
        Name = Guard.Required(name, nameof(Name));
        Slug = Guard.Required(slug, nameof(Slug), 64);
    }

    public Guid OrganizationId { get; private set; }

    public string Name { get; private set; }

    public string Slug { get; private set; }

    public void Rename(string name) => Name = Guard.Required(name, nameof(Name));
}
