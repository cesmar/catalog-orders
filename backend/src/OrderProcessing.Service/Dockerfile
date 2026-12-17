# Contexto de build: la carpeta backend/ (ver docker-compose.yml).
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Solo referencia a Contracts: el servicio interno no ve el resto de la solución.
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/CatalogOrders.Contracts/CatalogOrders.Contracts.csproj src/CatalogOrders.Contracts/
COPY src/OrderProcessing.Service/OrderProcessing.Service.csproj src/OrderProcessing.Service/
RUN dotnet restore src/OrderProcessing.Service/OrderProcessing.Service.csproj

COPY src/ src/
RUN dotnet publish src/OrderProcessing.Service/OrderProcessing.Service.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
# curl: health checks de Compose y diagnóstico entre contenedores.
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app/publish .
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "OrderProcessing.Service.dll"]
