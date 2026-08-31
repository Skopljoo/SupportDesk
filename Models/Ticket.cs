using System.ComponentModel.DataAnnotations;

namespace TicketSistemApp.Models;

public class Ticket
{
    public int Id { get; set; }
    [Required, MaxLength(200)] public string Title { get; set; } = string.Empty;
    [Required, MaxLength(5000)] public string Description { get; set; } = string.Empty;
    [Required, MaxLength(100)] public string Category { get; set; } = string.Empty;
    public TicketPriority Priority { get; set; } = TicketPriority.Medium;
    public TicketStatus Status { get; set; } = TicketStatus.Open;
    
    // NOVO: Putanja do prilagđene slike/snimka ekrana
    public string? ImagePath { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime CreatedAtLocal => CreatedAtUtc.ToLocalTime();
    public DateTime? UpdatedAtUtc { get; set; }
    public DateTime? UpdatedAtLocal => UpdatedAtUtc?.ToLocalTime();
    public DateTime? ResolvedAtUtc { get; set; }
    public DateTime? ResolvedAtLocal => ResolvedAtUtc?.ToLocalTime();
    public bool IsArchived { get; set; }
    public DateTime? ArchivedAtUtc { get; set; }
    public DateTime? ArchivedAtLocal => ArchivedAtUtc?.ToLocalTime();
    
    public int CreatedByUserId { get; set; }
    public User CreatedByUser { get; set; } = null!;
    public int? AssignedAgentId { get; set; }
    public User? AssignedAgent { get; set; }
    public int? AssetId { get; set; }
    public CompanyAsset? Asset { get; set; }
    
    public ICollection<TicketComment> Comments { get; set; } = new List<TicketComment>();
    public ICollection<TicketWorkLog> WorkLogs { get; set; } = new List<TicketWorkLog>();

    // Helper vlasništvo za zaključavanje izmjena na UI
    public bool IsReadOnly => IsArchived || Status == TicketStatus.Resolved || Status == TicketStatus.Closed;
}
