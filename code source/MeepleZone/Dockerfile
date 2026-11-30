# --- Étape de build ---
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copier le code et restaurer les dépendances. Aucune plateforme n'est précisée : elle s'appliquerait aussi au
# projet WebAssembly, pour lequel il n'existe pas de moteur d'exécution Linux
COPY . .
RUN dotnet restore "Site/Site/MeepleZone.Site.csproj"
WORKDIR "/src/Site/Site"

# --- Étape de publication (compile et publie en une seule passe) ---
FROM build AS publish
# Numéro de version et commit, fournis par le pipeline et inscrits dans l'assembly (« dev » hors pipeline)
ARG VERSION_NUMERO=dev
ARG VERSION_COMMIT=
RUN dotnet publish "MeepleZone.Site.csproj" -c Release -o /app/publish --no-restore /p:UseAppHost=false \
    /p:InformationalVersion="${VERSION_NUMERO}${VERSION_COMMIT:++$VERSION_COMMIT}"
# Des binaires natifs (traitement des images), seuls ceux de Linux x64 servent dans l'image
RUN find /app/publish/runtimes -mindepth 1 -maxdepth 1 ! -name linux-x64 ! -name unix -exec rm -rf {} +

# --- Étape finale / exécution ---
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080

COPY --from=publish /app/publish .

# Exécuter sans les droits root (utilisateur "app" fourni par l'image)
USER $APP_UID
ENTRYPOINT ["dotnet", "MeepleZone.Site.dll"]
