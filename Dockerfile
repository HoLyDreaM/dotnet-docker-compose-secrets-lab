# syntax=docker/dockerfile:1.7

# ---------------------------------------------------------------------------
# Build aşaması
# Adım 6: build-time secret (ör. özel NuGet feed belirteci) BuildKit secret mount ile
# yalnızca ilgili RUN adımı süresince bağlanır. ARG/ENV ile secret TAŞINMAZ;
# PRIVATE_FEED_URL gizli değildir, yalnızca adrestir.
# ---------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

ARG PRIVATE_FEED_URL=""

COPY global.json ./
COPY src/SecretsLab.Api/SecretsLab.Api.csproj src/SecretsLab.Api/

RUN --mount=type=secret,id=nuget_token,required=false \
    set -eu; \
    if [ -n "$PRIVATE_FEED_URL" ] && [ -s /run/secrets/nuget_token ]; then \
      echo "Özel feed belirteci bu RUN adımına bağlandı (değer yazdırılmaz)."; \
      dotnet nuget add source "$PRIVATE_FEED_URL" --name private; \
      NuGetPackageSourceCredentials_private="Username=build;Password=$(cat /run/secrets/nuget_token)"; \
      export NuGetPackageSourceCredentials_private; \
    else \
      echo "Özel feed kullanılmıyor; yalnızca nuget.org ile restore."; \
    fi; \
    dotnet restore src/SecretsLab.Api/SecretsLab.Api.csproj

COPY src/SecretsLab.Api/ src/SecretsLab.Api/
RUN dotnet publish src/SecretsLab.Api/SecretsLab.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---------------------------------------------------------------------------
# Runtime aşaması
# İmaja hiçbir secret, appsettings parolası veya ENV ile gizli değer girmez.
# Runtime secret'ları container başlatılırken /run/secrets altına dosya olarak bağlanır.
# ---------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_USE_POLLING_FILE_WATCHER=true

EXPOSE 8080
COPY --from=build /app/publish .

USER $APP_UID
ENTRYPOINT ["dotnet", "SecretsLab.Api.dll"]
