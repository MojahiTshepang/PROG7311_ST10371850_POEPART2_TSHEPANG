using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechMove1.Data;
using TechMove1.Models;

namespace TechMove1.Controllers
{
    public class ClientsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ClientsController> _logger;

        public ClientsController(ApplicationDbContext context, ILogger<ClientsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            var clients = await _context.Clients
                .Include(c => c.Contracts)
                .OrderBy(c => c.Name)
                .ToListAsync();
            return View(clients);
        }

        public async Task<IActionResult> Details(int id)
        {
            var client = await _context.Clients
                .Include(c => c.Contracts)
                .ThenInclude(c => c.ServiceRequests)
                .FirstOrDefaultAsync(c => c.ClientId == id);

            if (client == null)
            {
                return NotFound();
            }

            return View(client);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,ContactEmail,ContactPhone,Region,Address")] Client client)
        {
            try
            {
                ModelState.Remove("Contracts");

                if (ModelState.IsValid)
                {
                    client.CreatedAt = DateTime.UtcNow;
                    _context.Add(client);
                    await _context.SaveChangesAsync();
                    _logger.LogInformation($"Client created: {client.Name}");

                    TempData["Success"] = $"Client '{client.Name}' Successfully created!";
                    return RedirectToAction(nameof(Index));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Client Error");
                ModelState.AddModelError("", "Error shown while creating the client.");
            }

            return View(client);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var client = await _context.Clients.FindAsync(id);
            if (client == null)
            {
                return NotFound();
            }
            return View(client);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("ClientId,Name,ContactEmail,ContactPhone,Region,Address")] Client client)
        {
            if (id != client.ClientId)
            {
                return NotFound();
            }

            ModelState.Remove("Contracts");

            if (ModelState.IsValid)
            {
                try
                {
                    client.CreatedAt = DateTime.UtcNow;
                    _context.Update(client);
                    await _context.SaveChangesAsync();
                    _logger.LogInformation($"Client updated: {client.Name}");
                    TempData["Success"] = $"Client '{client.Name}' Successfully Updated!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ClientExists(client.ClientId))
                    {
                        return NotFound();
                    }
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(client);
        }

        public async Task<IActionResult> Delete(int id)
        {
            var client = await _context.Clients
                .Include(c => c.Contracts)
                .FirstOrDefaultAsync(c => c.ClientId == id);

            if (client == null)
            {
                return NotFound();
            }

            // Check if client has any contracts
            var hasContracts = client.Contracts != null && client.Contracts.Any();
            ViewBag.HasContracts = hasContracts;
            ViewBag.ContractsCount = hasContracts ? client.Contracts.Count() : 0;

            return View(client);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var client = await _context.Clients
                .Include(c => c.Contracts)
                .FirstOrDefaultAsync(c => c.ClientId == id);

            if (client == null)
            {
                return NotFound();
            }

            // Check if client has any contracts
            if (client.Contracts != null && client.Contracts.Any())
            {
                TempData["Error"] = $"Cannot delete client '{client.Name}' because this client has {client.Contracts.Count()} an active contract(s). Please delete the existing contracts.";
                _logger.LogWarning($"Tried to delete client with existing contracts: {client.Name}");
                return RedirectToAction(nameof(Index));
            }

            try
            {
                _context.Clients.Remove(client);
                await _context.SaveChangesAsync();
                _logger.LogInformation($"Client deleted: {client.Name}");
                TempData["Success"] = $"Client '{client.Name}' Successfully deleted!";
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Client Error");
                TempData["Error"] = "Cannot delete this client due to related records. Please delete related contracts.";
            }

            return RedirectToAction(nameof(Index));
        }

        private bool ClientExists(int id)
        {
            return _context.Clients.Any(e => e.ClientId == id);
        }
    }
}