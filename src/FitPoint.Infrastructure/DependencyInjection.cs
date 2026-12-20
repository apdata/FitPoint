using FitPoint.Application.Features.Backups;
using FitPoint.Application.Features.BusinessMessages;
using FitPoint.Application.Features.Credentials;
using FitPoint.Application.Features.Dashboard;
using FitPoint.Application.Features.DeliveryPoints;
using FitPoint.Application.Features.Drafts;
using FitPoint.Application.Features.FitConnect;
using FitPoint.Application.Features.KeySets;
using FitPoint.Application.Features.Messages;
using FitPoint.Application.Features.MessageTypes;
using FitPoint.Application.Features.Outbox;
using FitPoint.Application.Features.AttachmentLimits;
using FitPoint.Application.Features.Catalogs;
using FitPoint.Infrastructure.Catalogs;
using FitPoint.Application.Features.Portal;
using FitPoint.Application.Features.Queue;
using FitPoint.Application.Features.Settings;
using FitPoint.Application.Features.Setup;
using FitPoint.Application.Features.Sync;
using FitPoint.Application.Features.System;
using FitPoint.Application.Features.Validation;
using FitPoint.Application.Interfaces;
using FitPoint.Domain.Enums;
using FitPoint.Infrastructure.Configuration;
using FitPoint.Infrastructure.FitConnect;
using FitPoint.Infrastructure.Persistence;
using FitPoint.Infrastructure.Security;
using FitPoint.Infrastructure.Services;
using FitPoint.Infrastructure.Validation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace FitPoint.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddFitPointInfrastructure(
        this IServiceCollection services,
        Action<LocalSettingsOptions>? configureSettings = null)
    {
        services.AddOptions<LocalSettingsOptions>().Configure(o => configureSettings?.Invoke(o));
        services.AddSingleton<ISettingsStore, JsonSettingsStore>();

        services.AddSingleton<DatabaseLocation>();
        services.AddSingleton<IDatabaseLocation>(sp => sp.GetRequiredService<DatabaseLocation>());
        services.AddSingleton<DatabaseInspector>();
        services.AddScoped<IDatabaseSetupService, DatabaseSetupService>();

        // Der Pfad wird je Scope gelesen; so wirkt ein Datenbankwechsel ohne Neustart.
        services.AddDbContext<FitPointDbContext>((sp, options) =>
            options.UseSqlite(SqliteDbContextOptions.ConnectionString(sp.GetRequiredService<DatabaseLocation>().GetReadyPath())));

        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<ICredentialService, CredentialService>();
        services.AddScoped<IDeliveryPointService, DeliveryPointService>();
        services.AddScoped<IKeySetService, KeySetService>();
        services.AddScoped<IPortalService, PortalService>();
        services.AddScoped<SchemaStore>();
        services.AddSingleton<FimPortalClient>();
        services.AddSingleton<SdkCustomSchemas>();
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<IMessageHistoryService, MessageHistoryService>();
        services.AddScoped<IAttachmentLimitService, AttachmentLimitService>();
        services.AddScoped<ISyncService, SyncService>();
        services.AddScoped<IOutboxService, OutboxService>();
        services.AddScoped<IDraftService, DraftService>();
        services.AddScoped<IMessageService, MessageService>();
        services.AddScoped<IMessageExportService, MessageExportService>();
        services.AddScoped<IDatabaseBackupService, DatabaseBackupService>();
        services.AddScoped<IMessageAcknowledgementService, MessageAcknowledgementService>();
        services.AddScoped<ISubmissionQueueService, SubmissionQueueService>();
        services.AddScoped<IMessageTypeService, MessageTypeService>();
        services.AddScoped<IBusinessMessageService, BusinessMessageService>();
        services.AddScoped<IPayloadValidationService, PayloadValidationService>();
        services.AddSingleton<SchemaDownloader>();
        services.AddSingleton<IPayloadSchemaValidator, JsonSchemaPayloadValidator>();
        services.AddSingleton<IPayloadSchemaValidator, XsdPayloadValidator>();
        // Vor den Hintergrunddiensten, damit sie gleich im gespeicherten Modus laufen.
        services.AddSingleton<IFitConnectPackages, FitConnectPackages>();
        services.AddSingleton<FitConnectModeService>();
        services.AddSingleton<IFitConnectModeService>(sp => sp.GetRequiredService<FitConnectModeService>());
        services.AddHostedService(sp => sp.GetRequiredService<FitConnectModeService>());
        services.AddSingleton<SyncGate>();
        services.TryAddSingleton<INewMessageNotifier, NullNewMessageNotifier>(); // der Desktop-Host bringt einen eigenen mit
        services.AddHostedService<AutoSyncWorker>();
        services.AddHostedService<AutoBackupWorker>();

        // FIT-Connect: Modus Mock simuliert, Modus Production nutzt das SDK.
        services.AddOptions<FitConnectStorageOptions>();
        services.AddSingleton(sp => sp.GetRequiredService<IOptions<FitConnectStorageOptions>>().Value);
        services.AddScoped<FitConnectConnectionLoader>();
        services.AddSingleton<SdkClientCache>();
        services.AddSingleton<SdkFitConnectGateway>();
        services.AddSingleton<MockFitConnectGateway>();
        services.AddSingleton<SdkDestinationAdministration>();
        services.AddSingleton<MockDestinationAdministration>();
        services.AddSingleton<SdkAttachmentLimitGateway>();
        services.AddSingleton<MockAttachmentLimitGateway>();

        // Je Scope gewählt; so wirkt ein Moduswechsel ohne Neustart, und ein laufender Abruf bleibt in seinem Modus.
        services.AddScoped<IFitConnectGateway>(sp =>
            sp.GetRequiredService<IFitConnectModeService>().Current == FitConnectMode.Production
                ? sp.GetRequiredService<SdkFitConnectGateway>()
                : sp.GetRequiredService<MockFitConnectGateway>());
        services.AddScoped<IDestinationAdministration>(sp =>
            sp.GetRequiredService<IFitConnectModeService>().Current == FitConnectMode.Production
                ? sp.GetRequiredService<SdkDestinationAdministration>()
                : sp.GetRequiredService<MockDestinationAdministration>());
        services.AddScoped<IAttachmentLimitGateway>(sp =>
            sp.GetRequiredService<IFitConnectModeService>().Current == FitConnectMode.Production
                ? sp.GetRequiredService<SdkAttachmentLimitGateway>()
                : sp.GetRequiredService<MockAttachmentLimitGateway>());
        if (OperatingSystem.IsWindows())
        {
            services.AddSingleton<ISecretProtector, DpapiSecretProtector>();
        }

        return services;
    }
}
