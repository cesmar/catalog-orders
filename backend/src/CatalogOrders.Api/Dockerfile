# Contexto de build: la carpeta backend/ (ver docker-compose.yml).
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Primero los archivos de proyecto: la restauración queda en caché mientras no cambien.
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/CatalogOrders.Contracts/CatalogOrders.Contracts.csproj src/CatalogOrders.Contracts/
COPY src/CatalogOrders.Domain/CatalogOrders.Domain.csproj src/CatalogOrders.Domain/
COPY src/CatalogOrders.Application/CatalogOrders.Application.csproj src/CatalogOrders.Application/
COPY src/CatalogOrders.Infrastructure/CatalogOrders.Infrastructure.csproj src/CatalogOrders.Infrastructure/
COPY src/CatalogOrders.Api/CatalogOrders.Api.csproj src/CatalogOrders.Api/
RUN dotnet restore src/CatalogOrders.Api/CatalogOrders.Api.csproj

COPY src/ src/
RUN dotnet publish src/CatalogOrders.Api/CatalogOrders.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
# curl: health checks de Compose y diagnóstico entre contenedores.
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app/publish .
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "CatalogOrders.Api.dll"]
