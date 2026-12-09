using ClassMate_API.Controllers;
using ClassMate_API.DTOs;
using ClassMate_API.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ClassMate.Tests
{
    [TestClass]
    public class AdminConversationControllerTests
    {
        private AdminConversationController _controller = null!;
        private Mock<IConversationService> _mockService = null!;

        [TestInitialize]
        public void Setup()
        {
            _mockService = new Mock<IConversationService>();
            _controller = new AdminConversationController(_mockService.Object);
        }

        [TestMethod]
        public async Task GetAll_ReturnsOkWithEveryChat()
        {
            var chats = new List<ConversationDto>
            {
                new ConversationDto { Id = 1, Title = "Enterprise Software Systems", IsArchived = false },
                new ConversationDto { Id = 2, Title = "Database Systems", IsArchived = true }
            };
            _mockService.Setup(service => service.GetAllConversationsAsync()).ReturnsAsync(chats);

            var result = await _controller.GetAll();

            Assert.IsInstanceOfType(result.Result, typeof(OkObjectResult));
            var okResult = (OkObjectResult)result.Result!;
            Assert.HasCount(2, (List<ConversationDto>)okResult.Value!);
        }

        [TestMethod]
        public async Task Archive_ExistingChat_ReturnsNoContent()
        {
            _mockService.Setup(service => service.ArchiveConversationAsync(1)).ReturnsAsync(true);

            var result = await _controller.Archive(1);

            Assert.IsInstanceOfType(result, typeof(NoContentResult));
            _mockService.Verify(service => service.ArchiveConversationAsync(1), Times.Once);
        }

        [TestMethod]
        public async Task Archive_MissingChat_ReturnsNotFound()
        {
            _mockService.Setup(service => service.ArchiveConversationAsync(99)).ReturnsAsync(false);

            var result = await _controller.Archive(99);

            Assert.IsInstanceOfType(result, typeof(NotFoundResult));
        }
    }
}
