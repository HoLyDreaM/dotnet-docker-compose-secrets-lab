using System.Net.Http.Json;
using System.Text.Json;
using SecretsLab.Tests.Infrastructure;

namespace SecretsLab.Tests;

/// <summary>
/// Adım 7: dosyanın güncellenmesi, uygulamanın yeni değeri otomatik kullanacağı anlamına gelmez.
/// </summary>
public sealed class RotationTests
{
    [Fact]
    public async Task Baslangicta_istemci_guncel_anahtari_kullanir()
    {
        using var dir = SecretDirectory.WithApiSecrets();
        await using var host = await SecretsLabHost.StartAsync(dir);

        var json = await host.Client.GetFromJsonAsync<JsonElement>("/rotation/status");

        Assert.Equal(0, json.GetProperty("reloadCount").GetInt32());
        Assert.True(json.GetProperty("paymentClient").GetProperty("usingCurrentKey").GetBoolean());
        Assert.All(json.GetProperty("keys").EnumerateArray(), k => Assert.False(k.GetProperty("changedSinceStartup").GetBoolean()));
    }

    [Fact]
    public async Task Dosya_degisince_yapilandirma_guncellenir_ama_onbellekli_istemci_eski_anahtarda_kalir()
    {
        using var dir = SecretDirectory.WithApiSecrets();
        await using var host = await SecretsLabHost.StartAsync(dir);

        dir.Write("PaymentApi__ApiKey", SecretDirectory.RotatedPaymentApiKey);
        host.ReloadConfiguration();

        // Yapılandırma yeni değeri görür...
        Assert.Equal(SecretDirectory.RotatedPaymentApiKey, host.App.Configuration["PaymentApi:ApiKey"]);

        // ...ama başlangıçta anahtarı yakalayan istemci yeniden başlatılana kadar eski değerdedir.
        var json = await host.Client.GetFromJsonAsync<JsonElement>("/rotation/status");
        var client = json.GetProperty("paymentClient");
        Assert.False(client.GetProperty("usingCurrentKey").GetBoolean());
        Assert.True(client.GetProperty("restartRequired").GetBoolean());
        // Reload() her sağlayıcı için ayrı bir değişiklik olayı üretebilir; en az bir olay beklenir.
        Assert.True(json.GetProperty("reloadCount").GetInt32() >= 1);
        Assert.True(json.TryGetProperty("lastRotationUtc", out var rotation) && rotation.ValueKind != JsonValueKind.Null);

        var keys = json.GetProperty("keys").EnumerateArray().ToDictionary(
            k => k.GetProperty("key").GetString()!,
            k => k.GetProperty("changedSinceStartup").GetBoolean());
        Assert.True(keys["PaymentApi:ApiKey"]);
        Assert.False(keys["ConnectionStrings:Main"]);

        // Log yalnızca anahtar adını içerir; eski veya yeni değer yazılmaz.
        Assert.Contains(host.Logs.Lines, line => line.Contains("Secret değişikliği algılandı") && line.Contains("PaymentApi:ApiKey"));
        Assert.DoesNotContain(SecretDirectory.PaymentApiKey, host.Logs.AllText);
        Assert.DoesNotContain(SecretDirectory.RotatedPaymentApiKey, host.Logs.AllText);
        Assert.DoesNotContain(SecretDirectory.RotatedPaymentApiKey, json.GetRawText());
    }

    [Fact]
    public async Task Yeniden_baslatilan_uygulama_yeni_anahtari_kullanir()
    {
        using var dir = SecretDirectory.WithApiSecrets();
        await using (var first = await SecretsLabHost.StartAsync(dir))
        {
            dir.Write("PaymentApi__ApiKey", SecretDirectory.RotatedPaymentApiKey);
        }

        // Kontrollü yeniden başlatma (docker compose up -d --force-recreate api)
        await using var second = await SecretsLabHost.StartAsync(dir);
        var json = await second.Client.GetFromJsonAsync<JsonElement>("/rotation/status");

        Assert.True(json.GetProperty("paymentClient").GetProperty("usingCurrentKey").GetBoolean());
        Assert.Equal(SecretDirectory.RotatedPaymentApiKey, second.App.Configuration["PaymentApi:ApiKey"]);
    }

    [Fact]
    public async Task Degismeyen_yeniden_yukleme_rotasyon_sayilmaz()
    {
        using var dir = SecretDirectory.WithApiSecrets();
        await using var host = await SecretsLabHost.StartAsync(dir);

        host.ReloadConfiguration();

        var json = await host.Client.GetFromJsonAsync<JsonElement>("/rotation/status");
        // Reload() her sağlayıcı için ayrı bir değişiklik olayı üretebilir; en az bir olay beklenir.
        Assert.True(json.GetProperty("reloadCount").GetInt32() >= 1);
        Assert.Equal(JsonValueKind.Null, json.GetProperty("lastRotationUtc").ValueKind);
    }
}
