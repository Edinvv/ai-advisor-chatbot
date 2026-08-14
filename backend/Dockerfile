# ── Stage 1: build ────────────────────────────────────────────────────────────
# The SDK image has the compiler and build tools. It's large (~900MB) but we
# only use it to produce the published output — it never ships.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

# Copy project files first, then restore.
# Docker caches each layer. Restoring dependencies in a separate layer means
# a code-only change won't re-download NuGet packages — only a csproj change will.
COPY src/AiAdvisor.Domain/AiAdvisor.Domain.csproj             src/AiAdvisor.Domain/
COPY src/AiAdvisor.Application/AiAdvisor.Application.csproj   src/AiAdvisor.Application/
COPY src/AiAdvisor.Infrastructure/AiAdvisor.Infrastructure.csproj src/AiAdvisor.Infrastructure/
COPY src/AiAdvisor.Api/AiAdvisor.Api.csproj                   src/AiAdvisor.Api/
COPY tests/AiAdvisor.Tests/AiAdvisor.Tests.csproj             tests/AiAdvisor.Tests/
COPY AiAdvisor.slnx ./

RUN dotnet restore

# Now copy all source code and publish in Release mode.
# --no-restore skips the restore step since we already did it above.
COPY . .
RUN dotnet publish src/AiAdvisor.Api/AiAdvisor.Api.csproj \
    -c Release \
    --no-restore \
    -o /app/publish

# ── Stage 2: runtime ──────────────────────────────────────────────────────────
# The runtime image is small (~200MB) — it can run .NET apps but cannot compile.
# We copy only the published output from stage 1. The SDK never ships.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

WORKDIR /app

# Create a directory for the SQLite database file.
# This path is mounted as a Docker volume so data persists between restarts.
RUN mkdir -p /app/data

COPY --from=build /app/publish .

# ASP.NET Core listens on port 8080 inside the container by default.
EXPOSE 8080

# Tell ASP.NET Core to store the SQLite file in the /app/data volume mount.
ENV ConnectionStrings__Default="Data Source=/app/data/advisor.db"

ENTRYPOINT ["dotnet", "AiAdvisor.Api.dll"]
