using System.Collections.Concurrent;
using FitPoint.Application.Features.FitConnect;
using FitPoint.Application.Features.Portal;
using FitPoint.Domain.Enums;

namespace FitPoint.Infrastructure.FitConnect;

/// <summary>Simuliert die Zustellpunktverwaltung; Änderungen gelten bis zum Programmende.</summary>
internal sealed class MockDestinationAdministration(TimeProvider clock) : IDestinationAdministration
{
    private readonly ConcurrentDictionary<Guid, DestinationInfoDto> _destinations = new(
        [KeyValuePair.Create(ExampleId, CreateExample())]);

    private static readonly Guid ExampleId = new("3f0c1a52-7c7e-4a35-9d0e-6b1f2a7d4c11");

    public Task<IReadOnlyList<ManagedDestination>> ListAsync(FitConnectConnection connection, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ManagedDestination>>([.. _destinations.Values.OrderBy(d => d.Name).Select(ToManaged)]);

    public Task<ManagedDestination> CreateAsync(FitConnectConnection connection, NewDestination destination, CancellationToken ct)
    {
        CreatePortalDestinationRequest r = destination.Request;
        Guid id = Guid.NewGuid();
        List<SubmissionSchemaDto> replySchemas =
            string.IsNullOrWhiteSpace(r.ReplySchemaUri) ? [] : [new SubmissionSchemaDto(r.ReplySchemaUri, r.Format)];
        DestinationInfoDto created = new(
            id, r.Name, "Created", "A", null, ["3.0.0"],
            [new PublicServiceInfoDto(
                r.ServiceIdentifier, r.Regions, [new SubmissionSchemaDto(r.SchemaUri, r.Format)],
                replySchemas.Count > 0 ? [PublicServiceInfoDto.FitConnectReplyChannel] : [], replySchemas)],
            r.Contact,
            clock.GetUtcNow());
        _destinations[id] = created;
        return Task.FromResult(ToManaged(created));
    }

    public Task<ManagedDestination> UpdateAsync(
        FitConnectConnection connection, Guid destinationId, UpdatePortalDestinationRequest changes, CancellationToken ct)
    {
        // Zustellpunkte, die nur in FitPoint angelegt sind, entstehen hier beim ersten Ändern.
        DestinationInfoDto current = _destinations.GetOrAdd(destinationId, id => CreateExample() with { DestinationId = id });
        DestinationInfoDto updated = current with
        {
            Name = changes.Name ?? current.Name,
            Status = changes.Status ?? current.Status,
            Contact = changes.Contact ?? current.Contact,
            EncryptionKeyId = changes.EncryptionKeyId ?? current.EncryptionKeyId,
            UpdatedAt = clock.GetUtcNow(),
        };
        _destinations[destinationId] = updated;
        return Task.FromResult(ToManaged(updated));
    }

    public Task AddPublicKeyAsync(FitConnectConnection connection, Guid destinationId, string publicJwk, CancellationToken ct) =>
        Task.CompletedTask;

    private static ManagedDestination ToManaged(DestinationInfoDto d) => new(
        d,
        d.Status switch
        {
            "Created" => ["Active"],
            "Active" => ["Inactive"],
            _ => ["Active"],
        });

    private static DestinationInfoDto CreateExample() => new(
        ExampleId, "Mock-Bauamt", "Active", "A", null, ["3.0.0"],
        [new PublicServiceInfoDto(
            "urn:fitpoint:mock:testleistung", ["DE02"],
            [new SubmissionSchemaDto("urn:fitpoint:mock:schema.json", PayloadFormat.Json)], [], [])],
        new ContactInfoDto("FitPoint Mock", null, "Musterstraße 1, 12345 Musterstadt", null, "mock@example.org"),
        null);
}
