# Build multi-étapes : le SDK compile et publie, l'image finale ne contient que le runtime ASP.NET Core.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props ./
COPY src ./src
RUN dotnet restore src/AssetFlow.Api/AssetFlow.Api.csproj \
 && dotnet publish src/AssetFlow.Api/AssetFlow.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true

COPY --from=build /app/publish ./

# L'image officielle fournit l'utilisateur non-root « app ».
USER app
EXPOSE 8080

ENTRYPOINT ["dotnet", "AssetFlow.Api.dll"]
