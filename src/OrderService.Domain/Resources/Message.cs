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

    // Autenticação
    public const string PasswordRequired = "A senha não foi informada.";
    public const string PasswordTooLong = "A senha deve ter no máximo {0} caracteres.";
    public const string InvalidCredentials = "Usuário ou senha inválidos.";
    public const string LoginFailed = "Falha de login para o usuário {0}.";
    public const string TokenIssued = "Token emitido para o usuário {0}.";
    public const string TooManyRequests = "Muitas requisições. Aguarde e tente novamente.";

    // Requests
    public const string RequestCompleted = "Concluído em {0} ms.";

    // Banco de dados
    public const string MigrationsApplied = "Migrations aplicadas: {0}.";
    public const string SeedCompleted = "Seed concluído.";
}
