namespace Application.Features.ChatRooms.DTOs
{
    public class ChatRoomSearchUserDto
    {
        public Guid UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string? FileId { get; set; }
        public int MessageCount { get; set; }
        public DateTime LastMessageAt { get; set; }
    }
}
