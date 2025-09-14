using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SupplyChainSystem.Data;
using SupplyChainSystem.Models;
using SupplyChainSystem.Models.ViewModels;
using SupplyChainSystem.Services;

namespace SupplyChainSystem.Controllers
{
    public class ShipmentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly INotificationService _notificationService;

        public ShipmentController(ApplicationDbContext context, INotificationService notificationService)
        {
            _context = context;
            _notificationService = notificationService;
        }

        private bool IsUserLoggedIn(out string? userId, out UserRole userRole)
        {
            userId = HttpContext.Session.GetString("UserId");
            var userRoleString = HttpContext.Session.GetString("UserRole");

            if (!string.IsNullOrEmpty(userRoleString) && Enum.TryParse(userRoleString, out UserRole role))
            {
                userRole = role;
            }
            else
            {
                userRole = UserRole.Guest; // default role
            }

            return !string.IsNullOrEmpty(userId);
        }

        public IActionResult Create()
        {
            if (!IsUserLoggedIn(out var userId, out var userRole) || userRole != UserRole.FactoryManager)
                return RedirectToAction("Index", "Home");

            return View(new ShipmentViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ShipmentViewModel model)
        {
            if (!IsUserLoggedIn(out var userId, out var userRole) || userRole != UserRole.FactoryManager)
                return RedirectToAction("Index", "Home");

            if (!ModelState.IsValid)
                return View(model);

            var existingShipment = await _context.Shipments
                .FirstOrDefaultAsync(s => s.ProductId == model.ProductId &&
                                          s.ShipmentDate.Date == model.ShipmentDate.Date);

            if (existingShipment != null)
            {
                ModelState.AddModelError("", $"A shipment for Product ID '{model.ProductId}' already exists for {model.ShipmentDate:yyyy-MM-dd}");
                return View(model);
            }

            var currentInventory = await _context.Shipments
                .Where(s => s.IsReceived)
                .SumAsync(s => s.Quantity);

            const int warehouseCapacity = 1000;
            if (currentInventory + model.Quantity > warehouseCapacity)
            {
                ModelState.AddModelError("Quantity",
                    $"Adding {model.Quantity} units would exceed warehouse capacity. Available: {warehouseCapacity - currentInventory} units");
                return View(model);
            }

            var shipment = new Shipment
            {
                ProductId = model.ProductId,
                Quantity = model.Quantity,
                ShipmentDate = model.ShipmentDate,
                CreatedByUserId = userId!,
                Notes = model.Notes ?? string.Empty,
                IsReceived = false
            };

            _context.Shipments.Add(shipment);
            await _context.SaveChangesAsync();

            await _notificationService.SendNotificationAsync(userId!,
                $"Shipment created: {model.ProductId} - {model.Quantity} units",
                NotificationType.Success);

            TempData["SuccessMessage"] = "Shipment recorded successfully!";
            return RedirectToAction("Dashboard", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Receive(int shipmentId, string? receivedNotes)
        {
            if (!IsUserLoggedIn(out var userId, out var userRole) || userRole != UserRole.WarehouseStaff)
                return Json(new { success = false, message = "Unauthorized access" });

            var shipment = await _context.Shipments.FindAsync(shipmentId);
            if (shipment == null) return Json(new { success = false, message = "Shipment not found" });
            if (shipment.IsReceived) return Json(new { success = false, message = "Shipment already received" });

            var currentInventory = await _context.Shipments
                .Where(s => s.IsReceived)
                .SumAsync(s => s.Quantity);

            const int warehouseCapacity = 1000;
            if (currentInventory + shipment.Quantity > warehouseCapacity)
                return Json(new { success = false, message = $"Receiving would exceed warehouse capacity. Available: {warehouseCapacity - currentInventory} units" });

            shipment.IsReceived = true;
            shipment.ReceivedDate = DateTime.Now;
            shipment.ReceivedByUserId = userId!;
            if (!string.IsNullOrEmpty(receivedNotes))
                shipment.Notes += $" | Received: {receivedNotes}";

            await _context.SaveChangesAsync();

            await _notificationService.SendNotificationAsync(userId!,
                $"Shipment received: {shipment.ProductId} - {shipment.Quantity} units",
                NotificationType.Success);

            var newInventory = currentInventory + shipment.Quantity;
            if (newInventory >= warehouseCapacity * 0.9)
                await _notificationService.SendCapacityAlertAsync(newInventory, warehouseCapacity);

            return Json(new { success = true, message = "Shipment received successfully!" });
        }

        public async Task<IActionResult> Details(int id)
        {
            if (!IsUserLoggedIn(out var userId, out _))
                return RedirectToAction("Index", "Home");

            var shipment = await _context.Shipments.FindAsync(id);
            if (shipment == null) return NotFound();

            return View(shipment);
        }

        public async Task<IActionResult> Reports()
        {
            if (!IsUserLoggedIn(out var userId, out var userRole) || userRole != UserRole.WarehouseStaff)
                return RedirectToAction("Index", "Home");

            var shipments = await _context.Shipments
                .OrderByDescending(s => s.ShipmentDate)
                .ToListAsync();

            var viewModel = new DashboardViewModel
            {
                UserId = userId!,
                UserRole = userRole,
                PendingShipments = shipments.Where(s => !s.IsReceived).ToList(),
                ReceivedShipments = shipments.Where(s => s.IsReceived).ToList(),
                TotalShipped = shipments.Sum(s => s.Quantity),
                TotalReceived = shipments.Where(s => s.IsReceived).Sum(s => s.Quantity),
                PendingCount = shipments.Count(s => !s.IsReceived),
                TotalInventory = shipments.Where(s => s.IsReceived).Sum(s => s.Quantity)
            };

            return View(viewModel);
        }
    }
}
