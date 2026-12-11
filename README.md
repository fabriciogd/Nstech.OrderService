# Nstech.OrderService

API de pedidos em .NET 8, organizada em Clean Architecture.

## Pré-requisitos

- Docker com Docker Compose
- SDK do .NET 8 (apenas para rodar fora do Docker)

## Subir com Docker

```bash
docker compose up --build
```

A API fica em `http://localhost:8080`. Para verificar:

```bash
curl http://localhost:8080/health
```

A resposta esperada é `Healthy`. Para encerrar: `docker compose down`.

## Rodar localmente

```bash
dotnet run --project src/OrderService.Api
```

## Testes

```bash
dotnet test src/OrderService.sln
```

## Decisões de arquitetura

Registradas em [docs/decisions.md](docs/decisions.md).
