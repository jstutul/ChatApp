namespace API.Models.DTO
{
    public class MessageResponseDto
    {
        public int Id { get; set; }
        public string SenderId { get; set; } = null!;
        public string ReceiverId { get; set; } = null!;
        public string? Content { get; set; } = null!;
        public DateTime CreateDate { get; set; }
    }
}
