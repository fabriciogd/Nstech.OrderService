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

## Banco de dados

O compose sobe um PostgreSQL em `localhost:5432` (banco e usuário `order_service`, senha de desenvolvimento `order_service_dev`). As migrations são aplicadas na inicialização da API, e os clientes de demonstração (Ana Souza, Bruno Lima e Carla Mendes) são inseridos sem duplicar, assim como um catálogo de 10 produtos em BRL (um deles inativo), cada um com seu estoque (um produto sem saldo e um com saldo baixo, para testar as regras de estoque).

Usuários de demonstração (apenas para desenvolvimento):

| Usuário | Senha | Papel |
|---------|-------|-------|
| `admin` | `Admin@123` | Admin |
| `ana` | `Ana@123` | Customer |
| `bruno` | `Bruno@123` | Customer |
| `carla` | `Carla@123` | Customer |

## Login

```bash
curl -X POST http://localhost:8080/v1/auth/token   -H "Content-Type: application/json"   -d '{"username":"ana","password":"Ana@123"}'
```

A resposta traz `accessToken`, `tokenType` e `expiresAt`. Credenciais inválidas respondem 401, e campos ausentes, 400. A documentação interativa fica em `http://localhost:8080/swagger`.

A chave de assinatura vem de `Jwt__Key` (mínimo de 32 caracteres). O compose e o ambiente Development usam uma chave apenas para desenvolvimento; nos demais ambientes a API não sobe sem ela.

## Autenticação

Todas as rotas exigem o token no cabeçalho `Authorization: Bearer <accessToken>`, exceto o login, `/health` e o Swagger. No Swagger, use o botão **Authorize**. Sem token, ou com token inválido ou expirado, a resposta é 401.

O login aceita 10 requisições por minuto por endereço IP; acima disso responde 429 com o cabeçalho `Retry-After`. Os valores ficam em `RateLimiting`. Para limitar outro endpoint, anote-o com `[EnableRateLimiting(RateLimitingExtensions.PerIpPolicy)]`; cada endpoint tem o próprio contador.

## Produtos

Com o `accessToken` do login:

```bash
curl "http://localhost:8080/v1/products?page=1&pageSize=20" -H "Authorization: Bearer <accessToken>"
curl http://localhost:8080/v1/products/b0000000-0000-0000-0000-000000000001 -H "Authorization: Bearer <accessToken>"
```

A listagem é ordenada por nome e devolve `items`, `page`, `pageSize`, `totalCount` e `totalPages`. `page` começa em 1 e `pageSize` vai de 1 a 100 (padrão 20); fora disso a resposta é 400. Produtos inativos também aparecem, com `isActive: false`. Um id inexistente responde 404.

### Cache

A listagem é cacheada por 10 minutos, por página; a busca por id vai sempre ao banco. Mudanças no catálogo feitas direto no banco podem levar esse tempo para aparecer na listagem.

Com `Cache__ConnectionString` preenchida (no compose, `redis:6379`) o cache fica no Redis; vazia, fica na memória da API. Se o Redis cair, a listagem continua respondendo a partir do banco e `/health` responde `Degraded`.

## Pedidos

`POST /v1/orders` cria um pedido em estado `Placed` e responde 201 com o cabeçalho `Location` (`/v1/orders/{id}`).

```bash
curl -X POST http://localhost:8080/v1/orders -H "Authorization: Bearer <accessToken>" -H "Content-Type: application/json"   -d '{"items":[{"productId":"b0000000-0000-0000-0000-000000000003","quantity":2}]}'
```

- O cliente do pedido vem do token (`customer_id`). Um administrador não tem cliente e precisa informar `customerId` no corpo; um cliente que o informe é ignorado.
- Itens do mesmo produto são somados. O preço do produto é gravado no item (retrato do momento da compra).
- 400: corpo inválido (sem itens, quantidade menor que 1, mais de 100 itens, administrador sem `customerId`). 404: produto ou cliente inexistente. 409: produto inativo ou estoque insuficiente.
- O estoque é apenas validado: a baixa acontece na confirmação do pedido.

### Confirmar pedido

`POST /v1/orders/{id}/confirm` confirma o pedido (`Placed` → `Confirmed`) e baixa o estoque de cada item, tudo numa única gravação: se algum item não tiver saldo, nada muda.

```bash
curl -X POST http://localhost:8080/v1/orders/<id>/confirm -H "Authorization: Bearer <accessToken>"
```

- Responde 200 com o pedido. Confirmar de novo um pedido já `Confirmed` também responde 200 e não baixa o estoque outra vez.
- 404: pedido inexistente ou de outro cliente (um administrador confirma o de qualquer cliente). 409: pedido cancelado ou estoque insuficiente no momento da confirmação.

### Cancelar pedido

`POST /v1/orders/{id}/cancel` cancela o pedido. Se ele estava `Confirmed`, o estoque dos itens é devolvido na mesma gravação; se estava `Placed`, o estoque não muda.

```bash
curl -X POST http://localhost:8080/v1/orders/<id>/cancel -H "Authorization: Bearer <accessToken>"
```

- Responde 200 com o pedido. Cancelar de novo um pedido já `Canceled` também responde 200 e não devolve o estoque outra vez. Depois de cancelado, o pedido não pode ser confirmado (409).
- 404: pedido inexistente ou de outro cliente (um administrador cancela o de qualquer cliente).

### Consultar pedidos

- `GET /v1/orders/{id}` devolve o pedido com seus itens (preço de cada item é o do momento da compra).
- `GET /v1/orders` lista do mais recente ao mais antigo, com `items` (sem as linhas, só `itemCount`), `page`, `pageSize`, `totalCount` e `totalPages`. Filtros opcionais: `customerId`, `status` (`Placed`, `Confirmed`, `Canceled`), `from` e `to` (data de criação, inclusive, ISO 8601). `page` começa em 1 e `pageSize` vai de 1 a 100 (padrão 20).
- Um cliente só enxerga os próprios pedidos: na listagem o filtro `customerId` é ignorado, e pedido de outro cliente responde 404 (igual a um inexistente). Um administrador vê e filtra todos.
- 400: `page`/`pageSize` fora do limite, `status` desconhecido ou `to` anterior a `from`.

```bash
curl "http://localhost:8080/v1/orders?status=Placed&from=2026-12-01T00:00:00Z" -H "Authorization: Bearer <accessToken>"
```

Com o seed há um pedido `Placed` para cada cliente (ids `d0000000-0000-0000-0000-00000000000{1,2,3}`).

## Migrations

Para criar uma migration, a partir da pasta `src/`:

```bash
dotnet tool restore
dotnet ef migrations add <Nome> --project OrderService.Infrastructure.Data.Postgres --output-dir Migrations
```

Para produção, gere um script com `dotnet ef migrations script --idempotent --project OrderService.Infrastructure.Data.Postgres` e use `Database__ApplyMigrationsOnStartup=false`.

## Logs

Com o compose no ar, o Seq fica em `http://localhost:8081`. Exemplos de filtros:

```
@Level = 'Error'
StatusCode >= 400
```

## Rodar localmente

```bash
docker compose up -d postgres
dotnet run --project src/OrderService.Api
```

Para enviar os logs ao Seq fora do compose, suba-o com `docker compose up -d seq`.

## Testes

```bash
dotnet test src/OrderService.sln
```

Os testes de integração precisam do Docker em execução. Para rodar sem eles: `dotnet test src/OrderService.sln --filter "Category!=Integration"`.

## Postman

Importe [postman/OrderService.postman_collection.json](postman/OrderService.postman_collection.json) e, com o compose no ar, rode a collection inteira no Collection Runner. Pela linha de comando:

```bash
npx newman run postman/OrderService.postman_collection.json
```

A execução esgota o limite do login, então aguarde 1 minuto antes de repetir.

## Decisões de arquitetura

Registradas em [docs/decisions.md](docs/decisions.md).
