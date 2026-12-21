FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props ./
COPY src/ src/
COPY tools/Apocrifo.Tools.Cli/ tools/Apocrifo.Tools.Cli/

RUN dotnet restore src/1.Presentation/Apocrifo.Presentation.WebApi/Apocrifo.Presentation.WebApi.csproj
RUN dotnet restore tools/Apocrifo.Tools.Cli/Apocrifo.Tools.Cli.csproj
RUN dotnet publish src/1.Presentation/Apocrifo.Presentation.WebApi/Apocrifo.Presentation.WebApi.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore \
    /p:UseAppHost=false
RUN dotnet run --project tools/Apocrifo.Tools.Cli/Apocrifo.Tools.Cli.csproj \
    --configuration Release \
    --no-restore \
    -- download-model /app/models

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
RUN apt-get update \
    && apt-get install -y --no-install-recommends libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app

COPY --from=build /app/publish .
COPY --from=build /app/models /app/models
COPY content/ ./content/
ENV ASPNETCORE_HTTP_PORTS=8080
ENV Embeddings__ModelPath=/app/models/embeddinggemma-2
EXPOSE 8080
USER app

ENTRYPOINT ["dotnet", "Apocrifo.Presentation.WebApi.dll"]
