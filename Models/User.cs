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
    
    // Matični broj, Ugovor, Telefon, Pozicija i Profil
    [MaxLength(20)] public string PersonalIdNumber { get; set; } = string.Empty; // JMBG
    [MaxLength(50)] public string ContractNumber { get; set; } = string.Empty;    // Broj ugovora
    [MaxLength(50)] public string PhoneNumber { get; set; } = string.Empty;       // Broj telefona
    [MaxLength(100)] public string JobTitle { get; set; } = string.Empty;         // Pozicija / Naziv radnog mjesta
    [MaxLength(500)] public string Bio { get; set; } = string.Empty;              // O meni / Kratak opis
    [MaxLength(500)] public string ProfilePicturePath { get; set; } = string.Empty; // Putanja do profilne slike

    public int? CustomRoleId { get; set; }
    public CustomRole? CustomRole { get; set; }

    public bool IsApproved { get; set; }
    public bool IsActive { get; set; } = true;
    public string ApprovalStatus => !IsActive ? "Deaktiviran" : (IsApproved ? "Odobren" : "Čeka odobrenje");
    public string Initials => string.Join("", FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(s => s[0])).ToUpper();
    public string RoleName => CustomRole?.Name ?? Role.ToString();
    public string DisplayTitle => string.IsNullOrWhiteSpace(JobTitle) ? RoleName : $"{JobTitle} ({RoleName})";
    public string DisplayNameWithDept => $"{FullName} ({Department} - {RoleName})";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? LastActiveAtUtc { get; set; }
    public bool IsOnline => LastActiveAtUtc.HasValue && (DateTime.UtcNow - LastActiveAtUtc.Value).TotalMinutes < 3;
    public string OnlineStatusDisplay => IsOnline ? "Online" : (LastActiveAtUtc.HasValue ? $"Zadnji put viđen: {LastActiveAtUtc.Value.ToLocalTime():HH:mm}" : "Offline");

    // Granularne dinamičke permisije
    public bool CanViewAllTickets => CustomRole != null ? CustomRole.CanViewAllTickets : (Role != UserRole.Employee);
    public bool CanClaimAndEditTickets => CustomRole != null ? CustomRole.CanClaimAndEditTickets : (Role != UserRole.Employee);
    public bool CanWorkTickets => CanClaimAndEditTickets;
    public bool CanAddWorkLogs => CustomRole != null ? CustomRole.CanAddWorkLogs : (Role != UserRole.Employee);
    public bool CanPostComments => CustomRole != null ? CustomRole.CanPostComments : true;
    public bool CanManageAssets => CustomRole != null ? CustomRole.CanManageAssets : (Role == UserRole.SuperAdmin || Role == UserRole.Agent);
    public bool CanManageUsers => CustomRole != null ? CustomRole.CanManageUsers : (Role == UserRole.SuperAdmin);
    public bool CanViewDepartments => CustomRole != null ? CustomRole.CanViewDepartments : (Role == UserRole.SuperAdmin);
    public bool CanViewReports => CustomRole != null ? CustomRole.CanViewReports : (Role == UserRole.SuperAdmin || Role == UserRole.Agent);
    public bool CanManageRoles => CustomRole != null ? CustomRole.CanManageRoles : (Role == UserRole.SuperAdmin);
    public bool CanDeleteRecords => CustomRole != null ? CustomRole.CanDeleteRecords : (Role == UserRole.SuperAdmin);
    
    public ICollection<Ticket> CreatedTickets { get; set; } = new List<Ticket>();
    public ICollection<Ticket> AssignedTickets { get; set; } = new List<Ticket>();
    public ICollection<TicketComment> Comments { get; set; } = new List<TicketComment>();
    public ICollection<TicketWorkLog> WorkLogs { get; set; } = new List<TicketWorkLog>();
    public ICollection<CompanyAsset> Assets { get; set; } = new List<CompanyAsset>();
}