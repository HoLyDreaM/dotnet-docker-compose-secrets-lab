namespace SecretsLab.Api.Secrets;

/// <summary>
/// Gerekli secret eksik veya geçersiz olduğunda fırlatılır. Mesaj yalnızca anahtar ve dosya
/// adlarını içerir; değer, uzunluk veya parmak izi gibi türetilmiş bilgi içermez.
/// </summary>
public sealed class SecretConfigurationException(IReadOnlyList<string> problems)
    : Exception("Gerekli secret yapılandırması eksik veya geçersiz: " + string.Join("; ", problems))
{
    public IReadOnlyList<string> Problems { get; } = problems;
}
