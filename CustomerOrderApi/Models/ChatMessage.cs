public class ChatMessage
{
    public long Id { get; set; }                 // PK (Identity)
    public Guid ClientMessageId { get; set; }    // опционально: уникальный id, сгенерированный клиентом

    public string FromUserId { get; set; }       // FK в AspNetUsers.Id (string)
    public string FromUsername { get; set; }

    public string? ToUserId { get; set; }         // null если сообщение в группу/общий
    public string? ToUsername { get; set; }

    public string? GroupName { get; set; }        // null если не групповое
    public string Text { get; set; }

    public DateTime SentAt { get; set; }         // UTC (DateTime.UtcNow при записи)
    public bool IsRead { get; set; }             // опционально
}
