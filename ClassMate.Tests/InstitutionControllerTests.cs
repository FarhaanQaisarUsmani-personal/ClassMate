using ClassMate_API.Controllers;
using ClassMate_API.DTOs;
using ClassMate_API.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ClassMate.Tests
{
    // Week 11 pattern: controller only, mocked service, no HTTP server or database.
    [TestClass]
    public class InstitutionControllerTests
    {
        private Mock<IInstitutionService> _service = null!;
        private InstitutionController _controller = null!;

        [TestInitialize]
        public void Setup()
        {
            _service = new Mock<IInstitutionService>();
            _controller = new InstitutionController(_service.Object);
        }

        [TestMethod]
        public async Task Get_ExistingId_ReturnsOkWithInstitution()
        {
            // Arrange
            _service.Setup(s => s.GetAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new InstitutionDto { Id = 1, Name = "Sheridan", MaxCourseEnrollment = 7 });
            // Act
            var result = await _controller.Get(1);
            // Assert
            var ok = result.Result as OkObjectResult;
            Assert.IsNotNull(ok);
            var institution = ok.Value as InstitutionDto;
            Assert.IsNotNull(institution);
            Assert.AreEqual("Sheridan", institution.Name);
        }

        [TestMethod]
        public async Task Get_MissingId_ReturnsNotFound()
        {
            // Arrange
            _service.Setup(s => s.GetAsync(999, It.IsAny<CancellationToken>())).ReturnsAsync((InstitutionDto?)null);
            // Act
            var result = await _controller.Get(999);
            // Assert
            Assert.IsInstanceOfType(result.Result, typeof(NotFoundResult));
        }

        [TestMethod]
        public async Task Create_ValidRequest_ReturnsCreatedAndCallsServiceOnce()
        {
            // Arrange
            var request = new InstitutionRequest { Name = "Demo", MaxCourseEnrollment = 4 };
            _service.Setup(s => s.CreateAsync(request, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new InstitutionDto { Id = 4, Name = request.Name, MaxCourseEnrollment = 4 });
            // Act
            var result = await _controller.Create(request);
            // Assert
            var created = result.Result as CreatedAtActionResult;
            Assert.IsNotNull(created);
            Assert.AreEqual(201, created.StatusCode);
            Assert.AreEqual(nameof(InstitutionController.Get), created.ActionName);
            _service.Verify(s => s.CreateAsync(request, It.IsAny<CancellationToken>()), Times.Once);
        }

        [TestMethod]
        public async Task Create_DuplicateName_ReturnsConflict()
        {
            // Arrange
            _service.Setup(s => s.CreateAsync(It.IsAny<InstitutionRequest>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("Institution already exists."));
            // Act
            var result = await _controller.Create(new InstitutionRequest { Name = "Demo", MaxCourseEnrollment = 4 });
            // Assert
            var conflict = result.Result as ConflictObjectResult;
            Assert.IsNotNull(conflict);
            Assert.AreEqual(409, conflict.StatusCode);
            Assert.AreEqual("Institution already exists.", conflict.Value);
        }

        [TestMethod]
        public async Task Delete_MissingId_ReturnsNotFound()
        {
            // Arrange
            _service.Setup(s => s.DeleteAsync(999, It.IsAny<CancellationToken>())).ReturnsAsync(false);
            // Act
            var result = await _controller.Delete(999);
            // Assert
            Assert.IsInstanceOfType(result, typeof(NotFoundResult));
            _service.Verify(s => s.DeleteAsync(999, It.IsAny<CancellationToken>()), Times.Once);
        }
    }
}
