using System.ComponentModel.DataAnnotations;

namespace TicketSistemApp.Models;

public class User
{
    public int Id { get; set; }
    [Required, MaxLength(150)] public string FullName { get; set; } = string.Empty;
    [Required, MaxLength(200)] public string Email { get; set; } = string.Empty;
    [Required] public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Employee;
    [Required, MaxLength(100)] public string Department { get; set; } = "Neraspoređen";
    
    // NOVO: Matični broj i Broj ugovora za profil
    [MaxLength(20)] public string PersonalIdNumber { get; set; } = string.Empty; // JMBG
    [MaxLength(50)] public string ContractNumber { get; set; } = string.Empty;    // Broj ugovora

    public bool IsApproved { get; set; }
    public bool IsActive { get; set; } = true;
    public string ApprovalStatus => !IsActive ? "Deaktiviran" : (IsApproved ? "Odobren" : "Čeka odobrenje");
    public string Initials => string.Join("", FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(s => s[0])).ToUpper();
    public string DisplayNameWithDept => $"{FullName} ({Department} - {Role})";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    
    public ICollection<Ticket> CreatedTickets { get; set; } = new List<Ticket>();
    public ICollection<Ticket> AssignedTickets { get; set; } = new List<Ticket>();
    public ICollection<TicketComment> Comments { get; set; } = new List<TicketComment>();
    public ICollection<TicketWorkLog> WorkLogs { get; set; } = new List<TicketWorkLog>();
    public ICollection<CompanyAsset> Assets { get; set; } = new List<CompanyAsset>();
}