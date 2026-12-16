using System.Net.Http.Json;
using System.Text.Json;
using SecretsLab.Tests.Infrastructure;

namespace SecretsLab.Tests;

/// <summary>Adım 4: her servis yalnızca kendisine bağlanan secret dosyalarını görür.</summary>
public sealed class LeastPrivilegeTests
{
    [Fact]
    public async Task Api_servisi_yalnizca_kendi_dosyalarini_gorur()
    {
        using var dir = SecretDirectory.WithApiSecrets();
        await using var host = await SecretsLabHost.StartAsync(dir);

        var json = await host.Client.GetFromJsonAsync<JsonElement>("/secrets/visible");
        var files = json.GetProperty("files").EnumerateArray().Select(e => e.GetString()!).ToArray();

        Assert.Equal(["ConnectionStrings__Main", "PaymentApi__ApiKey"], files);
        Assert.Equal("api", json.GetProperty("role").GetString());
    }

    [Fact]
    public async Task Telemetry_servisi_veritabani_parolasini_gormez()
    {
        // Compose'da telemetry servisine yalnızca telemetry_token bağlanır.
        using var dir = new SecretDirectory().Write("Telemetry__Token", SecretDirectory.TelemetryToken);
        await using var host = await SecretsLabHost.StartAsync(dir, requiredSecrets: "Telemetry:Token", role: "telemetry");

        var json = await host.Client.GetFromJsonAsync<JsonElement>("/secrets/visible");
        var files = json.GetProperty("files").EnumerateArray().Select(e => e.GetString()!).ToArray();

        Assert.Equal(["Telemetry__Token"], files);
        Assert.Null(host.App.Configuration["ConnectionStrings:Main"]);
    }
}
