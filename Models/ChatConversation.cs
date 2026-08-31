using System.ComponentModel.DataAnnotations;

namespace TicketSistemApp.Models;

public class ChatConversation
{
    public int Id { get; set; }

    public int InitiatorId { get; set; }
    public User Initiator { get; set; } = null!;

    public int ReceiverId { get; set; }
    public User Receiver { get; set; } = null!;

    [Required, MaxLength(50)]
    public string Status { get; set; } = "Pending"; // "Pending", "Accepted", "Rejected"

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime CreatedAtLocal => CreatedAtUtc.ToLocalTime();
    public DateTime? RespondedAtUtc { get; set; }
    public DateTime? RespondedAtLocal => RespondedAtUtc?.ToLocalTime();
}
