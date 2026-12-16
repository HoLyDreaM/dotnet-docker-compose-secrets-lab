using Microsoft.Extensions.Options;
using SecretsLab.Api.Options;
using SecretsLab.Api.Secrets;

namespace SecretsLab.Api.Services;

/// <summary>
/// Kimlik bilgisini başlangıçta okuyup bellekte tutan tipik bir istemciyi temsil eder.
/// Secret dosyası değişse bile bu istemci yeniden başlatılana kadar eski değeri kullanır;
/// rotasyon planının neden "kontrollü yeniden başlatma" adımı içermesi gerektiğini gösterir.
/// Gerçek bir HTTP çağrısı yapılmaz.
/// </summary>
public sealed class PaymentApiClient
{
    private readonly byte[]? _capturedFingerprint;

    public PaymentApiClient(IOptions<PaymentApiOptions> options, TimeProvider? timeProvider = null)
    {
        _capturedFingerprint = SecretFingerprint.Compute(options.Value.ApiKey);
        CreatedUtc = (timeProvider ?? TimeProvider.System).GetUtcNow();
    }

    public DateTimeOffset CreatedUtc { get; }

    public bool HasKey => _capturedFingerprint is not null;

    /// <summary>İstemcinin elindeki anahtar, yapılandırmadaki güncel anahtarla aynı mı?</summary>
    public bool IsUsingCurrentKey(byte[]? currentFingerprint) =>
        SecretFingerprint.AreEqual(_capturedFingerprint, currentFingerprint);
}
