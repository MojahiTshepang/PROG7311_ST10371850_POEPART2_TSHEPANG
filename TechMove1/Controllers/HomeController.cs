using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using TechMove1.Data;
using TechMove1.Models;
using Microsoft.EntityFrameworkCore;

namespace TechMove1.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ApplicationDbContext _context;

        public HomeController(ILogger<HomeController> logger, ApplicationDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.ClientCount = await _context.Clients.CountAsync();
            ViewBag.ActiveContractCount = await _context.Contracts
                .Where(c => c.Status == ContractStatus.Active)
                .CountAsync();
            ViewBag.ServiceRequestCount = await _context.ServiceRequests.CountAsync();

            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}