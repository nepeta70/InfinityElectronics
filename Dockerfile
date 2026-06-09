# ── Build ─────────────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/InfinityElectronics.Domain/InfinityElectronics.Domain.csproj           InfinityElectronics.Domain/
COPY src/InfinityElectronics.Infrastructure/InfinityElectronics.Infrastructure.csproj           InfinityElectronics.Infrastructure/
COPY src/InfinityElectronics.ERP.Sync/InfinityElectronics.ERP.Sync.csproj   InfinityElectronics.ERP.Sync/
COPY src/InfinityElectronics.Api/InfinityElectronics.Api.csproj             InfinityElectronics.Api/

RUN dotnet restore InfinityElectronics.Api/InfinityElectronics.Api.csproj

COPY src/ .
RUN dotnet publish InfinityElectronics.Api/InfinityElectronics.Api.csproj \
    -c Release -o /app/publish /p:UseAppHost=false

# ── Runtime ───────────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser
USER appuser

COPY --from=build /app/publish .

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

ENTRYPOINT ["dotnet", "InfinityElectronics.Api.dll"]
