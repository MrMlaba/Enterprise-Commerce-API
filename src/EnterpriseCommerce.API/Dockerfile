# Build context is the repository root (see docker-compose.yml) so this stage can reach every
# project's .csproj for a cached restore layer, plus Directory.Build.props / the .slnx.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Project files only, first — `dotnet restore` is cached across rebuilds as long as no
# .csproj/Directory.Build.props changed, even when application source code does.
COPY EnterpriseCommerce.slnx Directory.Build.props ./
COPY src/EnterpriseCommerce.Domain/EnterpriseCommerce.Domain.csproj src/EnterpriseCommerce.Domain/
COPY src/EnterpriseCommerce.Application/EnterpriseCommerce.Application.csproj src/EnterpriseCommerce.Application/
COPY src/EnterpriseCommerce.Infrastructure/EnterpriseCommerce.Infrastructure.csproj src/EnterpriseCommerce.Infrastructure/
COPY src/EnterpriseCommerce.API/EnterpriseCommerce.API.csproj src/EnterpriseCommerce.API/
RUN dotnet restore src/EnterpriseCommerce.API/EnterpriseCommerce.API.csproj

COPY src/ src/
RUN dotnet publish src/EnterpriseCommerce.API/EnterpriseCommerce.API.csproj \
    -c Release -o /app/publish --no-restore

# Runtime stage — just the ASP.NET Core runtime, no SDK/build tools, much smaller than the build stage.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# The base image's built-in non-root user — the container never runs as root.
USER $APP_UID

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "EnterpriseCommerce.API.dll"]
