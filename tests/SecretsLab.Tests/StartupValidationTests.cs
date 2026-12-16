using SecretsLab.Api.Secrets;
using SecretsLab.Tests.Infrastructure;

namespace SecretsLab.Tests;

/// <summary>Gerekli secret yoksa uygulama kontrollü ve maskelenmiş bir hatayla durmalı.</summary>
public sealed class StartupValidationTests
{
    [Fact]
    public void Eksik_secret_kontrollu_hata_uretir_ve_dosya_adini_soyler()
    {
        using var dir = new SecretDirectory().Write("PaymentApi__ApiKey", SecretDirectory.PaymentApiKey);
        var logs = new CapturingLoggerProvider();

        var ex = Assert.Throws<SecretConfigurationException>(() =>
            SecretsLabHost.Build(dir, "ConnectionStrings:Main,PaymentApi:ApiKey", "api", logs));

        Assert.Contains("ConnectionStrings:Main", ex.Message);
        Assert.Contains("ConnectionStrings__Main", ex.Message);
        Assert.DoesNotContain("PaymentApi:ApiKey", ex.Message);
        Assert.DoesNotContain(SecretDirectory.PaymentApiKey, ex.Message);
        Assert.DoesNotContain(SecretDirectory.PaymentApiKey, logs.AllText);
    }

    [Fact]
    public void Ornek_dosyadan_kopyalanan_CHANGE_ME_degeri_reddedilir()
    {
        using var dir = new SecretDirectory()
            .Write("ConnectionStrings__Main", "Server=db;Database=SecretsLab;User Id=app;Password=CHANGE_ME_STRONG_PASSWORD")
            .Write("PaymentApi__ApiKey", SecretDirectory.PaymentApiKey);

        var ex = Assert.Throws<SecretConfigurationException>(() =>
            SecretsLabHost.Build(dir, "ConnectionStrings:Main,PaymentApi:ApiKey", "api", new CapturingLoggerProvider()));

        Assert.Single(ex.Problems);
        Assert.Contains("CHANGE_ME", ex.Message);
        Assert.DoesNotContain("Server=db", ex.Message);
    }

    [Fact]
    public void Bos_veya_bosluktan_olusan_secret_eksik_sayilir()
    {
        using var dir = SecretDirectory.WithApiSecrets().Write("PaymentApi__ApiKey", "   ");

        var ex = Assert.Throws<SecretConfigurationException>(() =>
            SecretsLabHost.Build(dir, "ConnectionStrings:Main,PaymentApi:ApiKey", "api", new CapturingLoggerProvider()));

        Assert.Contains("PaymentApi:ApiKey", ex.Message);
    }

    [Fact]
    public async Task Telemetry_rolu_yalnizca_kendi_secretini_ister()
    {
        using var dir = new SecretDirectory().Write("Telemetry__Token", SecretDirectory.TelemetryToken);

        await using var host = await SecretsLabHost.StartAsync(dir, requiredSecrets: "Telemetry:Token", role: "telemetry");

        var response = await host.Client.GetAsync("/health");
        Assert.True(response.IsSuccessStatusCode);
    }

    [Fact]
    public async Task Basarili_dogrulama_logu_yalnizca_anahtar_adlarini_icerir()
    {
        using var dir = SecretDirectory.WithApiSecrets();

        await using var host = await SecretsLabHost.StartAsync(dir);

        Assert.Contains(host.Logs.Lines, line => line.Contains("ConnectionStrings:Main") && line.Contains("PaymentApi:ApiKey"));
        Assert.DoesNotContain(SecretDirectory.DbPassword, host.Logs.AllText);
        Assert.DoesNotContain(SecretDirectory.PaymentApiKey, host.Logs.AllText);
    }

    [Fact]
    public void Zorunlu_liste_tanimsizsa_guvenli_varsayilan_kullanilir()
    {
        var configuration = new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build();

        var requirements = SecretRequirements.FromConfiguration(configuration);

        Assert.Equal(["ConnectionStrings:Main", "PaymentApi:ApiKey"], requirements.Keys);
    }
}
