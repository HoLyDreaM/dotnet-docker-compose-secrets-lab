using Microsoft.Extensions.Configuration;
using SecretsLab.Api.Secrets;
using SecretsLab.Tests.Infrastructure;

namespace SecretsLab.Tests;

/// <summary>Adım 5: Key-per-file sağlayıcısının davranışı.</summary>
public sealed class KeyPerFileConfigurationTests
{
    [Fact]
    public void Dosya_adindaki_cift_alt_cizgi_hiyerarsik_anahtara_donusur()
    {
        using var dir = SecretDirectory.WithApiSecrets();

        var configuration = new ConfigurationBuilder()
            .AddDockerSecrets(dir.Path, reloadOnChange: false)
            .Build();

        Assert.Equal(SecretDirectory.DbConnection, configuration.GetConnectionString("Main"));
        Assert.Equal(SecretDirectory.PaymentApiKey, configuration["PaymentApi:ApiKey"]);
    }

    [Fact]
    public void Dizin_yoksa_kaynak_sessizce_atlanir()
    {
        var missing = Path.Combine(Path.GetTempPath(), "secrets-lab-tests", "yok-" + Guid.NewGuid().ToString("N"));

        var configuration = new ConfigurationBuilder()
            .AddDockerSecrets(missing, reloadOnChange: false)
            .Build();

        Assert.Null(configuration["PaymentApi:ApiKey"]);
    }

    [Fact]
    public void Secret_dosyasi_ayni_anahtardaki_ortam_ayarini_ezer()
    {
        using var dir = SecretDirectory.WithApiSecrets();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["PaymentApi:ApiKey"] = "appsettings-degeri" })
            .AddDockerSecrets(dir.Path, reloadOnChange: false)
            .Build();

        Assert.Equal(SecretDirectory.PaymentApiKey, configuration["PaymentApi:ApiKey"]);
    }

    [Fact]
    public void Ignore_onekli_dosyalar_yapilandirmaya_alinmaz()
    {
        using var dir = new SecretDirectory().Write("ignore.PaymentApi__ApiKey", "yok-sayilmali");

        var configuration = new ConfigurationBuilder()
            .AddDockerSecrets(dir.Path, reloadOnChange: false)
            .Build();

        Assert.Null(configuration["PaymentApi:ApiKey"]);
    }

    [Theory]
    [InlineData("ConnectionStrings:Main", "ConnectionStrings__Main")]
    [InlineData("PaymentApi:ApiKey", "PaymentApi__ApiKey")]
    [InlineData("Telemetry:Token", "Telemetry__Token")]
    public void Yapilandirma_anahtari_compose_target_adina_cevrilir(string key, string expected) =>
        Assert.Equal(expected, DockerSecretsConfigurationExtensions.ToSecretFileName(key));
}
