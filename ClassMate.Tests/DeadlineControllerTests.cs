using ClassMate_API.Controllers;
using ClassMate_API.DTOs;
using ClassMate_API.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ClassMate.Tests
{
    [TestClass]
    public class DeadlineControllerTests
    {
        private Mock<IDeadlineService> _service = null!;
        private DeadlineController _controller = null!;

        [TestInitialize]
        public void Setup()
        {
            _service = new Mock<IDeadlineService>();
            _controller = new DeadlineController(_service.Object);
        }

        [TestMethod]
        public async Task List_InvalidSemester_ReturnsBadRequest()
        {
            // Arrange
            _service.Setup(s => s.ListAsync(0, "personal", It.IsAny<CancellationToken>()))
                .ThrowsAsync(new ArgumentException("Semester must be positive."));
            // Act
            var result = await _controller.List(0);
            // Assert
            var badRequest = result.Result as BadRequestObjectResult;
            Assert.IsNotNull(badRequest);
            Assert.AreEqual(400, badRequest.StatusCode);
        }

        [TestMethod]
        public async Task Create_CourseWriteDenied_ReturnsForbid()
        {
            // Arrange: this tests translation of the service denial, not authentication or enrollment enforcement.
            _service.Setup(s => s.CreateAsync(It.IsAny<DeadlineRequest>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new UnauthorizedAccessException());
            // Act
            var result = await _controller.Create(new DeadlineRequest { Scope = "course", CourseId = 2 });
            // Assert
            Assert.IsInstanceOfType(result.Result, typeof(ForbidResult));
        }

        [TestMethod]
        public async Task Delete_OwnDeadline_ReturnsNoContent()
        {
            // Arrange
            _service.Setup(s => s.DeleteAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(true);
            // Act
            var result = await _controller.Delete(1);
            // Assert
            Assert.IsInstanceOfType(result, typeof(NoContentResult));
            _service.Verify(s => s.DeleteAsync(1, It.IsAny<CancellationToken>()), Times.Once);
        }
    }
}
