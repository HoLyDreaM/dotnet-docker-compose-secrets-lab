namespace SecretsLab.Api.Secrets;

public static class DockerSecretsConfigurationExtensions
{
    /// <summary>
    /// Bir dizindeki her dosyayı Key-per-file sağlayıcısıyla yapılandırmaya ekler:
    /// dosya adı anahtar, dosya içeriği değerdir. Dosya adındaki "__" hiyerarşi ayırıcısı ":" olur
    /// (ConnectionStrings__Main -> ConnectionStrings:Main).
    /// </summary>
    /// <remarks>
    /// Kaynak en son eklendiği için appsettings ve ortam değişkenlerindeki aynı anahtarı ezer.
    /// Dizin yoksa (container dışı geliştirme) sessizce atlanır.
    /// </remarks>
    public static IConfigurationBuilder AddDockerSecrets(
        this IConfigurationBuilder builder,
        string directory,
        bool reloadOnChange = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);

        return builder.AddKeyPerFile(directoryPath: Path.GetFullPath(directory), optional: true, reloadOnChange: reloadOnChange);
    }

    /// <summary>"ConnectionStrings:Main" anahtarının /run/secrets içindeki dosya adı: "ConnectionStrings__Main".</summary>
    public static string ToSecretFileName(string configurationKey) =>
        configurationKey.Replace(ConfigurationPath.KeyDelimiter, "__", StringComparison.Ordinal);
}
