using SecretsLab.Api.Endpoints;
using SecretsLab.Api.Options;
using SecretsLab.Api.Secrets;
using SecretsLab.Api.Services;

namespace SecretsLab.Api;

/// <summary>
/// Uygulamanın kurulumu. Testlerin TestServer ile aynı kurulumu kullanabilmesi için
/// Program.cs dışına alınmıştır.
/// </summary>
public static class SecretsLabApp
{
    public static WebApplication Build(string[] args, Action<WebApplicationBuilder>? configure = null)
    {
        var builder = WebApplication.CreateBuilder(args);
        configure?.Invoke(builder);

        // Adım 5: /run/secrets dizinini Key-per-file sağlayıcısıyla en son kaynak olarak ekle.
        // optional: true -> container dışında (dotnet run, user-secrets) uygulama bozulmaz.
        var secretsDirectory = builder.Configuration[SecretDefaults.DirectoryKey] ?? SecretDefaults.Directory;
        var reloadOnChange = builder.Configuration.GetValue(SecretDefaults.ReloadOnChangeKey, true);
        builder.Configuration.AddDockerSecrets(secretsDirectory, reloadOnChange);

        builder.Services.Configure<AppOptions>(builder.Configuration.GetSection(AppOptions.SectionName));
        builder.Services.Configure<PaymentApiOptions>(builder.Configuration.GetSection(PaymentApiOptions.SectionName));
        builder.Services.AddSingleton(new SecretDirectoryInfo(secretsDirectory));
        builder.Services.AddSingleton(_ => SecretRequirements.FromConfiguration(builder.Configuration));
        builder.Services.AddSingleton<SecretRotationTracker>();
        builder.Services.AddSingleton<PaymentApiClient>();

        var app = builder.Build();

        // Gerekli secret yoksa belirsiz bir bağlantı hatası yerine kontrollü, maskelenmiş hata üret.
        var requirements = app.Services.GetRequiredService<SecretRequirements>();
        var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("SecretsLab.Startup");
        requirements.EnsureSatisfied(app.Configuration, logger);

        // Takipçi başlangıçtaki parmak izlerini bellekte tutar; istemci ise anahtarı başlangıçta yakalar.
        app.Services.GetRequiredService<SecretRotationTracker>();
        if (requirements.Contains(PaymentApiOptions.ApiKeyConfigurationKey))
        {
            app.Services.GetRequiredService<PaymentApiClient>();
        }

        app.MapSecretsLabEndpoints();
        return app;
    }
}
