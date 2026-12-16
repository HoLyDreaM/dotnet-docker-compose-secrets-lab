using Microsoft.Extensions.Options;
using SecretsLab.Api.Options;
using SecretsLab.Api.Secrets;
using SecretsLab.Api.Services;

namespace SecretsLab.Api.Endpoints;

/// <summary>
/// Hiçbir uç nokta secret değerini, uzunluğunu veya özetini döndürmez.
/// Yalnızca varlık, dosya adı ve değişiklik bilgisi paylaşılır.
/// </summary>
public static class SecretsLabEndpoints
{
    public static IEndpointRouteBuilder MapSecretsLabEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/", (IOptions<AppOptions> options, IHostEnvironment env) => Results.Ok(new
        {
            application = "dotnet-docker-compose-secrets-lab",
            role = options.Value.Role,
            environment = env.EnvironmentName,
            endpoints = new[]
            {
                "GET /health",
                "GET /secrets/status",
                "GET /secrets/visible",
                "GET /db/connection-info",
                "GET /rotation/status"
            }
        }));

        // Sağlık kontrolü sır içeriğini göstermez; yalnızca gerekli secret'ların tam olup olmadığını söyler.
        app.MapGet("/health", (SecretRequirements requirements, IConfiguration configuration) =>
        {
            var allPresent = requirements.Evaluate(configuration).All(s => s.Present);
            return allPresent
                ? Results.Ok(new { status = "Healthy", secrets = "configured" })
                : Results.Json(new { status = "Unhealthy", secrets = "missing" }, statusCode: StatusCodes.Status503ServiceUnavailable);
        });

        app.MapGet("/secrets/status", (SecretRequirements requirements, IConfiguration configuration, SecretDirectoryInfo directory) =>
            Results.Ok(new
            {
                directory = directory.Directory,
                directoryExists = directory.Exists,
                required = requirements.Evaluate(configuration).Select(s => new
                {
                    key = s.Key,
                    fileName = s.FileName,
                    state = s.State.ToString(),
                    present = s.Present
                })
            }));

        // Adım 4: bu container hangi secret dosyalarını görebiliyor? (yalnızca adlar)
        app.MapGet("/secrets/visible", (IOptions<AppOptions> options, SecretDirectoryInfo directory) =>
            Results.Ok(new
            {
                role = options.Value.Role,
                directory = directory.Directory,
                files = directory.ListFileNames()
            }));

        app.MapGet("/db/connection-info", (IConfiguration configuration) =>
        {
            var summary = ConnectionStringInspector.Inspect(configuration.GetConnectionString("Main"));
            if (!summary.Valid)
            {
                return Results.Problem(
                    title: "Bağlantı dizesi yapılandırılmamış veya geçersiz.",
                    detail: "ConnectionStrings:Main bu servise verilmemiş olabilir.",
                    statusCode: StatusCodes.Status404NotFound);
            }

            return Results.Ok(summary);
        });

        app.MapGet("/rotation/status", (SecretRotationTracker tracker, IServiceProvider services, SecretRequirements requirements) =>
        {
            var snapshot = tracker.GetSnapshot();
            object? paymentClient = null;

            if (requirements.Contains(PaymentApiOptions.ApiKeyConfigurationKey))
            {
                var client = services.GetRequiredService<PaymentApiClient>();
                var usingCurrent = client.IsUsingCurrentKey(tracker.CurrentFingerprint(PaymentApiOptions.ApiKeyConfigurationKey));
                paymentClient = new
                {
                    createdUtc = client.CreatedUtc,
                    usingCurrentKey = usingCurrent,
                    restartRequired = !usingCurrent
                };
            }

            return Results.Ok(new
            {
                snapshot.StartedUtc,
                snapshot.ReloadCount,
                snapshot.LastReloadUtc,
                snapshot.LastRotationUtc,
                snapshot.Keys,
                paymentClient
            });
        });

        return app;
    }
}
