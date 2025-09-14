using System.Collections.Generic;

namespace SupplyChainSystem.Models.ViewModels
{
    public class DashboardViewModel
    {
        public string UserId { get; set; } = string.Empty;
        public UserRole UserRole { get; set; }

        public List<Shipment> PendingShipments { get; set; } = new();
        public List<Shipment> ReceivedShipments { get; set; } = new();

        public int TotalShipped { get; set; }
        public int TotalReceived { get; set; }
        public int PendingCount { get; set; }
        public int TotalInventory { get; set; }

        public int WarehouseCapacity { get; set; } = 1000; // Default warehouse capacity

        public int AvailableCapacity => WarehouseCapacity - TotalInventory;

        public bool IsNearCapacity => TotalInventory >= WarehouseCapacity * 0.9;
    }
}
