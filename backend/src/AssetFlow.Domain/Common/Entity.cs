namespace AssetFlow.Domain.Common;

/// <summary>
/// Objet identifié par un <see cref="Guid"/>. Deux entités sont égales si elles ont le même type et le même identifiant.
/// </summary>
public abstract class Entity
{
    protected Entity()
    {
    }

    protected Entity(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("L'identifiant ne peut pas être vide.", nameof(id));
        }

        Id = id;
    }

    public Guid Id { get; private set; }

    public override bool Equals(object? obj) =>
        obj is Entity other && GetType() == other.GetType() && Id == other.Id;

    public override int GetHashCode() => HashCode.Combine(GetType(), Id);
}
