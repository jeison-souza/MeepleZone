# --- Étape de build ---
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY . .
WORKDIR "/src/Site/Site"

# --- Étape de publication (restaure, compile et publie en une seule passe) ---
FROM build AS publish
# Numéro de version et commit, fournis par le pipeline et inscrits dans l'assembly (« dev » hors pipeline)
ARG VERSION_NUMERO=dev
ARG VERSION_COMMIT=
# Linux x64 : seuls les binaires natifs de cette plateforme (traitement des images) entrent dans l'image. La
# restauration se fait avec la publication : « dotnet restore -r » demanderait aussi un moteur d'exécution Linux pour le
# projet WebAssembly, et il n'en existe pas
RUN dotnet publish "MeepleZone.Site.csproj" -c Release -r linux-x64 --self-contained false -o /app/publish /p:UseAppHost=false \
    /p:InformationalVersion="${VERSION_NUMERO}${VERSION_COMMIT:++$VERSION_COMMIT}"

# --- Étape finale / exécution ---
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080

COPY --from=publish /app/publish .

# Exécuter sans les droits root (utilisateur "app" fourni par l'image)
USER $APP_UID
ENTRYPOINT ["dotnet", "MeepleZone.Site.dll"]
