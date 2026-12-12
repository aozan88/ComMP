using ComMP.Domain.Common;

namespace ComMP.Domain.Organization;

/// <summary>A location of the organization (AF: Eskişehir; Budox: a training location).</summary>
public sealed class Branch : Entity
{
    private Branch() { Name = Slug = string.Empty; }

    public Branch(Guid id, Guid organizationId, string name, string slug, string? city) : base(id)
    {
        OrganizationId = organizationId;
        Name = Guard.Required(name, nameof(Name));
        Slug = Guard.Required(slug, nameof(Slug), 64);
        City = Guard.Optional(city, nameof(City));
    }

    public Guid OrganizationId { get; private set; }

    public string Name { get; private set; }

    public string Slug { get; private set; }

    public string? City { get; private set; }

    public void Update(string name, string? city)
    {
        Name = Guard.Required(name, nameof(Name));
        City = Guard.Optional(city, nameof(City));
    }
}
