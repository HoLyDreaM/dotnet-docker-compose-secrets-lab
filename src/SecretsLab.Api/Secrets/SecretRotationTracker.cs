using Microsoft.Extensions.Primitives;

namespace SecretsLab.Api.Secrets;

/// <summary>
/// Adım 7: yapılandırma yeniden yüklendiğinde hangi secret'ların değiştiğini izler.
/// Değeri değil; anahtar adını, yeniden yükleme sayısını ve zamanını kaydeder.
/// </summary>
public sealed class SecretRotationTracker : IDisposable
{
    private readonly IConfiguration _configuration;
    private readonly SecretRequirements _requirements;
    private readonly ILogger<SecretRotationTracker> _logger;
    private readonly TimeProvider _timeProvider;
    private readonly IDisposable _subscription;
    private readonly object _gate = new();

    private readonly Dictionary<string, byte[]?> _startup;
    private Dictionary<string, byte[]?> _last;
    private int _reloadCount;
    private DateTimeOffset? _lastReloadUtc;
    private DateTimeOffset? _lastRotationUtc;

    public SecretRotationTracker(
        IConfiguration configuration,
        SecretRequirements requirements,
        ILogger<SecretRotationTracker> logger,
        TimeProvider? timeProvider = null)
    {
        _configuration = configuration;
        _requirements = requirements;
        _logger = logger;
        _timeProvider = timeProvider ?? TimeProvider.System;
        StartedUtc = _timeProvider.GetUtcNow();

        _startup = Snapshot();
        _last = new Dictionary<string, byte[]?>(_startup, StringComparer.OrdinalIgnoreCase);
        _subscription = ChangeToken.OnChange(_configuration.GetReloadToken, OnReload);
    }

    public DateTimeOffset StartedUtc { get; }

    public RotationSnapshot GetSnapshot()
    {
        lock (_gate)
        {
            var current = Snapshot();
            var keys = _requirements.Keys
                .Select(key => new KeyRotationState(
                    key,
                    Present: current[key] is not null,
                    ChangedSinceStartup: !SecretFingerprint.AreEqual(_startup[key], current[key])))
                .ToArray();

            return new RotationSnapshot(StartedUtc, _reloadCount, _lastReloadUtc, _lastRotationUtc, keys);
        }
    }

    internal byte[]? CurrentFingerprint(string key) => SecretFingerprint.Compute(_configuration[key]);

    private void OnReload()
    {
        lock (_gate)
        {
            var current = Snapshot();
            var changed = _requirements.Keys
                .Where(key => !SecretFingerprint.AreEqual(_last[key], current[key]))
                .ToArray();

            _reloadCount++;
            _lastReloadUtc = _timeProvider.GetUtcNow();
            _last = current;

            if (changed.Length == 0)
            {
                _logger.LogDebug("Yapılandırma yeniden yüklendi; izlenen secret'larda değişiklik yok.");
                return;
            }

            _lastRotationUtc = _lastReloadUtc;
            _logger.LogWarning(
                "Secret değişikliği algılandı: {Keys}. Değeri başlangıçta önbelleğe alan istemciler yeniden başlatılmalıdır.",
                string.Join(", ", changed));
        }
    }

    private Dictionary<string, byte[]?> Snapshot() =>
        _requirements.Keys.ToDictionary(
            key => key,
            key => SecretFingerprint.Compute(_configuration[key]),
            StringComparer.OrdinalIgnoreCase);

    public void Dispose() => _subscription.Dispose();
}

public sealed record RotationSnapshot(
    DateTimeOffset StartedUtc,
    int ReloadCount,
    DateTimeOffset? LastReloadUtc,
    DateTimeOffset? LastRotationUtc,
    IReadOnlyList<KeyRotationState> Keys);

public sealed record KeyRotationState(string Key, bool Present, bool ChangedSinceStartup);
