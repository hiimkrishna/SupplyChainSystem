using Microsoft.EntityFrameworkCore;
using SupplyChainSystem.Models;

namespace SupplyChainSystem.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Shipment> Shipments { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Create unique index on ProductId and ShipmentDate to prevent duplicates
            modelBuilder.Entity<Shipment>()
                .HasIndex(s => new { s.ProductId, s.ShipmentDate })
                .IsUnique()
                .HasDatabaseName("IX_Shipment_ProductId_Date");

            // Seed default users
            modelBuilder.Entity<User>().HasData(
                new User { UserId = "FM001", Role = UserRole.FactoryManager, Name = "Factory Manager 1" },
                new User { UserId = "WS001", Role = UserRole.WarehouseStaff, Name = "Warehouse Staff 1" },
                new User { UserId = "FM002", Role = UserRole.FactoryManager, Name = "Factory Manager 2" },
                new User { UserId = "WS002", Role = UserRole.WarehouseStaff, Name = "Warehouse Staff 2" }
            );
        }
    }
}
