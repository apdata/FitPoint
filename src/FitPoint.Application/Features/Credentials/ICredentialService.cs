using FitPoint.Domain.Common;

namespace FitPoint.Application.Features.Credentials;

public interface ICredentialService
{
    Task<IReadOnlyList<CredentialDto>> ListAsync(CancellationToken ct);

    Task<Result<CredentialDto>> CreateAsync(SaveCredentialRequest request, CancellationToken ct);

    Task<Result<CredentialDto>> UpdateAsync(Guid id, SaveCredentialRequest request, CancellationToken ct);

    /// <summary>Löscht Zugangsdaten, sofern kein Zustellpunkt sie verwendet. Liefert null bei Erfolg.</summary>
    Task<Error?> DeleteAsync(Guid id, CancellationToken ct);
}
