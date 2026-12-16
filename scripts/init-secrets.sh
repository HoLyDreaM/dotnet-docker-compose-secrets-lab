#!/usr/bin/env sh
# Yerel geliştirme için rastgele, gerçek olmayan secret dosyaları üretir.
# Kullanım: ./scripts/init-secrets.sh [--force]
# Üretilen değerler ekrana yazdırılmaz; dosyalar .gitignore ile repodan dışarıda tutulur.
set -eu

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
SECRETS_DIR="$ROOT/secrets"
FORCE="${1:-}"

umask 077
mkdir -p "$SECRETS_DIR"
# Klasör 0700: host üzerindeki diğer kullanıcılar içeri giremez.
chmod 700 "$SECRETS_DIR"

rand() {
  # base64url, dolgu yok
  head -c "${1:-32}" /dev/urandom | base64 | tr -d '\n=' | tr '+/' '-_'
}

write_secret() {
  path="$1"; value="$2"
  if [ -f "$path" ] && [ "$FORCE" != "--force" ]; then
    echo "Atlandı (zaten var): $(basename "$path")"
    return
  fi
  printf '%s' "$value" > "$path"
  # Dosya 0644: Compose (swarm dışı) secret'ı bind mount ile bağlar ve uid/gid/mode
  # ayarlarını uygulamaz. Container içindeki root olmayan kullanıcının (APP_UID) okuyabilmesi
  # için dosya okunabilir olmalı; host tarafında koruma 0700 klasör izniyle sağlanır.
  chmod 644 "$path"
  echo "Oluşturuldu: $(basename "$path")"
}

write_secret "$SECRETS_DIR/db_connection.txt" \
  "Server=db.internal;Database=SecretsLab;User Id=secrets_lab_app;Password=$(rand 24);TrustServerCertificate=True"
write_secret "$SECRETS_DIR/payment_api_key.txt" "pk_lab_$(rand 32)"

if [ ! -f "$SECRETS_DIR/nuget_token.txt" ]; then
  : > "$SECRETS_DIR/nuget_token.txt"
  chmod 644 "$SECRETS_DIR/nuget_token.txt"
  echo "Oluşturuldu: nuget_token.txt (boş)"
fi

if [ ! -f "$ROOT/.env" ] || [ "$FORCE" = "--force" ]; then
  printf 'TELEMETRY_TOKEN=tt_lab_%s\nPRIVATE_FEED_URL=\n' "$(rand 32)" > "$ROOT/.env"
  chmod 600 "$ROOT/.env"
  echo "Oluşturuldu: .env"
else
  echo "Atlandı (zaten var): .env"
fi

echo
echo "Secret dosyaları hazır. Değerler yazdırılmadı."
