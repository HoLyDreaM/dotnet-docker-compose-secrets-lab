using System.Security.Cryptography;
using System.Text;

namespace SecretsLab.Api.Secrets;

/// <summary>
/// Secret değişti mi sorusunu değeri saklamadan yanıtlamak için SHA-256 özeti.
/// Özet yalnızca süreç belleğinde karşılaştırma için kullanılır; HTTP yanıtına veya loga yazılmaz.
/// (Düşük entropili parolalarda özet de sözlük saldırısına açık olabilir.)
/// </summary>
internal static class SecretFingerprint
{
    public static byte[]? Compute(string? value) =>
        string.IsNullOrEmpty(value) ? null : SHA256.HashData(Encoding.UTF8.GetBytes(value));

    public static bool AreEqual(byte[]? left, byte[]? right)
    {
        if (left is null || right is null)
        {
            return left is null && right is null;
        }

        return CryptographicOperations.FixedTimeEquals(left, right);
    }
}
