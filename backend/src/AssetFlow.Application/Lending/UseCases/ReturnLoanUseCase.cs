using AssetFlow.Application.Common.Exceptions;
using AssetFlow.Application.Common.Ports;
using AssetFlow.Application.Common.Security;
using AssetFlow.Application.Lending.Dtos;
using AssetFlow.Application.Lending.Ports;
using AssetFlow.Domain.Identity;

namespace AssetFlow.Application.Lending.UseCases;

public sealed class ReturnLoanUseCase(
    ILoanRepository loans,
    ILoanQueries queries,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<LoanDto> ExecuteAsync(CurrentUser currentUser, Guid loanId, CancellationToken cancellationToken)
    {
        // AS-04 : retour réservé au gestionnaire et à l'administrateur. L'emprunt n'est jamais supprimé.
        currentUser.RequireRole(Role.Manager);

        await unitOfWork.ExecuteAsync(async ct =>
        {
            var loan = await loans.GetForUpdateAsync(currentUser.OrganizationId, loanId, ct)
                ?? throw new NotFoundException("Emprunt introuvable.");

            loan.Return(currentUser.UserId, clock.UtcNow);
        }, cancellationToken);

        return await queries.GetAsync(currentUser.OrganizationId, loanId, clock.UtcNow, cancellationToken)
            ?? throw new NotFoundException("Emprunt introuvable.");
    }
}
