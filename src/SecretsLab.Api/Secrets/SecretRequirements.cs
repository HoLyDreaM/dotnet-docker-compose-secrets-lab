namespace SecretsLab.Api.Secrets;

/// <summary>
/// Bu rolün çalışabilmek için ihtiyaç duyduğu secret anahtarları.
/// Her servis yalnızca kendi listesini doğrular (en az yetki).
/// </summary>
public sealed class SecretRequirements
{
    private SecretRequirements(IReadOnlyList<string> keys) => Keys = keys;

    public IReadOnlyList<string> Keys { get; }

    public static SecretRequirements FromConfiguration(IConfiguration configuration) =>
        Parse(configuration[SecretDefaults.RequiredKey] ?? SecretDefaults.DefaultRequired);

    public static SecretRequirements Parse(string? value) =>
        new((value ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray());

    public bool Contains(string key) => Keys.Contains(key, StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<SecretStatus> Evaluate(IConfiguration configuration) =>
        Keys.Select(key => new SecretStatus(
                key,
                DockerSecretsConfigurationExtensions.ToSecretFileName(key),
                Classify(configuration[key])))
            .ToArray();

    public void EnsureSatisfied(IConfiguration configuration, ILogger logger)
    {
        var statuses = Evaluate(configuration);
        var problems = statuses
            .Where(s => s.State != SecretState.Present)
            .Select(s => s.State == SecretState.Placeholder
                ? $"{s.Key} örnek (CHANGE_ME) değer içeriyor (dosya: {s.FileName})"
                : $"{s.Key} bulunamadı (beklenen dosya: {s.FileName})")
            .ToArray();

        if (problems.Length > 0)
        {
            logger.LogCritical("Secret doğrulaması başarısız. Sorunlu anahtarlar: {Problems}", string.Join("; ", problems));
            throw new SecretConfigurationException(problems);
        }

        logger.LogInformation(
            "Secret doğrulaması başarılı. Yüklü anahtarlar: {Keys}",
            string.Join(", ", statuses.Select(s => s.Key)));
    }

    private static SecretState Classify(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return SecretState.Missing;
        }

        return value.Contains(SecretDefaults.PlaceholderMarker, StringComparison.OrdinalIgnoreCase)
            ? SecretState.Placeholder
            : SecretState.Present;
    }
}

public enum SecretState
{
    Present,
    Missing,
    Placeholder
}

/// <summary>Bir secret'ın durumu. Değerin kendisini taşımaz.</summary>
public sealed record SecretStatus(string Key, string FileName, SecretState State)
{
    public bool Present => State == SecretState.Present;
}
