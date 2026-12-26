# Changelog

## 1.0.2 — 2026-12-26

* İlgili makale bağlantıları blogdaki güncel adreslerle değiştirildi

## 1.0.1 — 2026-12-16

* GitHub Actions iş akışı (`.github/workflows/ci.yml`) ve `.gitleaks.toml` kaldırıldı; proje yerelde çalıştırılan bir örnek olarak kalır
* README'den CI bölümü çıkarıldı

## 1.0.0 — 2026-12-16

* İlk sürüm: Docker Compose secrets ve .NET 8 Key-per-file yapılandırması laboratuvarı
* `AddDockerSecrets()` ile `/run/secrets` dizininin isteğe bağlı Key-per-file kaynağı olarak eklenmesi (`__` → `:` eşlemesi)
* Rol bazlı zorunlu secret doğrulaması; eksik, boş veya `CHANGE_ME` içeren değerde maskelenmiş hata ve çıkış kodu 1
* `api` ve `telemetry` servisleriyle servis bazlı secret erişimi (`/secrets/visible`)
* Bağlantı dizesinden yalnızca güvenli parçaları döndüren `/db/connection-info`
* `SecretRotationTracker` ve önbellekli `PaymentApiClient` ile rotasyon gözlemi (`/rotation/status`)
* BuildKit secret mount ile build-time belirteç ayrımı; root olmayan, salt okunur runtime container
* `docker-compose.yml`: `file` ve `environment` secret kaynakları, `read_only`, `cap_drop`, `no-new-privileges`
* `scripts/init-secrets.ps1|.sh` (rastgele yerel secret üretimi) ve `scripts/verify-no-leak.ps1` (imaj/env/log/HTTP/git sızıntı kontrolü)
* xUnit + TestServer ile 28 test
