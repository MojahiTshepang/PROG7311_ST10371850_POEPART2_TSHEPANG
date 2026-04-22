using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechMove1.Data;
using TechMove1.Models;
using TechMove1.Services;

namespace TechMove1.Controllers
{
    public class ContractsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IFileService _fileService;
        private readonly ILogger<ContractsController> _logger;

        public ContractsController(ApplicationDbContext context, IFileService fileService, ILogger<ContractsController> logger)
        {
            _context = context;
            _fileService = fileService;
            _logger = logger;
        }

        public async Task<IActionResult> Index(string status, DateTime? startDate, DateTime? endDate)
        {
            var contracts = _context.Contracts
                .Include(c => c.Client)
                .AsQueryable();

            // Apply filters
            if (!string.IsNullOrEmpty(status) && Enum.TryParse<ContractStatus>(status, out var contractStatus))
            {
                contracts = contracts.Where(c => c.Status == contractStatus);
                ViewBag.SelectedStatus = status;
            }

            if (startDate.HasValue)
            {
                contracts = contracts.Where(c => c.StartDate >= startDate.Value);
                ViewBag.StartDate = startDate.Value.ToString("yyyy-MM-dd");
            }

            if (endDate.HasValue)
            {
                contracts = contracts.Where(c => c.EndDate <= endDate.Value);
                ViewBag.EndDate = endDate.Value.ToString("yyyy-MM-dd");
            }

            var result = await contracts
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            ViewBag.Statuses = Enum.GetValues(typeof(ContractStatus))
                .Cast<ContractStatus>()
                .Select(s => new { Value = s.ToString(), Name = s.ToString() })
                .ToList();

            return View(result);
        }

        public async Task<IActionResult> Details(int id)
        {
            var contract = await _context.Contracts
                .Include(c => c.Client)
                .Include(c => c.ServiceRequests)
                .FirstOrDefaultAsync(c => c.ContractId == id);

            if (contract == null)
            {
                return NotFound();
            }

            return View(contract);
        }

        public IActionResult Create()
        {
            // Populate ViewBags with data
            ViewBag.Clients = _context.Clients.ToList() ?? new List<Client>();
            ViewBag.Statuses = Enum.GetValues(typeof(ContractStatus))
                .Cast<ContractStatus>()
                .Select(s => new { Value = s, Name = s.ToString() })
                .ToList();
            ViewBag.ServiceLevels = Enum.GetValues(typeof(ServiceLevel))
                .Cast<ServiceLevel>()
                .Select(s => new { Value = s, Name = s.ToString() })
                .ToList();

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Contract contract, IFormFile? SignedAgreement)
        {
            // Remove navigation properties from validation
            ModelState.Remove("Client");
            ModelState.Remove("ServiceRequests");
            ModelState.Remove("ContractNumber");
            ModelState.Remove("SignedAgreementPath");
            ModelState.Remove("CreatedAt");
            ModelState.Remove("UpdatedAt");

            // Populate ViewBags again in case of error
            ViewBag.Clients = _context.Clients.ToList() ?? new List<Client>();
            ViewBag.Statuses = Enum.GetValues(typeof(ContractStatus))
                .Cast<ContractStatus>()
                .Select(s => new { Value = s, Name = s.ToString() })
                .ToList();
            ViewBag.ServiceLevels = Enum.GetValues(typeof(ServiceLevel))
                .Cast<ServiceLevel>()
                .Select(s => new { Value = s, Name = s.ToString() })
                .ToList();

            // Additional validation
            bool hasError = false;

            if (contract.ClientId <= 0)
            {
                ModelState.AddModelError("ClientId", "Please select the right client.");
                hasError = true;
            }

            if (contract.StartDate == default(DateTime))
            {
                ModelState.AddModelError("StartDate", "Required strat date.");
                hasError = true;
            }

            if (contract.EndDate == default(DateTime))
            {
                ModelState.AddModelError("EndDate", "Required end date.");
                hasError = true;
            }

            if (contract.EndDate <= contract.StartDate)
            {
                ModelState.AddModelError("EndDate", "End date should be after the start date.");
                hasError = true;
            }

            if (contract.BaseRate <= 0)
            {
                ModelState.AddModelError("BaseRate", "Base rate should be more than 0.");
                hasError = true;
            }

            // Check if client exists
            if (contract.ClientId > 0)
            {
                var clientExists = await _context.Clients.AnyAsync(c => c.ClientId == contract.ClientId);
                if (!clientExists)
                {
                    ModelState.AddModelError("ClientId", "Client does not exist.");
                    hasError = true;
                }
            }

            if (!hasError && ModelState.IsValid)
            {
                try
                {
                    // Generate contract number
                    contract.ContractNumber = $"CT-{DateTime.Now:yyyyMMdd}-{new Random().Next(1000, 9999)}";
                    contract.CreatedAt = DateTime.UtcNow;
                    contract.SignedAgreementPath = string.Empty;

                    // Handle file upload (optional)
                    if (SignedAgreement != null && SignedAgreement.Length > 0)
                    {
                        if (_fileService.ValidateFile(SignedAgreement))
                        {
                            contract.SignedAgreementPath = await _fileService.SaveContractAgreement(SignedAgreement, contract.ContractNumber);
                        }
                        else
                        {
                            ModelState.AddModelError("SignedAgreement", "PDF files only up to 10MB are allowed.");
                            return View(contract);
                        }
                    }

                    _context.Add(contract);
                    await _context.SaveChangesAsync();

                    _logger.LogInformation($"Contract created: {contract.ContractNumber}");
                    TempData["Success"] = $"Contract {contract.ContractNumber} successfully created!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Contract error");
                    ModelState.AddModelError("", $"Error: {ex.Message}");
                }
            }

            return View(contract);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var contract = await _context.Contracts.FindAsync(id);
            if (contract == null)
            {
                return NotFound();
            }

            ViewBag.Clients = _context.Clients.ToList() ?? new List<Client>();
            ViewBag.Statuses = Enum.GetValues(typeof(ContractStatus))
                .Cast<ContractStatus>()
                .Select(s => new { Value = s, Name = s.ToString() })
                .ToList();

            return View(contract);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Contract contract, IFormFile? SignedAgreement)
        {
            if (id != contract.ContractId)
            {
                return NotFound();
            }

            // Remove navigation properties from validation
            ModelState.Remove("Client");
            ModelState.Remove("ServiceRequests");

            ViewBag.Clients = _context.Clients.ToList() ?? new List<Client>();
            ViewBag.Statuses = Enum.GetValues(typeof(ContractStatus))
                .Cast<ContractStatus>()
                .Select(s => new { Value = s, Name = s.ToString() })
                .ToList();

            if (ModelState.IsValid)
            {
                try
                {
                    var existingContract = await _context.Contracts.FindAsync(id);
                    if (existingContract == null)
                    {
                        return NotFound();
                    }

                    // Update properties
                    existingContract.ClientId = contract.ClientId;
                    existingContract.StartDate = contract.StartDate;
                    existingContract.EndDate = contract.EndDate;
                    existingContract.Status = contract.Status;
                    existingContract.ServiceLevel = contract.ServiceLevel;
                    existingContract.BaseRate = contract.BaseRate;
                    existingContract.TermsAndConditions = contract.TermsAndConditions;
                    existingContract.UpdatedAt = DateTime.UtcNow;

                    // Handle new file upload
                    if (SignedAgreement != null && SignedAgreement.Length > 0)
                    {
                        if (_fileService.ValidateFile(SignedAgreement))
                        {
                            if (!string.IsNullOrEmpty(existingContract.SignedAgreementPath))
                            {
                                _fileService.DeleteFile(existingContract.SignedAgreementPath);
                            }
                            existingContract.SignedAgreementPath = await _fileService.SaveContractAgreement(SignedAgreement, existingContract.ContractNumber);
                        }
                        else
                        {
                            ModelState.AddModelError("SignedAgreement", "PDF files only up to 10MB are allowed.");
                            return View(contract);
                        }
                    }

                    await _context.SaveChangesAsync();
                    _logger.LogInformation($"Contract updated: {existingContract.ContractNumber}");
                    TempData["Success"] = $"Contract {existingContract.ContractNumber} successfully updated!";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ContractExists(contract.ContractId))
                    {
                        return NotFound();
                    }
                    throw;
                }
            }

            return View(contract);
        }

        public async Task<IActionResult> Delete(int id)
        {
            var contract = await _context.Contracts
                .Include(c => c.Client)
                .FirstOrDefaultAsync(c => c.ContractId == id);

            if (contract == null)
            {
                return NotFound();
            }

            return View(contract);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var contract = await _context.Contracts.FindAsync(id);
            if (contract != null)
            {
                // Delete associated file if exists
                if (!string.IsNullOrEmpty(contract.SignedAgreementPath))
                {
                    _fileService.DeleteFile(contract.SignedAgreementPath);
                }

                _context.Contracts.Remove(contract);
                await _context.SaveChangesAsync();
                _logger.LogInformation($"Contract deleted: {contract.ContractNumber}");
                TempData["Success"] = $"Contract {contract.ContractNumber} successfully deleted!";
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> DownloadAgreement(int id)
        {
            var contract = await _context.Contracts.FindAsync(id);
            if (contract == null || string.IsNullOrEmpty(contract.SignedAgreementPath))
            {
                TempData["Error"] = "File not found.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var fileBytes = _fileService.GetFile(contract.SignedAgreementPath);
            if (fileBytes == null)
            {
                TempData["Error"] = "File not found.";
                return RedirectToAction(nameof(Details), new { id });
            }

            return File(fileBytes, "application/pdf", $"{contract.ContractNumber}_Agreement.pdf");
        }

        private bool ContractExists(int id)
        {
            return _context.Contracts.Any(e => e.ContractId == id);
        }
    }
}