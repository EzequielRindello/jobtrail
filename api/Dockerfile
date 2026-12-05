# Image of the API for the deploy on Render (see docs/deployment.md). The build context is the api/ folder.

# ---------- Build ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore in its own layer first, so a code change does not download the packages again.
COPY global.json nuget.config ./
COPY JobTrail.Api/JobTrail.Api.csproj JobTrail.Api/
RUN dotnet restore JobTrail.Api/JobTrail.Api.csproj

COPY JobTrail.Api/ JobTrail.Api/
RUN dotnet publish JobTrail.Api/JobTrail.Api.csproj --configuration Release --no-restore --output /app

# ---------- Run ----------
# The runtime image has no SDK, so it is much smaller. ASPNETCORE_ENVIRONMENT is Production by default.
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .

# The base image listens on port 8080 (ASPNETCORE_HTTP_PORTS) and has a non-root "app" user.
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "JobTrail.Api.dll"]
