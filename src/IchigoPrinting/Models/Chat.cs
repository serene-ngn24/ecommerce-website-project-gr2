namespace IchigoPrinting.Models;

public sealed class ChatConversation
{
    public long Id { get; set; }
    public string? CustomerId { get; set; }
    public string? GuestKey { get; set; }
    public string? AssignedStaffId { get; set; }
    public bool IsResolved { get; set; }
    public long StaffReadThrough { get; set; }
    public DateTime UpdatedAt { get; set; }
    public ICollection<ChatMessage> Messages { get; } = new List<ChatMessage>();
}

public sealed class ChatMessage
{
    public long Id { get; set; }
    public long ConversationId { get; set; }
    public ChatConversation Conversation { get; set; } = null!;
    public string? SenderUserId { get; set; }
    public bool FromStaff { get; set; }
    public Guid ClientMessageId { get; set; }
    public required string Body { get; set; }
    public int? ProductId { get; set; }
    public string? ProductName { get; set; }
    public int? ProductOptionId { get; set; }
    public string? ProductOptionLabel { get; set; }
    public DateTime SentAt { get; set; }
    public ChatMessageImage? Image { get; set; }
}

public sealed class ChatMessageImage
{
    public long MessageId { get; set; }
    public required byte[] Bytes { get; set; }
    public required string MediaType { get; set; }
}
