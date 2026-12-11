namespace OrderService.Domain.Resources;

public static class Message
{
    // Clientes
    public const string CustomerIdRequired = "O identificador do cliente não foi informado.";
    public const string CustomerNameRequired = "O nome do cliente não foi informado.";
    public const string CustomerNameTooLong = "O nome do cliente deve ter no máximo {0} caracteres.";
    public const string CustomerEmailInvalid = "O e-mail do cliente é inválido.";

    // Usuários
    public const string UserIdRequired = "O identificador do usuário não foi informado.";
    public const string UsernameRequired = "O usuário não foi informado.";
    public const string UsernameTooLong = "O usuário deve ter no máximo {0} caracteres.";
    public const string PasswordHashRequired = "O hash da senha não foi informado.";
    public const string PasswordHashTooLong = "O hash da senha deve ter no máximo {0} caracteres.";
    public const string UserCustomerRequired = "O cliente do usuário não foi informado.";

    // Produtos
    public const string ProductIdRequired = "O identificador do produto não foi informado.";
    public const string ProductSkuRequired = "O SKU do produto não foi informado.";
    public const string ProductSkuTooLong = "O SKU do produto deve ter no máximo {0} caracteres.";
    public const string ProductNameRequired = "O nome do produto não foi informado.";
    public const string ProductNameTooLong = "O nome do produto deve ter no máximo {0} caracteres.";
    public const string ProductPriceInvalid = "O preço do produto deve ser maior que zero.";
    public const string ProductNotFound = "Produto {0} não encontrado.";

    // Estoque
    public const string StockQuantityNegative = "A quantidade em estoque não pode ser negativa.";
    public const string StockQuantityOverflow = "A quantidade em estoque excede o limite permitido.";
    public const string InvalidQuantity = "A quantidade deve ser maior que zero.";
    public const string InsufficientStock = "Estoque insuficiente para o produto {0}: solicitado {1}, disponível {2}.";

    // Paginação
    public const string InvalidPage = "A página deve ser maior ou igual a 1.";
    public const string InvalidPageSize = "O tamanho da página deve estar entre 1 e {0}.";

    // Valores monetários
    public const string CurrencyInvalid = "A moeda deve ser um código de 3 letras (ISO 4217).";
    public const string MoneyNegative = "O valor não pode ser negativo.";
    public const string MoneyTooManyDecimals = "O valor deve ter no máximo {0} casas decimais.";

    // Autenticação
    public const string PasswordRequired = "A senha não foi informada.";
    public const string PasswordTooLong = "A senha deve ter no máximo {0} caracteres.";
    public const string InvalidCredentials = "Usuário ou senha inválidos.";
    public const string LoginFailed = "Falha de login para o usuário {0}.";
    public const string TokenIssued = "Token emitido para o usuário {0}.";
    public const string TooManyRequests = "Muitas requisições. Aguarde e tente novamente.";

    // Requests
    public const string RequestCompleted = "Concluído em {0} ms.";

    // Cache
    public const string CacheHit = "Registro {0} recuperado do cache.";
    public const string CacheStored = "Registro {0} adicionado ao cache.";
    public const string CacheReadFailed = "Cache indisponível para {0}, consultando o banco de dados.";
    public const string CacheWriteFailed = "Cache indisponível para {0}, registro não gravado.";

    // Banco de dados
    public const string MigrationsApplied = "Migrations aplicadas: {0}.";
    public const string SeedCompleted = "Seed concluído.";
}
