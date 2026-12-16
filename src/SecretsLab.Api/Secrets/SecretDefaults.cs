namespace SecretsLab.Api.Secrets;

public static class SecretDefaults
{
    /// <summary>Docker Compose secret dosyalarını varsayılan olarak bu dizine bağlar.</summary>
    public const string Directory = "/run/secrets";

    /// <summary>Dizini değiştirmek için: ortam değişkeni Secrets__Directory veya --Secrets:Directory=...</summary>
    public const string DirectoryKey = "Secrets:Directory";

    public const string ReloadOnChangeKey = "Secrets:ReloadOnChange";

    /// <summary>Virgülle ayrılmış zorunlu yapılandırma anahtarları, ör. "ConnectionStrings:Main,PaymentApi:ApiKey".</summary>
    public const string RequiredKey = "Secrets:Required";

    /// <summary>
    /// Secrets:Required hiç tanımlanmamışsa (ör. appsettings.json bulunamadıysa) kullanılan güvenli varsayılan.
    /// Ayar yokluğu "hiçbir secret gerekmez" anlamına gelmez. Bilinçli olarak boş liste için "" verin.
    /// </summary>
    public const string DefaultRequired = "ConnectionStrings:Main,PaymentApi:ApiKey";

    /// <summary>Örnek dosyalardan kopyalanıp değiştirilmemiş değerler bu işareti içerir ve reddedilir.</summary>
    public const string PlaceholderMarker = "CHANGE_ME";
}
