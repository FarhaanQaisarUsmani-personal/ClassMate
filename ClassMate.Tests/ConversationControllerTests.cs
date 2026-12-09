using ClassMate_API.Controllers;
using ClassMate_API.DTOs;
using ClassMate_API.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ClassMate.Tests
{
    [TestClass]
    public class ConversationControllerTests
    {
        private ConversationController _controller = null!;
        private Mock<IConversationService> _mockService = null!;

        [TestInitialize]
        public void Setup()
        {
            _mockService = new Mock<IConversationService>();

            var mockUser = new Mock<IRequestUser>();
            mockUser.Setup(user => user.Id).Returns("alice");

            _controller = new ConversationController(_mockService.Object, mockUser.Object);
        }

        [TestMethod]
        public void ControllerNotNull()
        {
            Assert.IsNotNull(_controller);
        }

        [TestMethod]
        public async Task GetMyConversations_TwoChats_ReturnsOkWithTwoChats()
        {
            // Arrange
            var chats = new List<ConversationDto>
            {
                new ConversationDto { Id = 1, Title = "Enterprise Software Systems", CourseCode = "PROG30000" },
                new ConversationDto { Id = 2, Title = "Database Systems", CourseCode = "DEMO100" }
            };
            _mockService.Setup(service => service.GetMyConversationsAsync("alice")).ReturnsAsync(chats);

            // Act
            var result = await _controller.GetMyConversations();

            // Assert
            Assert.IsInstanceOfType(result.Result, typeof(OkObjectResult));
            var okResult = (OkObjectResult)result.Result!;
            var model = (List<ConversationDto>)okResult.Value!;
            Assert.HasCount(2, model);
        }

        [TestMethod]
        public async Task GetConversation_Member_ReturnsOkWithMessages()
        {
            // Arrange
            var chat = new ConversationDto
            {
                Id = 1,
                Title = "Enterprise Software Systems",
                Messages = new List<MessageDto>
                {
                    new MessageDto { Id = 1, SenderName = "Alice", Body = "Hi everyone" }
                }
            };
            _mockService.Setup(service => service.GetConversationAsync(1, "alice")).ReturnsAsync(chat);

            // Act
            var result = await _controller.GetConversation(1);

            // Assert
            Assert.IsInstanceOfType(result.Result, typeof(OkObjectResult));
            var okResult = (OkObjectResult)result.Result!;
            var model = (ConversationDto)okResult.Value!;
            Assert.AreEqual("Hi everyone", model.Messages[0].Body);
        }

        [TestMethod]
        public async Task GetConversation_Missing_ReturnsNotFound()
        {
            // Arrange
            _mockService.Setup(service => service.GetConversationAsync(99, "alice")).ReturnsAsync((ConversationDto?)null);

            // Act
            var result = await _controller.GetConversation(99);

            // Assert
            Assert.IsInstanceOfType(result.Result, typeof(NotFoundResult));
        }

        [TestMethod]
        public async Task GetConversation_NotAMember_ReturnsForbid()
        {
            // Arrange
            _mockService.Setup(service => service.GetConversationAsync(1, "alice"))
                .ThrowsAsync(new UnauthorizedAccessException("You are not a member of this chat."));

            // Act
            var result = await _controller.GetConversation(1);

            // Assert
            Assert.IsInstanceOfType(result.Result, typeof(ForbidResult));
        }

        [TestMethod]
        public async Task SendMessage_Member_ReturnsCreated()
        {
            var message = new MessageDto { Id = 1, SenderName = "Alice", Body = "Hi everyone" };
            _mockService.Setup(service => service.SendMessageAsync(1, "alice", "Hi everyone")).ReturnsAsync(message);

            var result = await _controller.SendMessage(1, new SendMessageDto { Body = "Hi everyone" });

            Assert.IsInstanceOfType(result.Result, typeof(CreatedAtActionResult));
            var created = (CreatedAtActionResult)result.Result!;
            Assert.AreEqual(message, created.Value);
        }

        [TestMethod]
        public async Task SendMessage_EmptyText_ReturnsBadRequest()
        {
            _mockService.Setup(service => service.SendMessageAsync(1, "alice", "   "))
                .ThrowsAsync(new ArgumentException("A message cannot be empty."));

            var result = await _controller.SendMessage(1, new SendMessageDto { Body = "   " });

            Assert.IsInstanceOfType(result.Result, typeof(BadRequestObjectResult));
        }

        [TestMethod]
        public async Task SendMessage_NotAMember_ReturnsForbid()
        {
            _mockService.Setup(service => service.SendMessageAsync(1, "alice", "Hi"))
                .ThrowsAsync(new UnauthorizedAccessException("You are not a member of this chat."));

            var result = await _controller.SendMessage(1, new SendMessageDto { Body = "Hi" });

            Assert.IsInstanceOfType(result.Result, typeof(ForbidResult));
        }

        [TestMethod]
        public async Task SendMessage_MissingChat_ReturnsNotFound()
        {
            _mockService.Setup(service => service.SendMessageAsync(99, "alice", "Hi")).ReturnsAsync((MessageDto?)null);

            var result = await _controller.SendMessage(99, new SendMessageDto { Body = "Hi" });

            Assert.IsInstanceOfType(result.Result, typeof(NotFoundResult));
        }

        [TestMethod]
        public async Task SendMessage_ArchivedChat_ReturnsConflict()
        {
            _mockService.Setup(service => service.SendMessageAsync(1, "alice", "Hi"))
                .ThrowsAsync(new InvalidOperationException("This chat is archived and read-only."));

            var result = await _controller.SendMessage(1, new SendMessageDto { Body = "Hi" });

            Assert.IsInstanceOfType(result.Result, typeof(ConflictObjectResult));
        }
    }
}
