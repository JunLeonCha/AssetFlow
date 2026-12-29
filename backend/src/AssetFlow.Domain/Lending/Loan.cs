using AssetFlow.Domain.Common;

namespace AssetFlow.Domain.Lending;

/// <summary>
/// Emprunt d'un actif par un collaborateur. Le retour ne supprime jamais l'emprunt : l'historique reste consultable (AS-04).
/// </summary>
public sealed class Loan : Entity
{
    private Loan()
    {
    }

    private Loan(
        Guid id,
        Guid organizationId,
        Guid assetId,
        Guid borrowerId,
        Guid issuedById,
        DateTimeOffset checkedOutAt,
        DateTimeOffset? dueAt) : base(id)
    {
        OrganizationId = organizationId;
        AssetId = assetId;
        BorrowerId = borrowerId;
        IssuedById = issuedById;
        CheckedOutAt = checkedOutAt;
        DueAt = dueAt;
    }

    public Guid OrganizationId { get; private set; }

    public Guid AssetId { get; private set; }

    public Guid BorrowerId { get; private set; }

    public Guid IssuedById { get; private set; }

    public DateTimeOffset CheckedOutAt { get; private set; }

    public DateTimeOffset? DueAt { get; private set; }

    public DateTimeOffset? ReturnedAt { get; private set; }

    public Guid? ReturnedById { get; private set; }

    public bool IsOpen => ReturnedAt is null;

    /// <summary>Démarre un emprunt. L'échéance, si elle existe, ne peut pas précéder le début du prêt (AS-05).</summary>
    public static Loan Start(
        Guid id,
        Guid organizationId,
        Guid assetId,
        Guid borrowerId,
        Guid issuedById,
        DateTimeOffset? dueAt,
        DateTimeOffset now)
    {
        if (dueAt is { } due && due < now)
        {
            throw new InvalidValueException("dueAt", "L'échéance doit être postérieure ou égale à la date du prêt.");
        }

        return new Loan(id, organizationId, assetId, borrowerId, issuedById, now, dueAt);
    }

    /// <summary>En retard si l'emprunt est ouvert et que l'échéance est dépassée (AS-06).</summary>
    public bool IsOverdueAt(DateTimeOffset now) => IsOpen && DueAt is { } due && due < now;

    public LoanStatus StatusAt(DateTimeOffset now) =>
        !IsOpen ? LoanStatus.Returned : IsOverdueAt(now) ? LoanStatus.Overdue : LoanStatus.Active;

    public void Return(Guid returnedById, DateTimeOffset now)
    {
        if (!IsOpen)
        {
            throw new BusinessRuleViolationException("LOAN_ALREADY_RETURNED", "Cet emprunt a déjà été retourné.");
        }

        ReturnedAt = now;
        ReturnedById = returnedById;
    }
}
