// OpenTelemetrySetup.cs
// Complete OpenTelemetry configuration for an ASP.NET Core application
// sending telemetry to Azure Monitor (Application Insights)

using System.Diagnostics;
using System.Diagnostics.Metrics;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using OpenTelemetry.Trace;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;

namespace OTelExample;

/// <summary>
/// Custom ActivitySource for distributed tracing.
/// Define one per logical service component.
/// </summary>
public static class Telemetry
{
    public const string ServiceName = "MyApp.OrderService";
    public const string ServiceVersion = "1.0.0";

    // ActivitySource for custom spans (traces)
    public static readonly ActivitySource ActivitySource = new(ServiceName);

    // Meter for custom metrics
    public static readonly Meter Meter = new("MyApp.Metrics");

    // Instruments
    public static readonly Counter<long> OrdersProcessed =
        Meter.CreateCounter<long>("myapp.orders.processed", "orders", "Total orders processed");

    public static readonly Histogram<double> OrderDuration =
        Meter.CreateHistogram<double>("myapp.orders.duration", "ms", "Order processing time");

    public static readonly UpDownCounter<int> ActiveOrders =
        Meter.CreateUpDownCounter<int>("myapp.orders.active", "orders", "Currently processing");
}

/// <summary>
/// Extension method to configure OpenTelemetry with Azure Monitor.
/// Call from Program.cs: builder.Services.AddAppTelemetry();
/// </summary>
public static class TelemetryExtensions
{
    public static IServiceCollection AddAppTelemetry(this IServiceCollection services)
    {
        services.AddOpenTelemetry()
            .UseAzureMonitor()  // Sends to Application Insights via connection string
            .WithTracing(tracing =>
            {
                // Register custom ActivitySources
                tracing.AddSource(Telemetry.ServiceName);

                // Configure sampling (25% of traces)
                tracing.SetSampler(
                    new ParentBasedSampler(new TraceIdRatioBasedSampler(0.25)));
            })
            .WithMetrics(metrics =>
            {
                // Register custom Meters
                metrics.AddMeter("MyApp.Metrics");
            })
            .ConfigureResource(resource =>
            {
                // Set service identity for Application Map
                resource.AddService(
                    serviceName: Telemetry.ServiceName,
                    serviceVersion: Telemetry.ServiceVersion,
                    serviceInstanceId: Environment.MachineName);
            });

        return services;
    }
}

/// <summary>
/// Example usage in a service class demonstrating custom spans and metrics.
/// </summary>
public class OrderService
{
    private readonly ILogger<OrderService> _logger;

    public OrderService(ILogger<OrderService> logger) => _logger = logger;

    public async Task<OrderResult> ProcessOrderAsync(OrderRequest request)
    {
        // Create a custom span (child of the current span from the HTTP request)
        using var activity = Telemetry.ActivitySource.StartActivity("ProcessOrder");

        // Add business-relevant attributes to the span
        activity?.SetTag("order.id", request.OrderId);
        activity?.SetTag("order.customer_id", request.CustomerId);
        activity?.SetTag("order.amount", request.Amount);

        Telemetry.ActiveOrders.Add(1);
        var stopwatch = Stopwatch.StartNew();

        try
        {
            // Structured logging --- parameters become custom dimensions in App Insights
            _logger.LogInformation("Processing order {OrderId} for customer {CustomerId}",
                request.OrderId, request.CustomerId);

            // Add a span event (point-in-time annotation)
            activity?.AddEvent(new ActivityEvent("ValidationStarted"));

            await ValidateOrderAsync(request);
            activity?.AddEvent(new ActivityEvent("ValidationCompleted"));

            var result = await SaveOrderAsync(request);

            activity?.SetTag("order.status", "completed");
            return result;
        }
        catch (Exception ex)
        {
            // Mark the span as errored
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            _logger.LogError(ex, "Failed to process order {OrderId}", request.OrderId);
            throw;
        }
        finally
        {
            stopwatch.Stop();
            Telemetry.ActiveOrders.Add(-1);
            Telemetry.OrdersProcessed.Add(1,
                new KeyValuePair<string, object?>("order.type", request.Type));
            Telemetry.OrderDuration.Record(stopwatch.Elapsed.TotalMilliseconds,
                new KeyValuePair<string, object?>("order.type", request.Type));
        }
    }

    private Task ValidateOrderAsync(OrderRequest request) => Task.Delay(10);
    private Task<OrderResult> SaveOrderAsync(OrderRequest request)
        => Task.FromResult(new OrderResult(request.OrderId, "Completed"));
}

public record OrderRequest(string OrderId, string CustomerId, decimal Amount, string Type);
public record OrderResult(string OrderId, string Status);
