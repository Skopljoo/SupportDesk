using System.ComponentModel.DataAnnotations;

namespace TicketSistemApp.Models;

public class CustomRole
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    public bool IsSystemRole { get; set; } = false;

    // Granularne permisije (na kvačicu / checkbox)
    public bool CanViewAllTickets { get; set; } = true;
    public bool CanClaimAndEditTickets { get; set; } = true;
    public bool CanAddWorkLogs { get; set; } = true;
    public bool CanPostComments { get; set; } = true;
    public bool CanManageAssets { get; set; } = true;
    public bool CanManageUsers { get; set; } = false;
    public bool CanViewDepartments { get; set; } = false;
    public bool CanViewReports { get; set; } = false;
    public bool CanManageRoles { get; set; } = false;
    public bool CanDeleteRecords { get; set; } = false;

    public ICollection<User> Users { get; set; } = new List<User>();

    public bool IsSuperAdminRole => Name.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase);
    public bool CanBeDeleted => !IsSuperAdminRole;
    public bool CanEditName => !IsSuperAdminRole;
    public string RoleTypeDisplay => IsSuperAdminRole ? "Zaštićena sistemska uloga (SuperAdmin)" : (IsSystemRole ? "Osnovna uloga" : "Prilagođena uloga");
    public int ActivePermissionsCount =>
        (CanViewAllTickets ? 1 : 0) +
        (CanClaimAndEditTickets ? 1 : 0) +
        (CanAddWorkLogs ? 1 : 0) +
        (CanPostComments ? 1 : 0) +
        (CanManageAssets ? 1 : 0) +
        (CanManageUsers ? 1 : 0) +
        (CanViewDepartments ? 1 : 0) +
        (CanViewReports ? 1 : 0) +
        (CanManageRoles ? 1 : 0) +
        (CanDeleteRecords ? 1 : 0);
}
