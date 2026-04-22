namespace TechMove1.Services
{
    public interface IFileService
    {
        Task<string> SaveContractAgreement(IFormFile file, string contractNumber);
        bool ValidateFile(IFormFile file);
        byte[] GetFile(string filePath);
        void DeleteFile(string filePath);
    }
}