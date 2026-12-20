using System.Net;
using System.Text.Json.Serialization;
using Asp.Versioning;
using FitPoint.Api.Controllers;
using FitPoint.Api.Errors;
using FitPoint.Api.Logging;
using FitPoint.Api.Security;
using FitPoint.Application;
using FitPoint.Application.Features.System;
using FitPoint.Application.Interfaces;
using FitPoint.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Core;

namespace FitPoint.Api.Hosting;

/// <summary>Baut die lokale ASP.NET-Core-API, die im Prozess des Desktop-Hosts läuft.</summary>
public static class FitPointApiHost
{
    public static WebApplication Build(FitPointApiHostOptions options, Action<IServiceCollection> configureHostServices)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ContentRootPath = options.ContentRootPath,
            EnvironmentName = options.EnvironmentName,
            WebRootPath = options.StaticFilesPath,
        });

        // Nur Loopback: die API darf nicht aus dem Netzwerk erreichbar sein.
        builder.WebHost.ConfigureKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, options.Port));

        ConfigureLogging(builder, options);
        ConfigureServices(builder.Services, options);
        configureHostServices(builder.Services);

        WebApplication app = builder.Build();
        ConfigurePipeline(app, options);
        return app;
    }

    /// <summary>Basisadresse nach dem Start, z. B. http://127.0.0.1:51234.</summary>
    public static Uri GetBaseAddress(WebApplication app)
    {
        IServerAddressesFeature? feature = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>();
        string address = feature?.Addresses.FirstOrDefault()
            ?? throw new InvalidOperationException("Die API wurde noch nicht gestartet.");
        return new Uri(address);
    }

    private static void ConfigureLogging(WebApplicationBuilder builder, FitPointApiHostOptions options)
    {
        LoggingLevelSwitch levelSwitch = new();
        builder.Services.AddSingleton(levelSwitch);
        builder.Services.AddSingleton<ILogLevelController, SerilogLogLevelController>();
        builder.Services.AddHostedService<LogLevelInitializer>();
        builder.Services.AddSerilog((services, logger) => logger
            .ReadFrom.Configuration(builder.Configuration)
            .ReadFrom.Services(services)
            .MinimumLevel.ControlledBy(levelSwitch)
            .Enrich.FromLogContext()
            .WriteTo.File(
                Path.Combine(options.LogDirectory, "fitpoint-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 30),
            preserveStaticLogger: options.PreserveStaticLogger);
    }

    private static void ConfigureServices(IServiceCollection services, FitPointApiHostOptions options)
    {
        services.AddOptions<FitConnectOptions>()
            .BindConfiguration(FitConnectOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddFitPointApplication();
        services.AddFitPointInfrastructure(settings =>
        {
            if (options.SettingsFilePath is not null)
            {
                settings.FilePath = options.SettingsFilePath;
            }
        });

        services.AddSingleton(TimeProvider.System);
        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddHealthChecks();

        services.AddApiTokenAuthentication(options.ApiToken);

        // Explizit, da die Einstiegsassembly der Desktop-Host ist und die Controller hier liegen.
        services.AddControllers()
            .AddApplicationPart(typeof(ApiControllerBase).Assembly)
            .AddJsonOptions(json => json.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        services.AddApiVersioning(versioning =>
        {
            versioning.DefaultApiVersion = new ApiVersion(1);
            versioning.ReportApiVersions = true;
            versioning.ApiVersionReader = new UrlSegmentApiVersionReader();
        }).AddMvc();
        services.AddOpenApi();
    }

    private static void ConfigurePipeline(WebApplication app, FitPointApiHostOptions options)
    {
        app.UseExceptionHandler();
        app.UseSerilogRequestLogging();

        if (options.StaticFilesPath is not null)
        {
            app.UseDefaultFiles();
            app.UseStaticFiles();
        }

        app.UseAuthentication();
        app.UseAuthorization();

        app.MapControllers();

        // Unbekannte API-Pfade liefern 404 statt der Oberfläche.
        app.MapFallback("api/{**path}", () => Results.Problem(
            type: "not-found", title: "Unbekannter API-Endpunkt", statusCode: StatusCodes.Status404NotFound));
        app.MapHealthChecks("/health").AllowAnonymous();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi().AllowAnonymous();
        }

        if (options.StaticFilesPath is not null)
        {
            app.MapFallbackToFile("index.html", new StaticFileOptions
            {
                FileProvider = new PhysicalFileProvider(options.StaticFilesPath),
            }).AllowAnonymous();
        }
    }
}
