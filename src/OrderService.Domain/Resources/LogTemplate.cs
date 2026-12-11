namespace OrderService.Domain.Resources;

public static class LogTemplate
{
    public const string StartHandler = "[Iniciando] handler: {handler}.";
    public const string EndHandler = "[Finalizando] handler: {handler}. | {message}";
    public const string TraceHandler = "[Executando] -> {message} | commandHandler: {handler}, method: {method}.";
    public const string ErrorHandler = "[Finalizando] handler: {handler}. | [Error] : {message}";

    public const string StartService = "[Iniciando] service: {service}.";
    public const string EndService = "[Finalizando] service: {service}. | {message}";
    public const string ErrorService = "[Finalizando] service: {service}. | [Error] : {message}";

    public const string StartRepository = "[Iniciando] repository: {repository}.";
    public const string EndRepository = "[Finalizando] repository: {repository}. | {message}";
    public const string ErrorRepository = "[Finalizando] repository: {repository}. | [Error] : {message}";
}
