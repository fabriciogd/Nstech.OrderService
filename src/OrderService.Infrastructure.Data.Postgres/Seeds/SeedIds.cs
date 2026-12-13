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

    public static class Products
    {
        public static readonly Guid Notebook = new("b0000000-0000-0000-0000-000000000001");
        public static readonly Guid Monitor = new("b0000000-0000-0000-0000-000000000002");
        public static readonly Guid Keyboard = new("b0000000-0000-0000-0000-000000000003");
        public static readonly Guid Mouse = new("b0000000-0000-0000-0000-000000000004");
        public static readonly Guid Headset = new("b0000000-0000-0000-0000-000000000005");
        public static readonly Guid Webcam = new("b0000000-0000-0000-0000-000000000006");
        public static readonly Guid Dock = new("b0000000-0000-0000-0000-000000000007");
        public static readonly Guid Ssd = new("b0000000-0000-0000-0000-000000000008");
        public static readonly Guid Chair = new("b0000000-0000-0000-0000-000000000009");
        public static readonly Guid Printer = new("b0000000-0000-0000-0000-000000000010");
    }

    public static class Orders
    {
        public static readonly Guid Ana = new("d0000000-0000-0000-0000-000000000001");
        public static readonly Guid Bruno = new("d0000000-0000-0000-0000-000000000002");
        public static readonly Guid Carla = new("d0000000-0000-0000-0000-000000000003");
        public static readonly Guid BrunoConfirmed = new("d0000000-0000-0000-0000-000000000004");
        public static readonly Guid CarlaCanceled = new("d0000000-0000-0000-0000-000000000005");
    }
}
