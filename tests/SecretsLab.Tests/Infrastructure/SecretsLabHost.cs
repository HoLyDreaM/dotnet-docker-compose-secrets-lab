using System.Collections.Concurrent;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SecretsLab.Api;

namespace SecretsLab.Tests.Infrastructure;

/// <summary>
/// Geçici bir dizini /run/secrets gibi kullanarak uygulamayı TestServer üzerinde başlatır.
/// Tüm log satırları yakalanır; testler secret değerinin loglara sızmadığını doğrulayabilir.
/// </summary>
public sealed class SecretsLabHost : IAsyncDisposable
{
    private SecretsLabHost(WebApplication app, SecretDirectory directory, CapturingLoggerProvider logs)
    {
        App = app;
        Directory = directory;
        Logs = logs;
        Client = app.GetTestClient();
    }

    public WebApplication App { get; }
    public SecretDirectory Directory { get; }
    public CapturingLoggerProvider Logs { get; }
    public HttpClient Client { get; }

    public static async Task<SecretsLabHost> StartAsync(
        SecretDirectory directory,
        string requiredSecrets = "ConnectionStrings:Main,PaymentApi:ApiKey",
        string role = "api",
        CapturingLoggerProvider? logs = null)
    {
        logs ??= new CapturingLoggerProvider();
        var app = Build(directory, requiredSecrets, role, logs);
        await app.StartAsync();
        return new SecretsLabHost(app, directory, logs);
    }

    public static WebApplication Build(
        SecretDirectory directory,
        string requiredSecrets,
        string role,
        CapturingLoggerProvider logs)
    {
        string[] args =
        [
            "--environment=Testing",
            $"--Secrets:Directory={directory.Path}",
            // Testler yeniden yüklemeyi IConfigurationRoot.Reload() ile deterministik tetikler.
            "--Secrets:ReloadOnChange=false",
            $"--Secrets:Required={requiredSecrets}",
            $"--App:Role={role}"
        ];

        return SecretsLabApp.Build(args, builder =>
        {
            builder.WebHost.UseTestServer();
            builder.Logging.ClearProviders();
            builder.Logging.SetMinimumLevel(LogLevel.Trace);
            builder.Logging.AddProvider(logs);
        });
    }

    /// <summary>Dosya izleyicisini beklemeden tüm yapılandırma kaynaklarını yeniden okur.</summary>
    public void ReloadConfiguration() =>
        ((IConfigurationRoot)App.Services.GetRequiredService<IConfiguration>()).Reload();

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await App.StopAsync();
        await App.DisposeAsync();
    }
}

public sealed class CapturingLoggerProvider : ILoggerProvider
{
    private readonly ConcurrentQueue<string> _lines = new();

    public IReadOnlyCollection<string> Lines => _lines.ToArray();

    public string AllText => string.Join(Environment.NewLine, _lines);

    public ILogger CreateLogger(string categoryName) => new CapturingLogger(categoryName, _lines);

    public void Dispose()
    {
    }

    private sealed class CapturingLogger(string category, ConcurrentQueue<string> lines) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            lines.Enqueue($"{logLevel} {category}: {formatter(state, exception)} {exception}");
    }
}
