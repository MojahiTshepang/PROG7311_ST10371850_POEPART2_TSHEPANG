using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Moq;
using TechMove1.Services;

namespace TechMove1.Tests.Services
{
    public class FileServiceTests
    {
        private readonly Mock<ILogger<FileService>> _mockLogger;
        private readonly Mock<IWebHostEnvironment> _mockEnvironment;

        public FileServiceTests()
        {
            _mockLogger = new Mock<ILogger<FileService>>();
            _mockEnvironment = new Mock<IWebHostEnvironment>();
            _mockEnvironment.Setup(e => e.WebRootPath).Returns(Path.GetTempPath());
        }

        [Fact]
        public void ValidateFile_WithValidPdf_ShouldReturnTrue()
        {
            var service = new FileService(_mockEnvironment.Object, _mockLogger.Object);
            var mockFile = new Mock<IFormFile>();
            mockFile.Setup(f => f.FileName).Returns("contract.pdf");
            mockFile.Setup(f => f.Length).Returns(1024 * 500);

            var result = service.ValidateFile(mockFile.Object);

            Assert.True(result);
        }

        [Fact]
        public void ValidateFile_WithInvalidExtension_ShouldReturnFalse()
        {
            var service = new FileService(_mockEnvironment.Object, _mockLogger.Object);
            var mockFile = new Mock<IFormFile>();
            mockFile.Setup(f => f.FileName).Returns("malware.exe");
            mockFile.Setup(f => f.Length).Returns(1024 * 500);

            var result = service.ValidateFile(mockFile.Object);

            Assert.False(result);
        }

        [Fact]
        public void ValidateFile_WithTooLargeFile_ShouldReturnFalse()
        {
            var service = new FileService(_mockEnvironment.Object, _mockLogger.Object);
            var mockFile = new Mock<IFormFile>();
            mockFile.Setup(f => f.FileName).Returns("large.pdf");
            mockFile.Setup(f => f.Length).Returns(15 * 1024 * 1024);

            var result = service.ValidateFile(mockFile.Object);

            Assert.False(result);
        }

        [Fact]
        public void ValidateFile_WithEmptyFile_ShouldReturnFalse()
        {
            var service = new FileService(_mockEnvironment.Object, _mockLogger.Object);
            var mockFile = new Mock<IFormFile>();
            mockFile.Setup(f => f.FileName).Returns("empty.pdf");
            mockFile.Setup(f => f.Length).Returns(0);

            var result = service.ValidateFile(mockFile.Object);

            Assert.False(result);
        }

        [Fact]
        public void ValidateFile_WithNullFile_ShouldReturnFalse()
        {
            var service = new FileService(_mockEnvironment.Object, _mockLogger.Object);
            var result = service.ValidateFile(null);
            Assert.False(result);
        }

        [Theory]
        [InlineData("document.pdf", true)]
        [InlineData("contract.PDF", true)]
        [InlineData("image.jpg", false)]
        [InlineData("file.docx", false)]
        [InlineData("script.js", false)]
        public void ValidateFile_WithVariousExtensions_ReturnsExpectedResult(string fileName, bool expectedResult)
        {
            var service = new FileService(_mockEnvironment.Object, _mockLogger.Object);
            var mockFile = new Mock<IFormFile>();
            mockFile.Setup(f => f.FileName).Returns(fileName);
            mockFile.Setup(f => f.Length).Returns(1024 * 500);

            var result = service.ValidateFile(mockFile.Object);

            Assert.Equal(expectedResult, result);
        }
    }
}