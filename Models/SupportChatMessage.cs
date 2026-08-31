using System.ComponentModel.DataAnnotations;

namespace TicketSistemApp.Models;

/// <summary>Privatna poruka između uposlenika i IT podrške.</summary>
public class SupportChatMessage
{
    public int Id { get; set; }
    [Required, MaxLength(3000)] public string Content { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime CreatedAtLocal => CreatedAtUtc.ToLocalTime();
    public bool IsRead { get; set; }

    public int SenderId { get; set; }
    public User Sender { get; set; } = null!;
    public int RecipientId { get; set; }
    public User Recipient { get; set; } = null!;
}
