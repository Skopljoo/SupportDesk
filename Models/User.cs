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
    
    // Matični broj i Broj ugovora za profil
    [MaxLength(20)] public string PersonalIdNumber { get; set; } = string.Empty; // JMBG
    [MaxLength(50)] public string ContractNumber { get; set; } = string.Empty;    // Broj ugovora

    public int? CustomRoleId { get; set; }
    public CustomRole? CustomRole { get; set; }

    public bool IsApproved { get; set; }
    public bool IsActive { get; set; } = true;
    public string ApprovalStatus => !IsActive ? "Deaktiviran" : (IsApproved ? "Odobren" : "Čeka odobrenje");
    public string Initials => string.Join("", FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(s => s[0])).ToUpper();
    public string RoleName => CustomRole?.Name ?? Role.ToString();
    public string DisplayNameWithDept => $"{FullName} ({Department} - {RoleName})";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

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