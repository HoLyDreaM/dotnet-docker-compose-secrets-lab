namespace SecretsLab.Api.Secrets;

/// <summary>
/// Container'a bağlanan secret dosyalarının yalnızca ADLARINI listeler.
/// Servis bazlı erişimin (adım 4) gözle doğrulanması içindir; içerik okunmaz.
/// </summary>
public sealed class SecretDirectoryInfo(string directory)
{
    public string Directory { get; } = Path.GetFullPath(directory);

    public bool Exists => System.IO.Directory.Exists(Directory);

    public IReadOnlyList<string> ListFileNames()
    {
        if (!Exists)
        {
            return [];
        }

        return System.IO.Directory
            .EnumerateFiles(Directory)
            .Select(Path.GetFileName)
            .OfType<string>()
            .Where(name => !name.StartsWith('.'))
            .Order(StringComparer.Ordinal)
            .ToArray();
    }
}
