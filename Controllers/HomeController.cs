using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SupplyChainSystem.Data;
using SupplyChainSystem.Models;
using SupplyChainSystem.Models.ViewModels;

namespace SupplyChainSystem.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                TempData["ErrorMessage"] = "Please enter a valid User ID";
                return View("Index");
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);
            if (user == null)
            {
                TempData["ErrorMessage"] = "User ID not found";
                return View("Index");
            }

            HttpContext.Session.SetString("UserId", user.UserId);
            HttpContext.Session.SetString("UserRole", user.Role.ToString());

            return RedirectToAction("Dashboard");
        }

        public async Task<IActionResult> Dashboard()
        {
            var userId = HttpContext.Session.GetString("UserId");
            var userRoleString = HttpContext.Session.GetString("UserRole");

            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(userRoleString))
            {
                return RedirectToAction("Index");
            }

            if (!Enum.TryParse<UserRole>(userRoleString, out var userRole))
            {
                return RedirectToAction("Index");
            }

            var viewModel = new DashboardViewModel
            {
                UserId = userId,
                UserRole = userRole
            };

            // Load shipments based on user role
            if (userRole == UserRole.FactoryManager)
            {
                viewModel.PendingShipments = await _context.Shipments
                    .Where(s => !s.IsReceived)
                    .OrderByDescending(s => s.ShipmentDate)
                    .ToListAsync();
            }
            else
            {
                viewModel.ReceivedShipments = await _context.Shipments
                    .Where(s => s.IsReceived)
                    .OrderByDescending(s => s.ReceivedDate)
                    .Take(20)
                    .ToListAsync();

                viewModel.PendingShipments = await _context.Shipments
                    .Where(s => !s.IsReceived)
                    .OrderByDescending(s => s.ShipmentDate)
                    .ToListAsync();
            }

            // Calculate inventory and summary
            viewModel.TotalInventory = await _context.Shipments
                .Where(s => s.IsReceived)
                .SumAsync(s => s.Quantity);

            viewModel.TotalShipped = await _context.Shipments.SumAsync(s => s.Quantity);
            viewModel.TotalReceived = await _context.Shipments
                .Where(s => s.IsReceived)
                .SumAsync(s => s.Quantity);
            viewModel.PendingCount = await _context.Shipments.CountAsync(s => !s.IsReceived);

            // Check capacity alerts
            if (viewModel.IsNearCapacity)
            {
                TempData["WarningMessage"] = $"Warehouse capacity warning: {viewModel.TotalInventory}/{viewModel.WarehouseCapacity} units";
            }

            return View(viewModel);
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index");
        }
    }
}
