namespace SecretsLab.Api.Options;

/// <summary>Üçüncü taraf ödeme servisi ayarları. ApiKey bir secret'tır ve yalnızca /run/secrets üzerinden gelir.</summary>
public sealed class PaymentApiOptions
{
    public const string SectionName = "PaymentApi";
    public const string ApiKeyConfigurationKey = "PaymentApi:ApiKey";

    public string? BaseUrl { get; set; }

    public string? ApiKey { get; set; }
}
