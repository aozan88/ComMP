namespace ComMP.Domain.Common;

/// <summary>Base for entities with an immutable, time-ordered identifier.</summary>
public abstract class Entity
{
    protected Entity() => Id = Guid.CreateVersion7();

    protected Entity(Guid id) => Id = id == Guid.Empty ? Guid.CreateVersion7() : id;

    public Guid Id { get; protected set; }
}
