# Stage 0 (prepare image base)
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base

# Stage 1 (copy && restore layers from app)
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY OrderService.sln ./
COPY OrderService.Api/OrderService.Api.csproj OrderService.Api/
COPY OrderService.Application/OrderService.Application.csproj OrderService.Application/
COPY OrderService.Application.Tests/OrderService.Application.Tests.csproj OrderService.Application.Tests/
COPY OrderService.Domain/OrderService.Domain.csproj OrderService.Domain/
COPY OrderService.Domain.Tests/OrderService.Domain.Tests.csproj OrderService.Domain.Tests/
COPY OrderService.Infrastructure.Caching/OrderService.Infrastructure.Caching.csproj OrderService.Infrastructure.Caching/
COPY OrderService.Infrastructure.Data.Postgres/OrderService.Infrastructure.Data.Postgres.csproj OrderService.Infrastructure.Data.Postgres/
COPY OrderService.Infrastructure.Data.Queries/OrderService.Infrastructure.Data.Queries.csproj OrderService.Infrastructure.Data.Queries/
COPY OrderService.Infrastructure.Security/OrderService.Infrastructure.Security.csproj OrderService.Infrastructure.Security/
COPY OrderService.ArchitectureTests/OrderService.ArchitectureTests.csproj OrderService.ArchitectureTests/
COPY OrderService.IntegrationTests/OrderService.IntegrationTests.csproj OrderService.IntegrationTests/
RUN dotnet restore OrderService.sln

COPY . .

# Stage 3 (build app)
WORKDIR /src/OrderService.Api
RUN dotnet build --configuration Release --nologo --no-restore

# Stage 4 (publish release version)
FROM build AS publish
WORKDIR /src/OrderService.Api
RUN dotnet publish --configuration Release --nologo --no-build -o /app/publish /p:UseAppHost=false

# Stage 5 (generate final image)
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "OrderService.Api.dll"]
