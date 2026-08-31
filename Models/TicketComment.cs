using System.ComponentModel.DataAnnotations;

namespace TicketSistemApp.Models;

public class TicketComment
{
    public int Id { get; set; }
    [Required, MaxLength(3000)] public string Content { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime CreatedAtLocal => CreatedAtUtc.ToLocalTime();
    public int TicketId { get; set; }
    public Ticket Ticket { get; set; } = null!;
    public int AuthorId { get; set; }
    public User Author { get; set; } = null!;
}
