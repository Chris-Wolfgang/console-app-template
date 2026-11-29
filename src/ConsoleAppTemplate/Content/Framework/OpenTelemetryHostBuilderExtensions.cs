using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace ConsoleAppTemplate.Framework;

/// <summary>
/// Wires OpenTelemetry tracing + metrics into the host. Set <c>OpenTelemetry:OtlpEndpoint</c>
/// in AppSettings to export via OTLP (Jaeger, Grafana, Azure Monitor, Datadog, …). Set
/// <c>OpenTelemetry:ConsoleExporter</c> to <c>true</c> to also print spans and metrics with the
/// console exporter - off by default because that exporter writes to stdout, which would mix
/// telemetry into command output such as <c>health --json</c> or <c>cli-surface</c>.
/// </summary>
/// <remarks>
/// This file is only generated when the template is created with <c>--otel</c>
/// (see .template.config/template.json), so it needs no in-source conditional.
/// </remarks>
internal static class OpenTelemetryHostBuilderExtensions
{
    /// <summary>
    /// Registers OpenTelemetry with the app's <see cref="Telemetry.ActivitySource"/>
    /// and <see cref="Telemetry.Meter"/>.
    /// </summary>
    public static IHostBuilder ConfigureApplicationTelemetry(this IHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder.ConfigureServices((context, services) =>
        {
            // Parse the optional OTLP endpoint once (reused by both signals). An invalid
            // value is a configuration mistake, so fail fast with a clear message rather
            // than a bare UriFormatException from deep inside the exporter setup.
            var otlpEndpoint = context.Configuration["OpenTelemetry:OtlpEndpoint"];
            Uri? otlpUri = null;
            if (!string.IsNullOrWhiteSpace(otlpEndpoint)
                && !Uri.TryCreate(otlpEndpoint, UriKind.Absolute, out otlpUri))
            {
                throw new InvalidOperationException
                (
                    $"Configuration value 'OpenTelemetry:OtlpEndpoint' is not a valid absolute URI: '{otlpEndpoint}'."
                );
            }

            var consoleExporter = context.Configuration.GetValue("OpenTelemetry:ConsoleExporter", defaultValue: false);

            services.AddOpenTelemetry()
                .ConfigureResource(resource => resource.AddService(Telemetry.ServiceName))
                .WithTracing(tracing =>
                {
                    tracing.AddSource(Telemetry.ServiceName);
                    if (consoleExporter)
                    {
                        tracing.AddConsoleExporter();
                    }

                    if (otlpUri is not null)
                    {
                        tracing.AddOtlpExporter(exporter => exporter.Endpoint = otlpUri);
                    }
                })
                .WithMetrics(metrics =>
                {
                    metrics.AddMeter(Telemetry.ServiceName);
                    if (consoleExporter)
                    {
                        metrics.AddConsoleExporter();
                    }

                    if (otlpUri is not null)
                    {
                        metrics.AddOtlpExporter(exporter => exporter.Endpoint = otlpUri);
                    }
                });
        });
    }
}
