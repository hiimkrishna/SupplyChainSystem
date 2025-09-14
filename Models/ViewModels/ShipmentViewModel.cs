using System;
using System.ComponentModel.DataAnnotations;

namespace SupplyChainSystem.Models.ViewModels
{
    public class ShipmentViewModel
    {
        [Required]
        public string ProductId { get; set; } = string.Empty;

        [Required]
        public int Quantity { get; set; }

        public string? Notes { get; set; }

        [Required]
        public DateTime ShipmentDate { get; set; } = DateTime.Now;
    }
}
