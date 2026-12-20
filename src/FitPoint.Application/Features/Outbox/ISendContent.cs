using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.Outbox;

/// <summary>Gemeinsamer Inhalt von Einreichung und Antwort.</summary>
public interface ISendContent
{
    PayloadFormat Format { get; }

    string DataSchemaUri { get; }

    string Data { get; }

    IReadOnlyList<SendAttachment>? Attachments { get; }
}
