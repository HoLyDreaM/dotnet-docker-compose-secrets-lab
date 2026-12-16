İlgili makale: [Docker Compose Secrets Yönetimi: 7 Adımda Güvenli .NET Dağıtımı](https://www.mehmet-ozdemir.com.tr/docker-compose-secrets-yonetimi/)

# Docker Compose Secrets Lab (.NET 8)

**Proje kökü:** `dotnet-docker-compose-secrets-lab/`

Docker Compose secrets, ASP.NET Core **Key-per-file** yapılandırması ve güvenli yerel dağıtım akışını gösteren çalışan bir laboratuvar. Amaç parolaları başka bir ayar alanına taşımak değil; sırrın **kaynak koddan, imajdan, ortam değişkenlerinden, loglardan ve yetkisiz servislerden** uzak tutulduğu, rotasyonu gözlemlenebilen bir yaşam döngüsü kurmaktır.

> Bu depo bir **demo / öğrenme** ortamıdır. Gerçek erişim bilgisi içermez; üretimde Compose secret kaynağı güvenilir bir secret manager, dosya izinleri, kimlik yönetimi ve denetim kayıtlarıyla birlikte değerlendirilmelidir.

## Bu Proje Neyi Gösteriyor?

| Makaledeki adım | Projedeki karşılığı |
|---|---|
| 1. Sırrı ve tehdit modelini sınıflandırın | Açık ayarlar `appsettings.json`'da, gizli değerler yalnızca `/run/secrets` üzerinden; her rolün zorunlu secret listesi ayrı (`Secrets:Required`) |
| 2. Gizli değeri repodan ve imajdan çıkarın | `secrets/*.txt` ve `.env` git'e girmez; `.dockerignore` secret klasörünü build context'inden çıkarır; Dockerfile'da secret taşıyan `ARG`/`ENV` yok |
| 3. Compose secret kaynağını tanımlayın | `docker-compose.yml` üst düzey `secrets:` bölümü — `file:` ve `environment:` kaynakları |
| 4. Erişimi servis bazında sınırlandırın | `api` yalnızca veritabanı + ödeme anahtarını, `telemetry` yalnızca kendi belirtecini görür (`GET /secrets/visible`) |
| 5. .NET Key-per-file yapılandırmasını kurun | `AddDockerSecrets()` → `AddKeyPerFile("/run/secrets", optional: true)`; `ConnectionStrings__Main` → `ConnectionStrings:Main`; eksik secret'ta maskelenmiş başlatma hatası |
| 6. Build-time ve runtime sırlarını ayırın | `RUN --mount=type=secret,id=nuget_token` ile build secret yalnızca restore adımında; runtime secret container başlarken bağlanır |
| 7. Rotasyon, gözlem ve olay müdahalesi | `SecretRotationTracker` değişen anahtar **adını** loglar; `PaymentApiClient` önbelleğe aldığı eski anahtarla kalır ve `restartRequired` döner; CI'da gitleaks + imaj kanarya kontrolü |

## Mimari

```mermaid
flowchart LR
    subgraph Host["Host / CI (repoda değil)"]
        F1["secrets/db_connection.txt"]
        F2["secrets/payment_api_key.txt"]
        E1["TELEMETRY_TOKEN (.env / ortam)"]
        F3["secrets/nuget_token.txt"]
    end

    subgraph Build["docker build (BuildKit)"]
        R["RUN --mount=type=secret<br/>dotnet restore"]
    end

    subgraph Api["api container"]
        A1["/run/secrets/ConnectionStrings__Main"]
        A2["/run/secrets/PaymentApi__ApiKey"]
        AK["Key-per-file → IConfiguration"]
    end

    subgraph Tel["telemetry container"]
        T1["/run/secrets/Telemetry__Token"]
        TK["Key-per-file → IConfiguration"]
    end

    F3 -. yalnızca build adımı .-> R
    F1 --> A1 --> AK
    F2 --> A2 --> AK
    E1 --> T1 --> TK
```

Aynı imaj (`secrets-lab-api:local`) iki rolde çalışır. Fark yalnızca hangi secret dosyalarının bağlandığı ve `Secrets__Required` listesidir.

## Proje Yapısı

```text
dotnet-docker-compose-secrets-lab.sln
src/SecretsLab.Api/
  Program.cs                        # maskelenmiş başlatma hatası, çıkış kodu 1
  SecretsLabApp.cs                  # Key-per-file kaynağı + doğrulama + uç noktalar
  Secrets/
    DockerSecretsConfigurationExtensions.cs  # AddDockerSecrets(), "__" ↔ ":" eşlemesi
    SecretRequirements.cs           # rol bazlı zorunlu secret listesi, CHANGE_ME reddi
    SecretRotationTracker.cs        # değişen anahtar adlarını izler (değeri değil)
    SecretDirectoryInfo.cs          # container'ın gördüğü dosya ADLARI
    ConnectionStringInspector.cs    # bağlantı dizesinden yalnızca güvenli parçalar
    SecretFingerprint.cs            # bellek içi SHA-256 karşılaştırma
  Services/PaymentApiClient.cs      # anahtarı başlangıçta önbelleğe alan istemci örneği
  Endpoints/SecretsLabEndpoints.cs
tests/SecretsLab.Tests/             # xUnit + TestServer, 28 test
secrets/*.example                   # şablonlar (gerçek dosyalar git dışı)
scripts/init-secrets.ps1|.sh        # rastgele yerel secret üretimi
scripts/verify-no-leak.ps1          # imaj/env/log/HTTP/git sızıntı kontrolü
Dockerfile                          # BuildKit secret mount, root olmayan kullanıcı
docker-compose.yml                  # file + environment kaynakları, servis bazlı erişim
.github/workflows/ci.yml            # test, gitleaks, imaj kanarya kontrolü
.gitleaks.toml
```

## Gereksinimler

* .NET 8 SDK (`net8.0`, `global.json` ile 8.0.4xx roll-forward)
* Docker Desktop veya Docker Engine + Compose v2 (BuildKit varsayılan açık)
* PowerShell 5.1+ ya da POSIX `sh` (script'ler için)

## Hızlı Başlangıç (Docker Compose)

```powershell
git clone https://github.com/HoLyDreaM/dotnet-docker-compose-secrets-lab.git
cd dotnet-docker-compose-secrets-lab

# 1) Yerel, rastgele ve gerçek olmayan secret'ları üret (değerler ekrana yazılmaz)
./scripts/init-secrets.ps1          # Linux/macOS: ./scripts/init-secrets.sh

# 2) İmajı derle ve iki servisi başlat
docker compose up -d --build

# 3) Kontrol et
curl.exe http://localhost:5260/secrets/status
curl.exe http://localhost:5260/secrets/visible
curl.exe http://localhost:5261/secrets/visible
curl.exe http://localhost:5260/db/connection-info

# 4) Sızıntı kontrollerini çalıştır
./scripts/verify-no-leak.ps1
```

| Servis | Rol | Port | Görebildiği secret dosyaları |
|---|---|---|---|
| `api` | `api` | `5260` | `ConnectionStrings__Main`, `PaymentApi__ApiKey` |
| `telemetry` | `telemetry` | `5261` | `Telemetry__Token` |

Portlar Compose tarafından tüm arayüzlerde yayımlanır (`0.0.0.0`). LAN'daki başka bir makineden (ör. Debian üzerindeki Playwright) `http://<Windows-LAN-IP>:5260` adresiyle erişilebilir; `verify-no-leak.ps1 -BaseHost <IP>` aynı adresle çalışır.

## Compose Secret Tanımı

```yaml
services:
  api:
    secrets:
      - source: db_connection
        target: ConnectionStrings__Main     # /run/secrets/ConnectionStrings__Main
      - source: payment_api_key
        target: PaymentApi__ApiKey
  telemetry:
    secrets:
      - source: telemetry_token
        target: Telemetry__Token

secrets:
  db_connection:
    file: ./secrets/db_connection.txt
  payment_api_key:
    file: ./secrets/payment_api_key.txt
  telemetry_token:
    environment: TELEMETRY_TOKEN            # host ortamı veya yerel .env
  nuget_token:
    file: ./secrets/nuget_token.txt         # yalnızca build
```

* Üst düzeyde tanımlanan secret **otomatik olarak** hiçbir servise verilmez; servis kendi `secrets:` listesinde açıkça istemelidir.
* `target` adı .NET yapılandırma anahtarına göre seçilir: `__` → `:`.
* Container'da `env` çıktısında hiçbir secret görünmez; değer yalnızca dosyadadır.
* Servisler `read_only`, `cap_drop: [ALL]`, `no-new-privileges` ve root olmayan kullanıcı (`$APP_UID`) ile çalışır.

## .NET Key-per-file Yapılandırması

```csharp
var secretsDirectory = builder.Configuration["Secrets:Directory"] ?? "/run/secrets";
builder.Configuration.AddKeyPerFile(directoryPath: secretsDirectory, optional: true, reloadOnChange: true);
```

* Kaynak **en son** eklenir; aynı anahtar `appsettings.json` veya ortam değişkeninde varsa secret dosyası kazanır.
* `optional: true` sayesinde container dışında (ör. `dotnet run`) dizin yoksa uygulama bozulmaz.
* `ignore.` önekli dosyalar yapılandırmaya alınmaz (Key-per-file varsayılanı).
* Başlangıçta `Secrets:Required` listesi doğrulanır. Eksik, boş veya `CHANGE_ME` içeren değerde uygulama **çıkış kodu 1** ile durur ve yalnızca anahtar/dosya adını yazar:

```text
[secrets-lab] Başlatma durduruldu: Gerekli secret yapılandırması eksik veya geçersiz:
ConnectionStrings:Main bulunamadı (beklenen dosya: ConnectionStrings__Main)
```

`Secrets:Required` hiç tanımlanmamışsa güvenli varsayılan (`ConnectionStrings:Main,PaymentApi:ApiKey`) kullanılır; ayarın yokluğu "secret gerekmez" anlamına gelmez.

## Uç Noktalar

Hiçbir uç nokta secret değerini, uzunluğunu veya özetini döndürmez.

| Method | Path | Açıklama |
|---|---|---|
| GET | `/` | Rol, ortam ve uç nokta listesi |
| GET | `/health` | Zorunlu secret'lar tam mı? (`Healthy` / `503 Unhealthy`) |
| GET | `/secrets/status` | Her zorunlu anahtar için dosya adı ve `Present / Missing / Placeholder` |
| GET | `/secrets/visible` | Bu container'a bağlanan secret dosyalarının **adları** |
| GET | `/db/connection-info` | Bağlantı dizesinden sunucu ve veritabanı; parola yalnızca `passwordPresent: true` |
| GET | `/rotation/status` | Yeniden yükleme sayısı, değişen anahtarlar, istemcinin yeniden başlatma ihtiyacı |

## Build-time ve Runtime Secret Ayrımı

```dockerfile
ARG PRIVATE_FEED_URL=""          # gizli değil, yalnızca adres
RUN --mount=type=secret,id=nuget_token,required=false \
    if [ -n "$PRIVATE_FEED_URL" ] && [ -s /run/secrets/nuget_token ]; then \
      dotnet nuget add source "$PRIVATE_FEED_URL" --name private; \
      NuGetPackageSourceCredentials_private="Username=build;Password=$(cat /run/secrets/nuget_token)"; \
      export NuGetPackageSourceCredentials_private; \
    fi; \
    dotnet restore ...
```

* Belirteç yalnızca bu `RUN` adımı süresince bağlanır; imaj katmanına, `docker history` çıktısına veya runtime imajına girmez.
* Kimlik bilgisi `nuget.config` dosyasına yazılmaz; NuGet'in ortam değişkeni yalnızca o kabuk sürecinde yaşar.
* `ARG` / `ENV` ile secret taşımak imaj geçmişinde kalıcı iz bırakır; bu projede kullanılmaz.
* Özel feed kullanmıyorsanız `secrets/nuget_token.txt` boş kalır ve adım atlanır.

```powershell
# Özel feed ile derleme örneği (adres gizli değildir)
$env:PRIVATE_FEED_URL = "https://pkgs.example.com/nuget/v3/index.json"
docker compose build
```

## Rotasyon Akışı

Dosyanın güncellenmesi, uygulamanın yeni değeri otomatik kullanacağı anlamına gelmez. Bu lab iki davranışı birlikte gösterir:

* `IConfiguration` dosya değişikliğini Key-per-file `reloadOnChange` ile görür (`DOTNET_USE_POLLING_FILE_WATCHER=true`).
* `PaymentApiClient` gibi anahtarı başlangıçta okuyup bellekte tutan istemciler eski değerle devam eder; `/rotation/status` bunu `restartRequired: true` olarak raporlar.

Önerilen rotasyon sırası:

1. Hedef sistemde yeni değeri oluşturun ve geçerli kılın (gerekirse kısa süreli **çift anahtar penceresi**).
2. Host'taki secret dosyasını güncelleyin: `./scripts/init-secrets.ps1 -Force` (prova) veya secret manager'dan yeni sürümü yazın.
3. İş yükünü kontrollü yeniden oluşturun: `docker compose up -d --force-recreate api`
4. Doğrulayın: `/health`, `/rotation/status` (`usingCurrentKey: true`).
5. Eski değeri hedef sistemde iptal edin.

> Not: Compose (swarm dışı) secret dosyasını bind mount ile bağlar. Birçok editör dosyayı "yeni dosya oluşturup yeniden adlandırarak" kaydeder; bu durumda çalışan container eski dosyayı görmeye devam eder. Rotasyonun güvenilir yolu container'ı yeniden oluşturmaktır.

Loglarda yalnızca anahtar adı görünür:

```text
warn: SecretsLab.Api.Secrets.SecretRotationTracker[0]
      Secret değişikliği algılandı: PaymentApi:ApiKey. Değeri başlangıçta önbelleğe alan istemciler yeniden başlatılmalıdır.
```

## Container Dışında Çalıştırma (dotnet run)

`/run/secrets` yoksa Key-per-file kaynağı atlanır. Geliştirme ortamında değerleri **User Secrets** ile verin (Development ortamında otomatik yüklenir, repoya girmez):

```powershell
cd src/SecretsLab.Api
dotnet user-secrets set "ConnectionStrings:Main" "Server=localhost;Database=SecretsLab;User Id=dev;Password=<yerel-parola>"
dotnet user-secrets set "PaymentApi:ApiKey" "<yerel-anahtar>"
dotnet run
```

Uygulama `http://0.0.0.0:5260` üzerinde dinler. Alternatif olarak container düzenini taklit eden bir klasör kullanılabilir: `dotnet run -- --Secrets:Directory=C:\yol\secrets-dizini` (dosya adları `ConnectionStrings__Main`, `PaymentApi__ApiKey`).

## Dosya İzinleri

* **Linux/macOS:** `init-secrets.sh` klasörü `0700`, dosyaları `0644` yapar. Compose (swarm dışı) `uid`/`gid`/`mode` ayarlarını uygulamaz; container içindeki root olmayan kullanıcının (`APP_UID`) okuyabilmesi için dosya okunabilir olmalıdır. Host tarafındaki koruma klasör izniyle sağlanır.
* **Windows:** `secrets` klasörünün NTFS izinlerinin yalnızca geliştirici hesabına açık olduğunu kontrol edin.
* **CI:** Secret'ı kalıcı çalışma alanına değil, iş süresince üretilen ve iş sonunda silinen geçici dosyaya yazın (`ci.yml` içindeki `RUNNER_TEMP` örneği).

## Testlerin Çalıştırılması

```powershell
dotnet test
```

Testler her senaryo için geçici bir dizini `/run/secrets` gibi kullanır ve uygulamayı TestServer üzerinde başlatır:

1. `ConnectionStrings__Main` dosyası `ConnectionStrings:Main` anahtarına dönüşür
2. Dizin yoksa kaynak sessizce atlanır; secret dosyası ortam ayarını ezer; `ignore.` önekli dosya okunmaz
3. Eksik / boş / `CHANGE_ME` secret'ta kontrollü hata; mesaj ve loglarda değer yok
4. Hiçbir uç nokta ve log satırı secret değerini içermez
5. `api` iki dosyayı, `telemetry` yalnızca kendi belirtecini görür
6. Dosya değişince yapılandırma güncellenir, önbellekli istemci `restartRequired` döner; yeniden başlatma sonrası yeni anahtar kullanılır
7. Bağlantı dizesi incelemesi parolayı döndürmez

## CI Hattı

`.github/workflows/ci.yml`:

* `permissions: contents: read` — job izinleri en az yetkiyle
* `test` — restore, build, test
* `secret-scan` — gitleaks ile tüm commit geçmişi taraması (`.gitleaks.toml` yalnızca test/örnek sahte değerlerini muaf tutar)
* `docker-image` — rastgele bir **kanarya** build secret'ı ile imaj derlenir; kanaryanın imaj geçmişinde, imaj ayarlarında ve dosya sisteminde bulunmadığı doğrulanır

## Production Ortamı İçin Dikkat Edilecekler

* Compose secret özelliği güvenli bir **teslim kanalıdır**; kaynağın şifreli ve denetlenebilir olmasını tek başına garanti etmez. Üretimde merkezi secret manager (Vault, Azure Key Vault, AWS Secrets Manager vb.) kullanın.
* Mümkünse kısa ömürlü, otomatik yenilenen kimlik bilgilerini (managed identity, dinamik DB kullanıcıları) tercih edin.
* Her servis yalnızca ihtiyaç duyduğu secret'ı almalı; ortak "her şeye erişen" parola kullanılmamalı.
* Test, geliştirme ve üretim değerleri ayrı tutulmalı; üretim secret'ı geliştirici bilgisayarında bulunmamalı.
* Değeri değil; secret sürümünü, son rotasyon zamanını, eksik yapılandırmayı ve yetkisiz erişim denemelerini loglayın.
* Sağlık kontrolü ve tanılama çıktıları secret içeriği göstermemeli.
* Secret detection (gitleaks, GitHub secret scanning, pre-commit hook) hem commit öncesinde hem CI'da çalışmalı.
* Sızıntı şüphesinde prosedür hazır olmalı: değeri iptal et → yeni değer üret → bağımlı iş yüklerini yeniden başlat → erişim kayıtlarını incele.
* Bu labdaki `/secrets/status`, `/secrets/visible` ve `/rotation/status` uç noktaları öğretim amaçlıdır; üretimde kimlik doğrulama arkasına alın veya kapatın.

## Kullanılan Sürümler

* .NET 8 LTS (`net8.0`) — Key-per-file sağlayıcısı ASP.NET Core paylaşılan çerçevesinde gelir, ek paket gerekmez
* `mcr.microsoft.com/dotnet/sdk:8.0` / `aspnet:8.0`
* Dockerfile söz dizimi `docker/dockerfile:1.7` (BuildKit secret mount)
* xUnit 2.9.2, Microsoft.AspNetCore.TestHost 8.0.22

## Kaynaklar

* [Docker Docs — Manage secrets securely in Docker Compose](https://docs.docker.com/compose/how-tos/use-secrets/)
* [Docker Docs — Build secrets](https://docs.docker.com/build/building/secrets/)
* [Microsoft Learn — Configuration in ASP.NET Core (Key-per-file)](https://learn.microsoft.com/aspnet/core/fundamentals/configuration/#key-per-file-configuration-provider)
* [OWASP Cheat Sheet Series — Secrets Management](https://cheatsheetseries.owasp.org/cheatsheets/Secrets_Management_Cheat_Sheet.html)

## İlgili Makale

### Docker Compose Secrets Yönetimi: 7 Adımda Güvenli .NET Dağıtımı

https://www.mehmet-ozdemir.com.tr/docker-compose-secrets-yonetimi/

İlgili diğer örnek projeler:

* [dotnet-github-actions-cicd](https://github.com/HoLyDreaM/dotnet-github-actions-cicd) — Docker ve GitHub Actions ile .NET CI/CD
* [aspnetcore-production-api-patterns](https://github.com/HoLyDreaM/aspnetcore-production-api-patterns) — üretim odaklı ASP.NET Core API desenleri
* [aspnet-core-kubernetes-healthchecks](https://github.com/HoLyDreaM/aspnet-core-kubernetes-healthchecks) — container sağlık kontrolleri

## Yazar

**Mehmet Özdemir**

Web Sitesi: [https://www.mehmet-ozdemir.com.tr/](https://www.mehmet-ozdemir.com.tr/)

GitHub: [https://github.com/HoLyDreaM/dotnet-docker-compose-secrets-lab](https://github.com/HoLyDreaM/dotnet-docker-compose-secrets-lab)

## Lisans

MIT — bkz. `LICENSE`.
