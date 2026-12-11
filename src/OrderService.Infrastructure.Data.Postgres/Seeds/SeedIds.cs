namespace OrderService.Infrastructure.Data.Postgres.Seeds;

/// <summary>Identificadores fixos dos dados de demonstração.</summary>
public static class SeedIds
{
    public static class Customers
    {
        public static readonly Guid Ana = new("c0000000-0000-0000-0000-000000000001");
        public static readonly Guid Bruno = new("c0000000-0000-0000-0000-000000000002");
        public static readonly Guid Carla = new("c0000000-0000-0000-0000-000000000003");
    }

    public static class Users
    {
        public static readonly Guid Admin = new("a0000000-0000-0000-0000-000000000001");
        public static readonly Guid Ana = new("a0000000-0000-0000-0000-000000000002");
        public static readonly Guid Bruno = new("a0000000-0000-0000-0000-000000000003");
        public static readonly Guid Carla = new("a0000000-0000-0000-0000-000000000004");
    }
}
