namespace SecretsLab.Api.Options;

/// <summary>Açık (gizli olmayan) uygulama ayarları.</summary>
public sealed class AppOptions
{
    public const string SectionName = "App";

    /// <summary>Aynı imajın hangi rolde çalıştığı: "api" veya "telemetry".</summary>
    public string Role { get; set; } = "api";
}
