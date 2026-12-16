namespace SecretsLab.Tests.Infrastructure;

/// <summary>Her test için ayrı, geçici bir "/run/secrets" dizini.</summary>
public sealed class SecretDirectory : IDisposable
{
    public const string DbConnection =
        "Server=db.internal;Database=SecretsLab;User Id=secrets_lab_app;Password=Pw-7f3K9qLx-test-only;TrustServerCertificate=True";

    public const string DbPassword = "Pw-7f3K9qLx-test-only";
    public const string PaymentApiKey = "pk_lab_9c1d7e2b4a6f8e0d-test-only";
    public const string RotatedPaymentApiKey = "pk_lab_rotated_55aa77cc-test-only";
    public const string TelemetryToken = "tt_lab_3e8a1c5f7b9d-test-only";

    public SecretDirectory()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "secrets-lab-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public static SecretDirectory WithApiSecrets() =>
        new SecretDirectory()
            .Write("ConnectionStrings__Main", DbConnection)
            .Write("PaymentApi__ApiKey", PaymentApiKey);

    /// <summary>Docker Compose'un yaptığı gibi: dosya adı = target, içerik = değer (satır sonu yok).</summary>
    public SecretDirectory Write(string fileName, string value)
    {
        File.WriteAllText(System.IO.Path.Combine(Path, fileName), value);
        return this;
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Path, recursive: true);
        }
        catch (IOException)
        {
        }
    }
}
