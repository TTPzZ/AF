# Build stage
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Restore dependencies using project files first for Docker layer caching
COPY src/Shared/AF.Shared/AF.Shared.csproj src/Shared/AF.Shared/
COPY src/Backend/AF.Backend/AF.Backend.csproj src/Backend/AF.Backend/
RUN dotnet restore src/Backend/AF.Backend/AF.Backend.csproj

# Copy full source and publish
COPY src/Shared/AF.Shared/ src/Shared/AF.Shared/
COPY src/Backend/AF.Backend/ src/Backend/AF.Backend/
RUN dotnet publish src/Backend/AF.Backend/AF.Backend.csproj -c Release -o /app/publish --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

# Install curl for container healthcheck (/health)
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

ENTRYPOINT ["dotnet", "AF.Backend.dll"]
