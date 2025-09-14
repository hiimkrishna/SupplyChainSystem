namespace SupplyChainSystem.Models
{
    public class User
    {
        public required string UserId { get; set; }
        public required string Name { get; set; }
        public required UserRole Role { get; set; }
    }

    public enum UserRole
    {
        Guest,
        FactoryManager,
        WarehouseStaff
    }
}
