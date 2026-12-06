FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props ./
COPY src/ src/

RUN dotnet restore src/1.Presentation/Apocrifo.Presentation.WebApp/Apocrifo.Presentation.WebApp.csproj
RUN dotnet publish src/1.Presentation/Apocrifo.Presentation.WebApp/Apocrifo.Presentation.WebApp.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER app

ENTRYPOINT ["dotnet", "Apocrifo.Presentation.WebApp.dll"]
