using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SecretsLab.Tests.Infrastructure;

namespace SecretsLab.Tests;

/// <summary>Hiçbir uç nokta secret değerini veya parçasını döndürmemeli.</summary>
public sealed class EndpointLeakTests
{
    private static readonly string[] Endpoints =
    [
        "/", "/health", "/secrets/status", "/secrets/visible", "/db/connection-info", "/rotation/status"
    ];

    [Fact]
    public async Task Tum_uc_noktalar_secret_degerini_gizler()
    {
        using var dir = SecretDirectory.WithApiSecrets();
        await using var host = await SecretsLabHost.StartAsync(dir);

        foreach (var endpoint in Endpoints)
        {
            var body = await host.Client.GetStringAsync(endpoint);

            Assert.DoesNotContain(SecretDirectory.DbPassword, body);
            Assert.DoesNotContain(SecretDirectory.PaymentApiKey, body);
            Assert.DoesNotContain("Password=", body, StringComparison.OrdinalIgnoreCase);
        }

        Assert.DoesNotContain(SecretDirectory.DbPassword, host.Logs.AllText);
        Assert.DoesNotContain(SecretDirectory.PaymentApiKey, host.Logs.AllText);
    }

    [Fact]
    public async Task Baglanti_bilgisi_yalnizca_guvenli_parcalari_dondurur()
    {
        using var dir = SecretDirectory.WithApiSecrets();
        await using var host = await SecretsLabHost.StartAsync(dir);

        var json = await host.Client.GetFromJsonAsync<JsonElement>("/db/connection-info");

        Assert.Equal("db.internal", json.GetProperty("server").GetString());
        Assert.Equal("SecretsLab", json.GetProperty("database").GetString());
        Assert.True(json.GetProperty("passwordPresent").GetBoolean());
        Assert.True(json.GetProperty("userPresent").GetBoolean());
        Assert.False(json.TryGetProperty("password", out _));
    }

    [Fact]
    public async Task Secret_durumu_varligi_raporlar_degeri_degil()
    {
        using var dir = SecretDirectory.WithApiSecrets();
        await using var host = await SecretsLabHost.StartAsync(dir);

        var json = await host.Client.GetFromJsonAsync<JsonElement>("/secrets/status");
        var required = json.GetProperty("required").EnumerateArray().ToArray();

        Assert.Equal(2, required.Length);
        Assert.All(required, item => Assert.True(item.GetProperty("present").GetBoolean()));
        Assert.Contains(required, item => item.GetProperty("fileName").GetString() == "ConnectionStrings__Main");
    }

    [Fact]
    public async Task Baglanti_dizesi_verilmeyen_serviste_bilgi_404_doner()
    {
        using var dir = new SecretDirectory().Write("Telemetry__Token", SecretDirectory.TelemetryToken);
        await using var host = await SecretsLabHost.StartAsync(dir, requiredSecrets: "Telemetry:Token", role: "telemetry");

        var response = await host.Client.GetAsync("/db/connection-info");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
