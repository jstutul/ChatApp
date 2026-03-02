namespace API.Models
{
    public class Message
    {
        public int Id { get; set; }
        public string SenderId { get; set; } = null!;
        public string ReceiverId { get; set; } = null!;
        public string Content { get; set; } = null!;
        public DateTime CreateDate { get; set; }
        public bool IsRead { get; set; }
        public AppUser? Sender { get; set; }
        public AppUser? Receiver { get; set; }
    }
}
