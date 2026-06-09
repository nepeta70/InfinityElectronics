# ── Stage 1: Build & Publish everything in one place ──────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build-env
WORKDIR /src

# Copy project definition maps from their real locations
COPY src/InfinityElectronics.Domain/InfinityElectronics.Domain.csproj                 InfinityElectronics.Domain/
COPY src/InfinityElectronics.Infrastructure/InfinityElectronics.Infrastructure.csproj InfinityElectronics.Infrastructure/
COPY src/InfinityElectronics.ERP.Sync/InfinityElectronics.ERP.Sync.csproj             InfinityElectronics.ERP.Sync/
COPY src/InfinityElectronics.Api/InfinityElectronics.Api.csproj                       InfinityElectronics.Api/

# Restore dependencies
RUN dotnet restore InfinityElectronics.Api/InfinityElectronics.Api.csproj

# Copy the actual source code tree
COPY src/ ./src/

# Publish optimized binaries directly to /app/out
RUN dotnet publish src/InfinityElectronics.Api/InfinityElectronics.Api.csproj \
    -c Release \
    -o /app/out \
    /p:UseAppHost=false

# ── Stage 2: Clean Runtime ───────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Use Microsoft's built-in non-root user (no RUN commands needed)
USER app

# Copy straight from the /app/out directory in Stage 1
COPY --from=build-env /app/out .

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

ENTRYPOINT ["dotnet", "InfinityElectronics.Api.dll"]