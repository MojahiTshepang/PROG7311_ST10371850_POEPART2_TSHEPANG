namespace TechMove1.Services
{
    public class FileService : IFileService
    {
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<FileService> _logger;
        private readonly string[] _allowedExtensions = { ".pdf" };
        private const int MAX_FILE_SIZE = 10 * 1024 * 1024; // 10MB

        public FileService(IWebHostEnvironment environment, ILogger<FileService> logger)
        {
            _environment = environment;
            _logger = logger;
        }

        public bool ValidateFile(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return false;
            }

            // Check file size
            if (file.Length > MAX_FILE_SIZE)
            {
                _logger.LogWarning($"File too large: {file.Length} bytes");
                return false;
            }

            // Check file extension
            var extension = Path.GetExtension(file.FileName).ToLower();
            if (!_allowedExtensions.Contains(extension))
            {
                _logger.LogWarning($"Invalid file extension: {extension}");
                return false;
            }

            return true;
        }

        public async Task<string> SaveContractAgreement(IFormFile file, string contractNumber)
        {
            if (!ValidateFile(file))
            {
                throw new ArgumentException("Invalid file. Only PDF files up to 10MB are allowed.");
            }

            try
            {
                // Create contracts directory if it doesn't exist
                var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "contracts");
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                // Generate unique filename
                var safeFileName = $"{contractNumber}_{DateTime.Now:yyyyMMddHHmmss}.pdf";
                var filePath = Path.Combine(uploadsFolder, safeFileName);

                // Save file
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                _logger.LogInformation($"File saved successfully: {filePath}");
                return $"/uploads/contracts/{safeFileName}";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving file");
                throw;
            }
        }

        public byte[] GetFile(string filePath)
        {
            try
            {
                var fullPath = Path.Combine(_environment.WebRootPath, filePath.TrimStart('/'));
                if (File.Exists(fullPath))
                {
                    return File.ReadAllBytes(fullPath);
                }
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error reading file: {filePath}");
                return null;
            }
        }

        public void DeleteFile(string filePath)
        {
            try
            {
                if (!string.IsNullOrEmpty(filePath))
                {
                    var fullPath = Path.Combine(_environment.WebRootPath, filePath.TrimStart('/'));
                    if (File.Exists(fullPath))
                    {
                        File.Delete(fullPath);
                        _logger.LogInformation($"File deleted: {filePath}");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deleting file: {filePath}");
            }
        }
    }
}