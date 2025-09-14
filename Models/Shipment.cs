using System;
using System.ComponentModel.DataAnnotations;

namespace SupplyChainSystem.Models
{
    public class Shipment
    {
        [Key]
        public int Id { get; set; } // Primary key

        [Required]
        public string ProductId { get; set; } = string.Empty;

        [Required]
        public int Quantity { get; set; }

        [Required]
        public DateTime ShipmentDate { get; set; }

        [Required]
        public string CreatedByUserId { get; set; } = string.Empty;

        [Required]
        public string Notes { get; set; } = string.Empty;

        public bool IsReceived { get; set; } = false;

        public string? ReceivedByUserId { get; set; }

        public DateTime? ReceivedDate { get; set; }

        [Required]
        public DateTime CreatedDate { get; set; } = DateTime.Now; // Added property
    }
}
