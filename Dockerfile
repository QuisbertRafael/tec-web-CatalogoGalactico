# ETAPA 1: COMPILACION
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY CatalogoGalactico.csproj ./

RUN dotnet restore CatalogoGalactico.csproj

COPY . .

RUN dotnet publish CatalogoGalactico.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# ETAPA 2: EJECUCION
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

COPY --from=build /app/publish .

RUN mkdir -p /app/logs && chown app:app /app/logs

USER app

EXPOSE 8080

ENV ASPNETCORE_HTTP_PORTS=8080

ENTRYPOINT ["dotnet", "CatalogoGalactico.dll"]