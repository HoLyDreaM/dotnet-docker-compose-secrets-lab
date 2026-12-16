using System.Data.Common;

namespace SecretsLab.Api.Secrets;

/// <summary>
/// Bağlantı dizesinden yalnızca güvenli parçaları çıkarır. Parola ve kullanıcı bilgisi
/// döndürülmez; yalnızca var olup olmadıkları raporlanır.
/// </summary>
public static class ConnectionStringInspector
{
    private static readonly string[] ServerKeys = ["Server", "Data Source", "Host", "Address", "Addr"];
    private static readonly string[] DatabaseKeys = ["Database", "Initial Catalog"];
    private static readonly string[] PasswordKeys = ["Password", "Pwd"];
    private static readonly string[] UserKeys = ["User Id", "UserID", "Uid", "User", "Username"];

    public static ConnectionStringSummary Inspect(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return new ConnectionStringSummary(false, null, null, false, false);
        }

        try
        {
            var builder = new DbConnectionStringBuilder { ConnectionString = connectionString };
            return new ConnectionStringSummary(
                Valid: true,
                Server: Find(builder, ServerKeys),
                Database: Find(builder, DatabaseKeys),
                UserPresent: Find(builder, UserKeys) is not null,
                PasswordPresent: Find(builder, PasswordKeys) is not null);
        }
        catch (ArgumentException)
        {
            // Hata mesajı bağlantı dizesinin bir parçasını içerebilir; bu yüzden yutulup yalnızca "geçersiz" denir.
            return new ConnectionStringSummary(false, null, null, false, false);
        }
    }

    private static string? Find(DbConnectionStringBuilder builder, IEnumerable<string> keys)
    {
        foreach (var key in keys)
        {
            if (builder.TryGetValue(key, out var value) && value is not null && !string.IsNullOrWhiteSpace(value.ToString()))
            {
                return value.ToString();
            }
        }

        return null;
    }
}

public sealed record ConnectionStringSummary(
    bool Valid,
    string? Server,
    string? Database,
    bool UserPresent,
    bool PasswordPresent);
