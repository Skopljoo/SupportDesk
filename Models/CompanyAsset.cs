using System.ComponentModel.DataAnnotations;

namespace TicketSistemApp.Models;

public class CompanyAsset
{
    public int Id { get; set; }
    [Required, MaxLength(50)] public string AssetTag { get; set; } = string.Empty; // npr. LAP-IT-014
    [Required, MaxLength(150)] public string Name { get; set; } = string.Empty;
    [MaxLength(100)] public string Department { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public int? AssignedUserId { get; set; }
    public User? AssignedUser { get; set; }
    public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();

    public bool IsAssigned => AssignedUserId != null;
    public string StatusDisplay => IsAssigned ? $"Zadužen: {AssignedUser?.FullName ?? "Korisnik"}" : "📦 Slobodno u skladištu";
    public string AssignedUserName => AssignedUser?.FullName ?? "Nije zaduženo (Slobodno)";
}
