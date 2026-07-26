FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY CivicReel.API/CivicReel.API.csproj CivicReel.API/
RUN dotnet restore CivicReel.API/CivicReel.API.csproj

COPY CivicReel.API/ CivicReel.API/
RUN dotnet publish CivicReel.API/CivicReel.API.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

EXPOSE 5289
ENTRYPOINT ["dotnet", "CivicReel.API.dll"]
