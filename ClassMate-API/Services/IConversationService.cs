using ClassMate_API.DTOs;

namespace ClassMate_API.Services
{
    public interface IConversationService
    {
        Task<List<ConversationDto>> GetMyConversationsAsync(string userId);

        Task<ConversationDto?> GetConversationAsync(int id, string userId);

        Task<MessageDto?> SendMessageAsync(int conversationId, string userId, string body);

        Task<List<ConversationDto>> GetAllConversationsAsync();

        Task<bool> ArchiveConversationAsync(int id);
    }
}
