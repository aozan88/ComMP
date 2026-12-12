using ComMP.Domain.Common;

namespace ComMP.Domain.People;

/// <summary>The human record. May exist without a login (PEOPLE-01, D-22).</summary>
public sealed class Person : Entity
{
    private readonly List<ContactPoint> _contacts = [];

    private Person() { GivenName = FamilyName = PreferredLanguage = string.Empty; }

    public Person(Guid id, string givenName, string familyName, string preferredLanguage, DateTimeOffset createdAtUtc) : base(id)
    {
        GivenName = Guard.Required(givenName, nameof(GivenName), 100);
        FamilyName = Guard.Required(familyName, nameof(FamilyName), 100);
        PreferredLanguage = Guard.Required(preferredLanguage, nameof(PreferredLanguage), 10);
        CreatedAtUtc = Guard.Utc(createdAtUtc, nameof(createdAtUtc));
    }

    public string GivenName { get; private set; }

    public string FamilyName { get; private set; }

    public string DisplayName => $"{GivenName} {FamilyName}";

    public string PreferredLanguage { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public IReadOnlyList<ContactPoint> Contacts => _contacts;

    public void Rename(string givenName, string familyName)
    {
        GivenName = Guard.Required(givenName, nameof(GivenName), 100);
        FamilyName = Guard.Required(familyName, nameof(FamilyName), 100);
    }

    /// <summary>Adds a contact. Contacts are not unique across people: families may share one (D-27).</summary>
    public ContactPoint AddContact(ContactKind kind, string value, bool isPrimary)
    {
        var normalized = ContactPoint.Normalize(kind, value);
        var existing = _contacts.Find(c => c.Kind == kind && c.Value == normalized);
        if (existing is not null)
        {
            return existing;
        }

        var contact = new ContactPoint(Id, kind, normalized, isPrimary);
        _contacts.Add(contact);
        return contact;
    }
}
