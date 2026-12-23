namespace ERP.SharedKernel;

/// <summary>Base das entidades: identidade pelo Id (Guid versão 7, gerado no domínio), com igualdade pelo Id e pelo tipo concreto.</summary>
public abstract class Entity : IEquatable<Entity>
{
    protected Entity() => Id = Guid.CreateVersion7();

    /// <summary>Reconstitui uma entidade existente pelo seu Id.</summary>
    /// <exception cref="ArgumentException">Id vazio.</exception>
    protected Entity(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("O Id de uma entidade não pode ser vazio.", nameof(id));
        }

        Id = id;
    }

    public Guid Id { get; }

    public bool Equals(Entity? other) =>
        other is not null && other.GetType() == GetType() && other.Id == Id;

    public override bool Equals(object? obj) => Equals(obj as Entity);

    public override int GetHashCode() => HashCode.Combine(GetType(), Id);

    public static bool operator ==(Entity? left, Entity? right) => Equals(left, right);

    public static bool operator !=(Entity? left, Entity? right) => !(left == right);
}
