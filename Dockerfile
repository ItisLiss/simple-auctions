# Steg 1: bygg API:et med .NET SDK
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish src/SimpleAuctions/SimpleAuctions.csproj -c Release -o /app

# Steg 2: kör API:et med den mindre runtime-imagen
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "SimpleAuctions.dll"]