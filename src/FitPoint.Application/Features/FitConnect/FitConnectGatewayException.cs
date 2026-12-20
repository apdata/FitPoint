namespace FitPoint.Application.Features.FitConnect;

/// <summary>Fehler bei der Kommunikation mit FIT-Connect, mit einer für Anwender verständlichen Meldung.</summary>
public sealed class FitConnectGatewayException(string message, Exception? innerException = null)
    : Exception(message, innerException);
