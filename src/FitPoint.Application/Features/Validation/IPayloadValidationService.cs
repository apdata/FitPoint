using FitPoint.Domain.Common;

namespace FitPoint.Application.Features.Validation;

/// <summary>Prüft Fachdaten auf Syntax und, falls verfügbar, gegen JSON Schema bzw. XSD.</summary>
public interface IPayloadValidationService
{
    Task<Result<PayloadValidationResultDto>> ValidateAsync(ValidatePayloadRequest request, CancellationToken ct);
}
