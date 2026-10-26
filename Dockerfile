# syntax=docker/dockerfile:1
# Two runnable targets:
#   final    - the API (default)
#   migrator - a self-contained EF Core migration bundle, run once before the API starts
# No configuration is baked in: appsettings*.json are excluded by .dockerignore and every
# setting (connection string, JWT key, Midtrans, R2) comes from environment variables.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Staging
WORKDIR /src
# Project files first so the restore layer is cached until dependencies change
COPY ["src/Ecommerce.Domain/Ecommerce.Domain.csproj", "src/Ecommerce.Domain/"]
COPY ["src/Ecommerce.Common/Ecommerce.Common.csproj", "src/Ecommerce.Common/"]
COPY ["src/Ecommerce.Application/Ecommerce.Application.csproj", "src/Ecommerce.Application/"]
COPY ["src/Ecommerce.Persistence/Ecommerce.Persistence.csproj", "src/Ecommerce.Persistence/"]
COPY ["src/Ecommerce.Bootstrapper/Ecommerce.Bootstrapper.csproj", "src/Ecommerce.Bootstrapper/"]
COPY ["src/Ecommerce.Api/Ecommerce.Api.csproj", "src/Ecommerce.Api/"]
RUN dotnet restore "src/Ecommerce.Api/Ecommerce.Api.csproj"
COPY src/ src/

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "src/Ecommerce.Api/Ecommerce.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish --no-restore /p:UseAppHost=false

FROM build AS bundle
ARG BUILD_CONFIGURATION=Release
ARG EF_VERSION=10.0.13
RUN dotnet tool install --global dotnet-ef --version $EF_VERSION
ENV PATH="$PATH:/root/.dotnet/tools"
# The design-time host runs Program.cs, which requires these; dummy values, never used at runtime
RUN Jwt__key=design-time-only-placeholder-0123456789abcdef \
    ConnectionStrings__DefaultConnection="Host=localhost;Database=design;Username=design;Password=design" \
    dotnet ef migrations bundle \
      --project src/Ecommerce.Persistence/Ecommerce.Persistence.csproj \
      --startup-project src/Ecommerce.Api/Ecommerce.Api.csproj \
      --configuration $BUILD_CONFIGURATION \
      --self-contained -r linux-x64 \
      --output /app/efbundle

FROM mcr.microsoft.com/dotnet/runtime-deps:10.0 AS migrator
WORKDIR /app
COPY --from=bundle /app/efbundle .
USER $APP_UID
# The connection string comes from ConnectionStrings__DefaultConnection
ENTRYPOINT ["./efbundle"]

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=5274
EXPOSE 5274
COPY --from=publish /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "Ecommerce.Api.dll"]
