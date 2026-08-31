using System.ComponentModel.DataAnnotations;

namespace TicketSistemApp.Models;

public class TicketWorkLog
{
    public int Id { get; set; }
    [Required, MaxLength(5000)] public string Description { get; set; } = string.Empty;
    public decimal HoursSpent { get; set; }
    public DateTime LoggedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime LoggedAtLocal => LoggedAtUtc.ToLocalTime();
    public int TicketId { get; set; }
    public Ticket Ticket { get; set; } = null!;
    public int AgentId { get; set; }
    public User Agent { get; set; } = null!;
}
