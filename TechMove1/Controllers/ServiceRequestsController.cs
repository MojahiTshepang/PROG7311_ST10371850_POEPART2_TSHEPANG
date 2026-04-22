using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechMove1.Data;
using TechMove1.Models;
using TechMove1.Services;

namespace TechMove1.Controllers
{
    public class ServiceRequestsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ICurrencyService _currencyService;
        private readonly ILogger<ServiceRequestsController> _logger;

        public ServiceRequestsController(ApplicationDbContext context, ICurrencyService currencyService, ILogger<ServiceRequestsController> logger)
        {
            _context = context;
            _currencyService = currencyService;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            var serviceRequests = await _context.ServiceRequests
                .Include(sr => sr.Contract)
                .ThenInclude(c => c.Client)
                .OrderByDescending(sr => sr.RequestDate)
                .ToListAsync();

            return View(serviceRequests);
        }

        public async Task<IActionResult> Details(int id)
        {
            var serviceRequest = await _context.ServiceRequests
                .Include(sr => sr.Contract)
                .ThenInclude(c => c.Client)
                .FirstOrDefaultAsync(sr => sr.ServiceRequestId == id);

            if (serviceRequest == null)
            {
                return NotFound();
            }

            return View(serviceRequest);
        }

        public async Task<IActionResult> Create(int? contractId)
        {
            // Get all active contracts for selection
            var activeContracts = await _context.Contracts
                .Include(c => c.Client)
                .Where(c => c.Status == ContractStatus.Active && c.EndDate > DateTime.UtcNow)
                .ToListAsync();

            if (!activeContracts.Any())
            {
                TempData["Error"] = "No active contracts . Please create contract.";
            }

            ViewBag.Contracts = activeContracts;
            ViewBag.SelectedContractId = contractId;

            // Get current exchange rate for display
            var currentRate = await _currencyService.GetUsdToZarRate();
            ViewBag.CurrentRate = currentRate;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ServiceRequest serviceRequest)
        {
            // Get amountUSD from form collection
            decimal amountUSD = 0;
            if (Request.Form.ContainsKey("amountUSD"))
            {
                decimal.TryParse(Request.Form["amountUSD"], out amountUSD);
            }

            // Remove navigation properties from validation
            ModelState.Remove("Contract");
            ModelState.Remove("RequestNumber");
            ModelState.Remove("CreatedBy");
            ModelState.Remove("CreatedAt");
            ModelState.Remove("RequestDate");

            // Validate contract is active
            var contract = await _context.Contracts.FindAsync(serviceRequest.ContractId);
            if (contract == null)
            {
                ModelState.AddModelError("ContractId", "Unknown contract selected.");
                await PopulateViewBags();
                return View(serviceRequest);
            }

            // Business rule: Service request cannot be created for expired or on-hold contracts
            if (contract.Status == ContractStatus.Expired)
            {
                ModelState.AddModelError("", "Cannot create service request due to expired contract.");
                await PopulateViewBags();
                return View(serviceRequest);
            }

            if (contract.Status == ContractStatus.OnHold)
            {
                ModelState.AddModelError("", "Cannot create service request for a contract when its on hold.");
                await PopulateViewBags();
                return View(serviceRequest);
            }

            if (contract.EndDate < DateTime.UtcNow)
            {
                ModelState.AddModelError("", "Cannot create service request for a contract which has ended.");
                await PopulateViewBags();
                return View(serviceRequest);
            }

            // Validate required fields
            if (serviceRequest.ContractId <= 0)
            {
                ModelState.AddModelError("ContractId", "Select a contract.");
            }

            if (string.IsNullOrWhiteSpace(serviceRequest.Description))
            {
                ModelState.AddModelError("Description", "Description needed.");
            }

            if (amountUSD <= 0)
            {
                ModelState.AddModelError("", "Please enter a valid USD amount larger than 0.");
            }

            // Check if ModelState is valid
            bool hasErrors = ModelState.ErrorCount > 0;

            if (!hasErrors)
            {
                try
                {
                    // Generate request number
                    serviceRequest.RequestNumber = $"SR-{DateTime.Now:yyyyMMdd}-{new Random().Next(1000, 9999)}";
                    serviceRequest.AmountUSD = amountUSD;

                    // Convert currency using external API
                    serviceRequest.ExchangeRateUsed = await _currencyService.GetUsdToZarRate();
                    serviceRequest.AmountZAR = amountUSD * serviceRequest.ExchangeRateUsed;
                    serviceRequest.RequestDate = DateTime.UtcNow;
                    serviceRequest.CreatedAt = DateTime.UtcNow;
                    serviceRequest.CreatedBy = User.Identity?.Name ?? "System";
                    serviceRequest.Status = RequestStatus.Pending;
                    serviceRequest.Notes = serviceRequest.Notes ?? string.Empty;

                    _context.ServiceRequests.Add(serviceRequest);
                    await _context.SaveChangesAsync();

                    _logger.LogInformation($"Service request successfully created: {serviceRequest.RequestNumber} for contract {contract.ContractNumber}");
                    TempData["Success"] = $"Service request is successfully created! Amount: ${amountUSD:N2} USD = R{serviceRequest.AmountZAR:N2} ZAR (Rate: {serviceRequest.ExchangeRateUsed:N4})";

                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Service request error");
                    ModelState.AddModelError("", $"Error: {ex.Message}");
                }
            }
            else
            {
                // Log validation errors for debugging
                foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
                {
                    _logger.LogWarning($"Validation Error: {error.ErrorMessage}");
                }
            }

            await PopulateViewBags();
            return View(serviceRequest);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var serviceRequest = await _context.ServiceRequests
                .Include(sr => sr.Contract)
                .FirstOrDefaultAsync(sr => sr.ServiceRequestId == id);

            if (serviceRequest == null)
            {
                return NotFound();
            }

            // Only allow editing of pending or rejected requests
            if (!serviceRequest.IsEditable())
            {
                TempData["Error"] = "Cannot edited this service request as it is already in progress or completed.";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Contracts = await _context.Contracts
                .Where(c => c.Status == ContractStatus.Active)
                .ToListAsync();
            ViewBag.Statuses = Enum.GetValues(typeof(RequestStatus))
                .Cast<RequestStatus>()
                .Select(s => new { Value = s, Name = s.ToString() });

            return View(serviceRequest);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ServiceRequest serviceRequest)
        {
            if (id != serviceRequest.ServiceRequestId)
            {
                return NotFound();
            }

            var existingRequest = await _context.ServiceRequests.FindAsync(id);
            if (existingRequest == null)
            {
                return NotFound();
            }

            // Verify the contract is still valid for the updated request
            var contract = await _context.Contracts.FindAsync(serviceRequest.ContractId);
            if (contract == null || contract.Status != ContractStatus.Active || contract.EndDate < DateTime.UtcNow)
            {
                ModelState.AddModelError("ContractId", "Contract not active or has expired.");
                ViewBag.Contracts = await _context.Contracts.Where(c => c.Status == ContractStatus.Active).ToListAsync();
                return View(serviceRequest);
            }

            if (ModelState.IsValid)
            {
                try
                {
                    existingRequest.ContractId = serviceRequest.ContractId;
                    existingRequest.Description = serviceRequest.Description;
                    existingRequest.Status = serviceRequest.Status;
                    existingRequest.Notes = serviceRequest.Notes ?? string.Empty;

                    if (serviceRequest.Status == RequestStatus.Completed)
                    {
                        existingRequest.CompletedDate = DateTime.UtcNow;
                    }

                    await _context.SaveChangesAsync();
                    _logger.LogInformation($"Updated service request: {existingRequest.RequestNumber}");
                    TempData["Success"] = "Service request updated.";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ServiceRequestExists(serviceRequest.ServiceRequestId))
                    {
                        return NotFound();
                    }
                    throw;
                }
            }

            ViewBag.Contracts = await _context.Contracts.Where(c => c.Status == ContractStatus.Active).ToListAsync();
            return View(serviceRequest);
        }

        [HttpGet]
        public async Task<IActionResult> GetExchangeRate()
        {
            try
            {
                var rate = await _currencyService.GetUsdToZarRate();
                return Json(new { success = true, rate = rate });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error due to exchange rate");
                return Json(new { success = false, message = ex.Message });
            }
        }

        private async Task PopulateViewBags()
        {
            ViewBag.Contracts = await _context.Contracts
                .Include(c => c.Client)
                .Where(c => c.Status == ContractStatus.Active && c.EndDate > DateTime.UtcNow)
                .ToListAsync();
            ViewBag.CurrentRate = await _currencyService.GetUsdToZarRate();
        }

        private bool ServiceRequestExists(int id)
        {
            return _context.ServiceRequests.Any(e => e.ServiceRequestId == id);
        }
    }
}