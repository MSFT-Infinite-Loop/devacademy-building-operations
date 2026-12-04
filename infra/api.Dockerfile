# syntax=docker/dockerfile:1
# Build context is the repository root: podman compose up --build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/api/InfiniteLoop.Api/InfiniteLoop.Api.csproj src/api/InfiniteLoop.Api/
RUN dotnet restore src/api/InfiniteLoop.Api/InfiniteLoop.Api.csproj
COPY src/api/ src/api/
RUN dotnet publish src/api/InfiniteLoop.Api/InfiniteLoop.Api.csproj \
    --configuration Release --no-restore --output /app \
    -p:OpenApiGenerateDocuments=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "InfiniteLoop.Api.dll"]
