using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Avalonia;
using Avalonia.Styling;
using Avalonia.Threading;
using Microsoft.EntityFrameworkCore;
using TicketSistemApp.Data;
using TicketSistemApp.Models;
using TicketSistemApp.Security;
using TicketSistemApp.Services;

namespace TicketSistemApp.ViewModels;

public enum AppPage { Login, Register, Dashboard, Users, Assets, Department, Statistics, Roles, Settings, Employee, Chat, Archive, Profile }

public class ChatMessageItem
{
    public string SenderName { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public DateTime CreatedAtUtc { get; init; }
    public DateTime CreatedAtLocal => CreatedAtUtc.ToLocalTime();
    public string TimeDisplay => CreatedAtLocal.ToString("HH:mm");
    public string FullTimeDisplay => CreatedAtLocal.ToString("dd.MM.yyyy HH:mm");
    public bool IsMine { get; init; }
    public string Initials => string.Join("", SenderName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(s => s[0])).ToUpper();
}

public class DepartmentStat
{
    public string Name { get; set; } = string.Empty;
    public int EmployeeCount { get; set; }
    public int ActiveTicketsCount { get; set; }
}

public class ArchiveMonthOption
{
    public int Year { get; init; }
    public int Month { get; init; }
    public string Label => new DateTime(Year, Month, 1).ToString("MMMM yyyy", new System.Globalization.CultureInfo("bs-BA"));
}

public partial class MainWindowViewModel : ObservableObject
{
    private readonly AppDbContext _db = new();
    private readonly ReportService _reportService;
    private readonly DispatcherTimer _autoRefreshTimer;
    private bool _isAutoRefreshing;

    public MainWindowViewModel()
    {
        _reportService = new ReportService(_db);
        _autoRefreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        _autoRefreshTimer.Tick += AutoRefreshTimer_Tick;
        InitializeDepartments();
    }

    public ObservableCollection<Ticket> Tickets { get; } = [];
    public ObservableCollection<TicketComment> SelectedTicketComments { get; } = [];
    public ObservableCollection<TicketWorkLog> SelectedTicketWorkLogs { get; } = [];
    public ObservableCollection<User> Users { get; } = [];
    public ObservableCollection<User> FilteredUsers { get; } = [];
    public ObservableCollection<CompanyAsset> SelectedUserAssets { get; } = [];
    public ObservableCollection<CompanyAsset> AvailableAssets { get; } = [];
    public ObservableCollection<CompanyAsset> AssetsList { get; } = [];
    public ObservableCollection<CompanyAsset> FilteredAssetsList { get; } = [];
    public ObservableCollection<CustomRole> RolesList { get; } = [];
    public ObservableCollection<DepartmentStat> DepartmentStats { get; } = [];
    public ObservableCollection<User> DepartmentUsers { get; } = [];
    public ObservableCollection<AdminMonthlyStatistic> MonthlyAgentStats { get; } = [];
    public ObservableCollection<CategoryStatistic> CategoryStats { get; } = [];
    public ObservableCollection<ChatMessageItem> ChatMessages { get; } = [];
    public ObservableCollection<User> ChatContacts { get; } = [];
    public ObservableCollection<User> AllCompanyUsers { get; } = [];
    public ObservableCollection<User> FilteredCompanyUsers { get; } = [];
    public ObservableCollection<ChatConversation> IncomingChatRequests { get; } = [];
    public ObservableCollection<ChatConversation> OutgoingChatRequests { get; } = [];
    public ObservableCollection<Ticket> ArchivedTickets { get; } = [];
    public ObservableCollection<ArchiveMonthOption> ArchiveMonths { get; } = [];

    public Array Statuses { get; } = Enum.GetValues<TicketStatus>();
    public Array Roles { get; } = Enum.GetValues<UserRole>();
    public Array Priorities { get; } = Enum.GetValues<TicketPriority>();
    public ObservableCollection<string> Departments { get; } = [];
    public ObservableCollection<string> AssetDepartments { get; } = [];
    public string[] AssetStatuses { get; } = ["Svi statusi", "Slobodno u skladištu", "Zaduženo kod zaposlenika"];
    public string[] Categories { get; } = ["Hardver", "Softver", "Mreža", "Pristup i nalozi", "Email i komunikacija", "Oprema i periferija", "Drugo"];

    [ObservableProperty] private AppPage currentPage = AppPage.Login;
    private AppPage _previousPage = AppPage.Dashboard;
    [ObservableProperty] private User? currentUser;

    // Auth
    [ObservableProperty] private string loginEmail = string.Empty;
    [ObservableProperty] private string loginPassword = string.Empty;
    [ObservableProperty] private string registerName = string.Empty;
    [ObservableProperty] private string registerEmail = string.Empty;
    [ObservableProperty] private string registerPassword = string.Empty;
    [ObservableProperty] private string registerDepartment = "IT";
    [ObservableProperty] private string registerPhoneNumber = string.Empty;
    [ObservableProperty] private string registerJobTitle = string.Empty;
    [ObservableProperty] private string registerPersonalIdNumber = string.Empty;
    [ObservableProperty] private string registerContractNumber = string.Empty;
    [ObservableProperty] private string registerBio = string.Empty;
    [ObservableProperty] private string authMessage = "Prijavite se za pristup internom sistemu podrške.";

    // Support Online Status
    [ObservableProperty] private bool isSupportOnline;
    [ObservableProperty] private string supportStatusText = "Učitavanje statusa podrške...";

    // Tickets
    [ObservableProperty] private string searchText = string.Empty;
    [ObservableProperty] private TicketStatus? selectedStatus;
    [ObservableProperty] private TicketPriority? selectedPriority;
    [ObservableProperty] private Ticket? selectedTicket;
    [ObservableProperty] private TicketStatus selectedTicketStatus;
    [ObservableProperty] private string newComment = string.Empty;
    [ObservableProperty] private string feedbackMessage = "Odaberite stavku za detalje i rad.";
    [ObservableProperty] private bool showExtraStatistics;

    // Stat KPI
    [ObservableProperty] private int openCount;
    [ObservableProperty] private int inProgressCount;
    [ObservableProperty] private int resolvedThisMonth;
    [ObservableProperty] private int totalTicketsCount;
    [ObservableProperty] private double averageResolutionHours;
    [ObservableProperty] private int repeatProblemCount;
    [ObservableProperty] private string topAgentName = "Niko";

    // User management & profile editing
    [ObservableProperty] private User? selectedUser;
    [ObservableProperty] private string userSearchText = string.Empty;
    [ObservableProperty] private UserRole selectedUserRole;
    [ObservableProperty] private CustomRole? selectedUserCustomRole;
    [ObservableProperty] private string selectedUserDepartment = "IT";
    [ObservableProperty] private string editPersonalIdNumber = string.Empty;
    [ObservableProperty] private string editContractNumber = string.Empty;
    [ObservableProperty] private string editPhoneNumber = string.Empty;
    [ObservableProperty] private string editJobTitle = string.Empty;
    [ObservableProperty] private string editBio = string.Empty;
    [ObservableProperty] private int selectedUserTicketCount;
    [ObservableProperty] private int selectedUserOpenTicketCount;
    [ObservableProperty] private int selectedUserResolvedTicketCount;
    [ObservableProperty] private decimal selectedUserWorkHours;
    [ObservableProperty] private string selectedUserIssueHistory = "Odaberite korisnika za pregled historije.";
    [ObservableProperty] private string selectedUserRecommendation = "";
    [ObservableProperty] private CompanyAsset? selectedAssetToAdd;

    // Dedicated Asset Management Properties
    [ObservableProperty] private string assetSearchText = string.Empty;
    [ObservableProperty] private string selectedAssetStatusFilter = "Svi statusi";
    [ObservableProperty] private string selectedAssetDepartmentFilter = "Svi odjeli";
    [ObservableProperty] private CompanyAsset? selectedAsset;
    [ObservableProperty] private User? selectedAssetAssignee;
    [ObservableProperty] private string newAssetTag = string.Empty;
    [ObservableProperty] private string newAssetName = string.Empty;
    [ObservableProperty] private string newAssetDepartment = "IT";
    [ObservableProperty] private User? newAssetAssignUser;
    [ObservableProperty] private int totalAssetsCount;
    [ObservableProperty] private int availableAssetsCount;
    [ObservableProperty] private int assignedAssetsCount;

    // Dedicated Role & Permissions (RBAC) Management Properties
    [ObservableProperty] private CustomRole? selectedRole;
    [ObservableProperty] private string editRoleName = string.Empty;
    [ObservableProperty] private string editRoleDescription = string.Empty;
    [ObservableProperty] private bool permCanViewAllTickets;
    [ObservableProperty] private bool permCanClaimAndEditTickets;
    [ObservableProperty] private bool permCanAddWorkLogs;
    [ObservableProperty] private bool permCanPostComments;
    [ObservableProperty] private bool permCanManageAssets;
    [ObservableProperty] private bool permCanManageUsers;
    [ObservableProperty] private bool permCanViewDepartments;
    [ObservableProperty] private bool permCanViewReports;
    [ObservableProperty] private bool permCanManageRoles;
    [ObservableProperty] private bool permCanDeleteRecords;
    [ObservableProperty] private string newRoleName = string.Empty;
    [ObservableProperty] private string newRoleDescription = string.Empty;

    // Departments
    [ObservableProperty] private string selectedDepartment = "IT";
    [ObservableProperty] private DepartmentStat? selectedDepartmentStat;
    [ObservableProperty] private string newDepartmentInput = string.Empty;
    [ObservableProperty] private string departmentActionFeedback = string.Empty;

    // Employee creation & details
    [ObservableProperty] private string employeeTicketTitle = string.Empty;
    [ObservableProperty] private string employeeTicketDescription = string.Empty;
    [ObservableProperty] private string employeeTicketCategory = "Softver";
    [ObservableProperty] private TicketPriority employeeTicketPriority = TicketPriority.Medium;
    [ObservableProperty] private Ticket? selectedEmployeeTicket;
    [ObservableProperty] private string employeeNewComment = string.Empty;

    // Direktni chat sa IT podrškom i korisnicima
    [ObservableProperty] private User? selectedChatContact;
    [ObservableProperty] private string chatDraft = string.Empty;
    [ObservableProperty] private string chatStatusMessage = "Odaberite razgovor ili pošaljite poruku.";
    [ObservableProperty] private string chatSearchQuery = string.Empty;
    [ObservableProperty] private bool canChatWithSelectedUser;
    [ObservableProperty] private bool isChatRequestPendingSent;
    [ObservableProperty] private bool isChatRequestPendingReceived;
    [ObservableProperty] private ChatConversation? pendingIncomingForSelected;
    [ObservableProperty] private int incomingRequestsCount;

    // Arhiva tiketa
    [ObservableProperty] private ArchiveMonthOption? selectedArchiveMonth;
    [ObservableProperty] private int archiveTicketsCount;
    [ObservableProperty] private int archiveResolvedCount;
    [ObservableProperty] private double archiveAverageResolutionHours;

    // Theme & Settings
    [ObservableProperty] private bool isDarkMode;
    [ObservableProperty] private string settingsMessage = "Svijetla tema je aktivna.";
    [ObservableProperty] private string changePasswordCurrent = string.Empty;
    [ObservableProperty] private string changePasswordNew = string.Empty;
    [ObservableProperty] private string changePasswordConfirm = string.Empty;
    [ObservableProperty] private string changePasswordFeedback = string.Empty;
    [ObservableProperty] private int autoRefreshIntervalSeconds = 5;
    [ObservableProperty] private bool enableSoundNotifications = true;
    [ObservableProperty] private bool autoScrollChat = true;
    [ObservableProperty] private string detectedTimeZone = TimeZoneInfo.Local.DisplayName;
    [ObservableProperty] private string systemLocalTime = DateTime.Now.ToString("dd.MM.yyyy HH:mm");

    // User Profile
    [ObservableProperty] private string profileFullName = string.Empty;
    [ObservableProperty] private string profileEmail = string.Empty;
    [ObservableProperty] private string profilePhoneNumber = string.Empty;
    [ObservableProperty] private string profileJobTitle = string.Empty;
    [ObservableProperty] private string profileDepartment = "IT";
    [ObservableProperty] private string profilePersonalIdNumber = string.Empty;
    [ObservableProperty] private string profileContractNumber = string.Empty;
    [ObservableProperty] private string profileBio = string.Empty;
    [ObservableProperty] private string profileFeedbackMessage = string.Empty;
    [ObservableProperty] private int profileTicketsCount;
    [ObservableProperty] private int profileAssetsCount;
    [ObservableProperty] private string profileJoinedDateDisplay = string.Empty;

    // Navigation Flags
    public bool IsLoginPage => CurrentPage == AppPage.Login;
    public bool IsRegisterPage => CurrentPage == AppPage.Register;
    public bool IsDashboardPage => CurrentPage == AppPage.Dashboard;
    public bool IsUsersPage => CurrentPage == AppPage.Users;
    public bool IsAssetsPage => CurrentPage == AppPage.Assets;
    public bool IsDepartmentPage => CurrentPage == AppPage.Department;
    public bool IsStatisticsPage => CurrentPage == AppPage.Statistics;
    public bool IsRolesPage => CurrentPage == AppPage.Roles;
    public bool IsSettingsPage => CurrentPage == AppPage.Settings;
    public bool IsEmployeePage => CurrentPage == AppPage.Employee;
    public bool IsChatPage => CurrentPage == AppPage.Chat;
    public bool IsArchivePage => CurrentPage == AppPage.Archive;
    public bool IsProfilePage => CurrentPage == AppPage.Profile;

    // Granular User Permission Getters
    public bool IsSuperAdmin => CurrentUser?.Role == UserRole.SuperAdmin || (CurrentUser?.CanManageRoles ?? false);
    public bool CanWorkTickets => CurrentUser?.CanClaimAndEditTickets ?? false;
    public bool CanViewAllTickets => CurrentUser?.CanViewAllTickets ?? false;
    public bool CanAddWorkLogs => CurrentUser?.CanAddWorkLogs ?? false;
    public bool CanManageAssets => CurrentUser?.CanManageAssets ?? false;
    public bool CanManageUsers => CurrentUser?.CanManageUsers ?? false;
    public bool CanViewDepartments => CurrentUser?.CanViewDepartments ?? false;
    public bool CanViewReports => CurrentUser?.CanViewReports ?? false;
    public bool CanManageRoles => CurrentUser?.CanManageRoles ?? false;
    public bool CanDeleteRecords => CurrentUser?.CanDeleteRecords ?? false;
    public bool IsEmployee => !CanViewAllTickets && !CanWorkTickets;
    public bool CanMonitorSupportChat => CanViewAllTickets || CanManageUsers;
    public bool CanArchiveTickets => IsSuperAdmin;

    public bool IsTicketReadOnly => SelectedTicket?.IsReadOnly ?? false;
    public bool CanEditSelectedTicket => CanWorkTickets && !IsTicketReadOnly;

    partial void OnCurrentPageChanged(AppPage value)
    {
        OnPropertyChanged(nameof(IsLoginPage));
        OnPropertyChanged(nameof(IsRegisterPage));
        OnPropertyChanged(nameof(IsDashboardPage));
        OnPropertyChanged(nameof(IsUsersPage)); 
        OnPropertyChanged(nameof(IsAssetsPage));
        OnPropertyChanged(nameof(IsDepartmentPage));
        OnPropertyChanged(nameof(IsStatisticsPage));
        OnPropertyChanged(nameof(IsRolesPage));
        OnPropertyChanged(nameof(IsSettingsPage));
        OnPropertyChanged(nameof(IsEmployeePage));
        OnPropertyChanged(nameof(IsChatPage));
        OnPropertyChanged(nameof(IsArchivePage));
        OnPropertyChanged(nameof(IsProfilePage));
    }

    partial void OnCurrentUserChanged(User? value)
    {
        OnPropertyChanged(nameof(IsSuperAdmin));
        OnPropertyChanged(nameof(CanWorkTickets));
        OnPropertyChanged(nameof(CanViewAllTickets));
        OnPropertyChanged(nameof(CanAddWorkLogs));
        OnPropertyChanged(nameof(CanManageAssets));
        OnPropertyChanged(nameof(CanManageUsers));
        OnPropertyChanged(nameof(CanViewDepartments));
        OnPropertyChanged(nameof(CanViewReports));
        OnPropertyChanged(nameof(CanManageRoles));
        OnPropertyChanged(nameof(CanDeleteRecords));
        OnPropertyChanged(nameof(IsEmployee));
        OnPropertyChanged(nameof(CanMonitorSupportChat));
        OnPropertyChanged(nameof(CanArchiveTickets));
    }

    partial void OnIsDarkModeChanged(bool value)
    {
        if (Application.Current is not null) 
            Application.Current.RequestedThemeVariant = value ? ThemeVariant.Dark : ThemeVariant.Light;
        SettingsMessage = value ? "Tamna tema je aktivna." : "Svijetla tema je aktivna.";
    }

    partial void OnSelectedTicketChanged(Ticket? value)
    {
        SelectedTicketStatus = value?.Status ?? TicketStatus.Open;
        OnPropertyChanged(nameof(IsTicketReadOnly));
        OnPropertyChanged(nameof(CanEditSelectedTicket));

        if (value is not null)
        {
            _ = LoadTicketDetailsAsync(value.Id);
        }
        else
        {
            SelectedTicketComments.Clear();
            SelectedTicketWorkLogs.Clear();
        }
    }

    partial void OnSelectedEmployeeTicketChanged(Ticket? value)
    {
        if (value is not null)
        {
            _ = LoadTicketDetailsAsync(value.Id);
        }
    }

    partial void OnSelectedChatContactChanged(User? value)
    {
        if (value is not null && IsChatPage)
            _ = LoadChatMessagesAsync();
    }

    partial void OnSelectedArchiveMonthChanged(ArchiveMonthOption? value)
    {
        if (value is not null && IsArchivePage)
            _ = LoadArchiveAsync();
    }

    partial void OnSelectedUserChanged(User? value)
    {
        if (value is null) return;
        SelectedUserRole = value.Role; 
        SelectedUserDepartment = value.Department;
        SelectedUserCustomRole = RolesList.FirstOrDefault(r => r.Id == value.CustomRoleId);
        EditPersonalIdNumber = value.PersonalIdNumber;
        EditContractNumber = value.ContractNumber;
        EditPhoneNumber = value.PhoneNumber;
        EditJobTitle = value.JobTitle;
        EditBio = value.Bio;

        if (CanWorkTickets || CanManageUsers)
        {
            _ = LoadSelectedUserInsightsAsync(value.Id);
        }
        else
        {
            SelectedUserIssueHistory = "Pristup historiji je ograničen na IT tim.";
            SelectedUserRecommendation = string.Empty;
        }
    }

    partial void OnSelectedAssetChanged(CompanyAsset? value)
    {
        if (value is not null)
        {
            SelectedAssetAssignee = Users.FirstOrDefault(u => u.Id == value.AssignedUserId);
        }
    }

    partial void OnSelectedRoleChanged(CustomRole? value)
    {
        if (value is null) return;
        EditRoleName = value.Name;
        EditRoleDescription = value.Description;
        PermCanViewAllTickets = value.CanViewAllTickets;
        PermCanClaimAndEditTickets = value.CanClaimAndEditTickets;
        PermCanAddWorkLogs = value.CanAddWorkLogs;
        PermCanPostComments = value.CanPostComments;
        PermCanManageAssets = value.CanManageAssets;
        PermCanManageUsers = value.CanManageUsers;
        PermCanViewDepartments = value.CanViewDepartments;
        PermCanViewReports = value.CanViewReports;
        PermCanManageRoles = value.CanManageRoles;
        PermCanDeleteRecords = value.CanDeleteRecords;
    }

    partial void OnUserSearchTextChanged(string value) => FilterUsers();
    partial void OnAssetSearchTextChanged(string value) => FilterAssets();
    partial void OnSelectedAssetStatusFilterChanged(string value) => FilterAssets();
    partial void OnSelectedAssetDepartmentFilterChanged(string value) => FilterAssets();
    partial void OnChatSearchQueryChanged(string value) => FilterCompanyUsers();

    partial void OnAutoRefreshIntervalSecondsChanged(int value)
    {
        _autoRefreshTimer.Interval = TimeSpan.FromSeconds(Math.Max(2, value));
        SettingsMessage = $"Interval automatskog osvježavanja je postavljen na {value}s.";
    }

    partial void OnSelectedDepartmentChanged(string value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            _ = LoadDepartmentUsersAsync(value);
    }

    private void InitializeDepartments()
    {
        var defaultDepts = new[] { "IT", "Finansije", "Ljudski resursi", "Prodaja", "Operacije", "Uprava / CEO", "Neraspoređen" };
        Departments.Clear();
        foreach (var d in defaultDepts) Departments.Add(d);
        AssetDepartments.Clear();
        AssetDepartments.Add("Svi odjeli");
        foreach (var d in defaultDepts) AssetDepartments.Add(d);
    }

    private async Task SyncDynamicDepartmentsAsync()
    {
        try
        {
            var userDepts = await _db.Users.Select(u => u.Department).Distinct().ToListAsync();
            var assetDepts = await _db.CompanyAssets.Select(a => a.Department).Distinct().ToListAsync();
            var all = userDepts.Concat(assetDepts).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().ToList();

            foreach (var dept in all)
            {
                if (!Departments.Contains(dept))
                {
                    Departments.Add(dept);
                    AssetDepartments.Add(dept);
                }
            }
        }
        catch { }
    }

    [RelayCommand]
    private void AddNewDepartment()
    {
        if (string.IsNullOrWhiteSpace(NewDepartmentInput))
        {
            DepartmentActionFeedback = "Unesite naziv novog odjela.";
            return;
        }

        var dept = NewDepartmentInput.Trim();
        if (Departments.Contains(dept, StringComparer.OrdinalIgnoreCase))
        {
            DepartmentActionFeedback = $"Odjel '{dept}' već postoji na listi.";
            return;
        }

        Departments.Add(dept);
        AssetDepartments.Add(dept);
        SelectedDepartment = dept;
        SelectedUserDepartment = dept;
        RegisterDepartment = dept;
        NewAssetDepartment = dept;
        NewDepartmentInput = string.Empty;
        DepartmentActionFeedback = $"Novi odjel '{dept}' je uspješno dodan u sistem!";
    }

    [RelayCommand]
    private async Task ChangePasswordAsync()
    {
        if (CurrentUser is null) return;

        if (string.IsNullOrWhiteSpace(ChangePasswordCurrent) ||
            string.IsNullOrWhiteSpace(ChangePasswordNew) ||
            string.IsNullOrWhiteSpace(ChangePasswordConfirm))
        {
            ChangePasswordFeedback = "Molimo popunite sva polja za promjenu lozinke.";
            return;
        }

        var dbUser = await _db.Users.FindAsync(CurrentUser.Id);
        if (dbUser is null) return;

        if (!PasswordHasher.Verify(ChangePasswordCurrent, dbUser.PasswordHash))
        {
            ChangePasswordFeedback = "Trenutna lozinka nije ispravna.";
            return;
        }

        if (ChangePasswordNew.Length < 8)
        {
            ChangePasswordFeedback = "Nova lozinka mora imati najmanje 8 znakova.";
            return;
        }

        if (ChangePasswordNew != ChangePasswordConfirm)
        {
            ChangePasswordFeedback = "Nova lozinka i potvrda lozinke se ne podudaraju.";
            return;
        }

        dbUser.PasswordHash = PasswordHasher.Hash(ChangePasswordNew);
        await _db.SaveChangesAsync();

        CurrentUser.PasswordHash = dbUser.PasswordHash;
        ChangePasswordCurrent = ChangePasswordNew = ChangePasswordConfirm = string.Empty;
        ChangePasswordFeedback = "Vaša lozinka je uspješno promijenjena!";
    }

    private async void AutoRefreshTimer_Tick(object? sender, EventArgs e)
    {
        if (_isAutoRefreshing || CurrentUser is null) return;
        _isAutoRefreshing = true;
        try
        {
            await CheckSupportOnlineStatusAsync();
            await RefreshCurrentUserAccessAsync();
            if (IsChatPage)
            {
                await LoadChatMessagesAsync();
                await LoadChatConversationsAsync();
            }
            else if (IsDashboardPage || IsEmployeePage)
            {
                await LoadTicketsAsync();
            }
            else if (IsUsersPage && CanManageUsers)
            {
                await LoadUsersAsync();
            }
            else if (IsAssetsPage && CanManageAssets)
            {
                await LoadAssetsAsync();
            }
            else if (IsArchivePage && CanArchiveTickets)
            {
                await LoadArchiveAsync();
            }
        }
        catch
        {
            // Sljedeći ciklus će ponovo pokušati učitati podatke ako je baza trenutno zauzeta.
        }
        finally
        {
            _isAutoRefreshing = false;
        }
    }

    private async Task CheckSupportOnlineStatusAsync()
    {
        if (CurrentUser is not null)
        {
            try
            {
                var user = await _db.Users.FindAsync(CurrentUser.Id);
                if (user != null)
                {
                    user.LastActiveAtUtc = DateTime.UtcNow;
                    await _db.SaveChangesAsync();
                }
            }
            catch { }
        }

        var threshold = DateTime.UtcNow.AddMinutes(-3);
        var activeAdmins = await _db.Users
            .Include(u => u.CustomRole)
            .Where(u => u.IsActive && u.IsApproved && (u.Role == UserRole.SuperAdmin || u.Role == UserRole.Agent || (u.CustomRole != null && (u.CustomRole.CanClaimAndEditTickets || u.CustomRole.CanViewAllTickets))))
            .Where(u => u.LastActiveAtUtc != null && u.LastActiveAtUtc >= threshold)
            .CountAsync();

        if (activeAdmins > 0)
        {
            IsSupportOnline = true;
            SupportStatusText = activeAdmins > 1 ? $"IT podrska je aktivna ({activeAdmins} agenta online)" : "IT podrska je aktivna (online)";
        }
        else
        {
            IsSupportOnline = false;
            SupportStatusText = "Trenutno nema nikoga za podrsku (IT podrska je offline)";
        }

        SystemLocalTime = DateTime.Now.ToString("dd.MM.yyyy HH:mm");
    }

    private async Task RefreshCurrentUserAccessAsync()
    {
        if (CurrentUser is null) return;

        var refreshedUser = await _db.Users
            .Include(u => u.CustomRole)
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == CurrentUser.Id);

        if (refreshedUser is null || !refreshedUser.IsActive || !refreshedUser.IsApproved)
        {
            Logout();
            return;
        }

        var previouslyEmployee = IsEmployee;
        CurrentUser = refreshedUser;
        if (previouslyEmployee && !IsEmployee && IsEmployeePage)
            CurrentPage = AppPage.Dashboard;
        else if (!previouslyEmployee && IsEmployee && IsDashboardPage)
            CurrentPage = AppPage.Employee;
    }

    private async Task LoadTicketDetailsAsync(int ticketId)
    {
        var comments = await _db.TicketComments
            .Include(c => c.Author)
            .Where(c => c.TicketId == ticketId)
            .OrderBy(c => c.CreatedAtUtc)
            .ToListAsync();

        SelectedTicketComments.Clear();
        foreach (var c in comments) SelectedTicketComments.Add(c);

        var logs = await _db.TicketWorkLogs
            .Include(w => w.Agent)
            .Where(w => w.TicketId == ticketId)
            .OrderByDescending(w => w.LoggedAtUtc)
            .ToListAsync();

        SelectedTicketWorkLogs.Clear();
        foreach (var l in logs) SelectedTicketWorkLogs.Add(l);
    }

    private async Task LoadArchiveAsync()
    {
        if (!CanArchiveTickets) return;

        var archivedQuery = _db.Tickets
            .Include(t => t.CreatedByUser)
            .Include(t => t.AssignedAgent)
            .Where(t => t.IsArchived);

        var monthOptions = await archivedQuery
            .Where(t => t.ArchivedAtUtc != null)
            .Select(t => new { t.ArchivedAtUtc!.Value.Year, t.ArchivedAtUtc!.Value.Month })
            .Distinct()
            .OrderByDescending(x => x.Year).ThenByDescending(x => x.Month)
            .ToListAsync();

        ArchiveMonths.Clear();
        foreach (var month in monthOptions)
            ArchiveMonths.Add(new ArchiveMonthOption { Year = month.Year, Month = month.Month });

        if (SelectedArchiveMonth is null || !ArchiveMonths.Any(m => m.Year == SelectedArchiveMonth.Year && m.Month == SelectedArchiveMonth.Month))
            SelectedArchiveMonth = ArchiveMonths.FirstOrDefault();

        if (SelectedArchiveMonth is null)
        {
            ArchivedTickets.Clear();
            ArchiveTicketsCount = ArchiveResolvedCount = 0;
            ArchiveAverageResolutionHours = 0;
            return;
        }

        var selected = SelectedArchiveMonth;
        var tickets = await archivedQuery
            .Where(t => t.ArchivedAtUtc!.Value.Year == selected.Year && t.ArchivedAtUtc!.Value.Month == selected.Month)
            .OrderByDescending(t => t.ArchivedAtUtc)
            .AsNoTracking()
            .ToListAsync();

        ArchivedTickets.Clear();
        foreach (var ticket in tickets) ArchivedTickets.Add(ticket);
        ArchiveTicketsCount = tickets.Count;
        ArchiveResolvedCount = tickets.Count(t => t.ResolvedAtUtc is not null || t.Status is TicketStatus.Resolved or TicketStatus.Closed);
        var completed = tickets.Where(t => t.ResolvedAtUtc is not null).ToList();
        ArchiveAverageResolutionHours = completed.Count == 0 ? 0 : Math.Round(completed.Average(t => (t.ResolvedAtUtc!.Value - t.CreatedAtUtc).TotalHours), 1);
    }

    // ==================== CHAT SYSTEM WITH REQUESTS & USER SEARCH ====================

    private void FilterCompanyUsers()
    {
        var term = ChatSearchQuery.Trim();
        var result = string.IsNullOrWhiteSpace(term)
            ? AllCompanyUsers.Where(u => u.Id != CurrentUser?.Id)
            : AllCompanyUsers.Where(u => u.Id != CurrentUser?.Id &&
                (u.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                 u.Department.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                 u.RoleName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                 u.Email.Contains(term, StringComparison.OrdinalIgnoreCase)));

        FilteredCompanyUsers.Clear();
        foreach (var u in result) FilteredCompanyUsers.Add(u);
    }

    private async Task LoadAllCompanyUsersAsync()
    {
        var all = await _db.Users
            .Include(u => u.CustomRole)
            .Where(u => u.IsApproved && u.IsActive)
            .OrderBy(u => u.FullName)
            .AsNoTracking()
            .ToListAsync();

        AllCompanyUsers.Clear();
        foreach (var u in all) AllCompanyUsers.Add(u);
        FilterCompanyUsers();
    }

    private async Task LoadChatConversationsAsync()
    {
        if (CurrentUser is null) return;

        var convs = await _db.ChatConversations
            .Include(c => c.Initiator).ThenInclude(u => u.CustomRole)
            .Include(c => c.Receiver).ThenInclude(u => u.CustomRole)
            .Where(c => c.InitiatorId == CurrentUser.Id || c.ReceiverId == CurrentUser.Id)
            .OrderByDescending(c => c.CreatedAtUtc)
            .ToListAsync();

        IncomingChatRequests.Clear();
        OutgoingChatRequests.Clear();
        ChatContacts.Clear();

        foreach (var c in convs)
        {
            if (c.ReceiverId == CurrentUser.Id && c.Status == "Pending")
            {
                IncomingChatRequests.Add(c);
            }
            else if (c.InitiatorId == CurrentUser.Id && c.Status == "Pending")
            {
                OutgoingChatRequests.Add(c);
            }
            else if (c.Status == "Accepted")
            {
                var otherUser = c.InitiatorId == CurrentUser.Id ? c.Receiver : c.Initiator;
                if (!ChatContacts.Any(u => u.Id == otherUser.Id))
                    ChatContacts.Add(otherUser);
            }
        }

        IncomingRequestsCount = IncomingChatRequests.Count;

        // Za SuperAdmina/IT Support prikazati sve aktivne korisnike u listi za monitoring
        if (CanMonitorSupportChat)
        {
            var otherUsers = await _db.Users
                .Include(u => u.CustomRole)
                .Where(u => u.Id != CurrentUser.Id && u.IsActive && u.IsApproved)
                .ToListAsync();

            foreach (var u in otherUsers)
            {
                if (!ChatContacts.Any(c => c.Id == u.Id))
                    ChatContacts.Add(u);
            }
        }
        else
        {
            // Za obične korisnike, obezbijediti da IT support osoblje bude dostupno u kontaktima
            var supportUsers = await _db.Users
                .Include(u => u.CustomRole)
                .Where(u => u.Id != CurrentUser.Id && u.IsActive && u.IsApproved && (u.Role == UserRole.SuperAdmin || u.Role == UserRole.Agent || (u.CustomRole != null && u.CustomRole.CanClaimAndEditTickets)))
                .ToListAsync();

            foreach (var su in supportUsers)
            {
                if (!ChatContacts.Any(c => c.Id == su.Id))
                    ChatContacts.Add(su);
            }
        }

        await CheckConversationStatusForSelectedContactAsync();
    }

    private async Task CheckConversationStatusForSelectedContactAsync()
    {
        if (CurrentUser is null || SelectedChatContact is null)
        {
            CanChatWithSelectedUser = false;
            IsChatRequestPendingSent = false;
            IsChatRequestPendingReceived = false;
            PendingIncomingForSelected = null;
            ChatStatusMessage = "Odaberite razgovor ili pošaljite zahtjev.";
            return;
        }

        if (CanMonitorSupportChat)
        {
            CanChatWithSelectedUser = true;
            IsChatRequestPendingSent = false;
            IsChatRequestPendingReceived = false;
            PendingIncomingForSelected = null;
            ChatStatusMessage = $"Razgovor sa korisnikom: {SelectedChatContact.FullName}";
            return;
        }

        var conv = await _db.ChatConversations
            .FirstOrDefaultAsync(c => (c.InitiatorId == CurrentUser.Id && c.ReceiverId == SelectedChatContact.Id) ||
                                      (c.InitiatorId == SelectedChatContact.Id && c.ReceiverId == CurrentUser.Id));

        if (conv is null)
        {
            CanChatWithSelectedUser = false;
            IsChatRequestPendingSent = false;
            IsChatRequestPendingReceived = false;
            PendingIncomingForSelected = null;
            ChatStatusMessage = $"Pošaljite zahtjev za razgovor korisniku '{SelectedChatContact.FullName}' kako biste započeli dopisivanje.";
        }
        else if (conv.Status == "Accepted")
        {
            CanChatWithSelectedUser = true;
            IsChatRequestPendingSent = false;
            IsChatRequestPendingReceived = false;
            PendingIncomingForSelected = null;
            ChatStatusMessage = $"Zahtjev je prihvaćen. Možete razmjenjivati poruke sa '{SelectedChatContact.FullName}'.";
        }
        else if (conv.Status == "Pending" && conv.InitiatorId == CurrentUser.Id)
        {
            CanChatWithSelectedUser = false;
            IsChatRequestPendingSent = true;
            IsChatRequestPendingReceived = false;
            PendingIncomingForSelected = null;
            ChatStatusMessage = $"Zahtjev za razgovor poslan korisniku '{SelectedChatContact.FullName}'. Čeka se prihvatanje.";
        }
        else if (conv.Status == "Pending" && conv.ReceiverId == CurrentUser.Id)
        {
            CanChatWithSelectedUser = false;
            IsChatRequestPendingSent = false;
            IsChatRequestPendingReceived = true;
            PendingIncomingForSelected = conv;
            ChatStatusMessage = $"Korisnik '{SelectedChatContact.FullName}' vam je poslao/la zahtjev za razgovor. Kliknite 'Prihvati zahtjev'.";
        }
        else
        {
            CanChatWithSelectedUser = false;
            IsChatRequestPendingSent = false;
            IsChatRequestPendingReceived = false;
            PendingIncomingForSelected = null;
            ChatStatusMessage = $"Zahtjev za razgovor sa '{SelectedChatContact.FullName}' je odbijen.";
        }
    }

    [RelayCommand]
    private async Task SelectChatContactAsync(User? contact)
    {
        if (contact is null) return;
        SelectedChatContact = contact;
        await CheckConversationStatusForSelectedContactAsync();
        await LoadChatMessagesAsync();
    }

    [RelayCommand]
    private async Task SendChatRequestAsync(User? targetUser)
    {
        if (CurrentUser is null || targetUser is null || targetUser.Id == CurrentUser.Id) return;

        var existing = await _db.ChatConversations
            .FirstOrDefaultAsync(c => (c.InitiatorId == CurrentUser.Id && c.ReceiverId == targetUser.Id) ||
                                      (c.InitiatorId == targetUser.Id && c.ReceiverId == CurrentUser.Id));

        if (existing is not null)
        {
            if (existing.Status == "Rejected")
            {
                existing.Status = "Pending";
                existing.InitiatorId = CurrentUser.Id;
                existing.ReceiverId = targetUser.Id;
                existing.CreatedAtUtc = DateTime.UtcNow;
                existing.RespondedAtUtc = null;
                await _db.SaveChangesAsync();
                ChatStatusMessage = $"Zahtjev za razgovor je ponovo poslan korisniku '{targetUser.FullName}'.";
            }
            else if (existing.Status == "Pending")
            {
                ChatStatusMessage = $"Zahtjev za razgovor je već na čekanju za korisnika '{targetUser.FullName}'.";
            }
            else
            {
                ChatStatusMessage = $"Zahtjev sa korisnikom '{targetUser.FullName}' je već prihvaćen.";
            }
        }
        else
        {
            _db.ChatConversations.Add(new ChatConversation
            {
                InitiatorId = CurrentUser.Id,
                ReceiverId = targetUser.Id,
                Status = "Pending",
                CreatedAtUtc = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
            ChatStatusMessage = $"Zahtjev za razgovor je uspješno poslan korisniku '{targetUser.FullName}'!";
        }

        SelectedChatContact = targetUser;
        await LoadChatConversationsAsync();
        await LoadChatMessagesAsync();
    }

    [RelayCommand]
    private async Task AcceptChatRequestAsync(int conversationId)
    {
        var conv = await _db.ChatConversations.Include(c => c.Initiator).FirstOrDefaultAsync(c => c.Id == conversationId);
        if (conv is null) return;

        conv.Status = "Accepted";
        conv.RespondedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var initiator = Users.FirstOrDefault(u => u.Id == conv.InitiatorId) ?? conv.Initiator;
        SelectedChatContact = initiator;
        await LoadChatConversationsAsync();
        await LoadChatMessagesAsync();
    }

    [RelayCommand]
    private async Task RejectChatRequestAsync(int conversationId)
    {
        var conv = await _db.ChatConversations.FindAsync(conversationId);
        if (conv is null) return;

        conv.Status = "Rejected";
        conv.RespondedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await LoadChatConversationsAsync();
        await CheckConversationStatusForSelectedContactAsync();
    }

    private async Task LoadChatMessagesAsync()
    {
        if (CurrentUser is null) return;

        var participantId = SelectedChatContact?.Id;
        if (participantId is null)
        {
            ChatMessages.Clear();
            return;
        }

        var messages = await _db.SupportChatMessages
            .Include(m => m.Sender)
            .Where(m => (m.SenderId == CurrentUser.Id && m.RecipientId == participantId) ||
                        (m.SenderId == participantId && m.RecipientId == CurrentUser.Id))
            .OrderBy(m => m.CreatedAtUtc)
            .AsNoTracking()
            .ToListAsync();

        ChatMessages.Clear();
        foreach (var message in messages)
        {
            ChatMessages.Add(new ChatMessageItem
            {
                SenderName = message.Sender.FullName,
                Content = message.Content,
                CreatedAtUtc = message.CreatedAtUtc,
                IsMine = message.SenderId == CurrentUser.Id
            });
        }

        var unread = await _db.SupportChatMessages
            .Where(m => m.RecipientId == CurrentUser.Id && m.SenderId == participantId && !m.IsRead)
            .ToListAsync();
        if (unread.Count > 0)
        {
            foreach (var message in unread) message.IsRead = true;
            await _db.SaveChangesAsync();
        }
    }

    [RelayCommand]
    private void ToggleStatistics()
    {
        ShowExtraStatistics = !ShowExtraStatistics;
    }

    [RelayCommand] 
    private void ShowLogin() 
    { 
        AuthMessage = "Prijavite se za pristup internom sistemu podrške."; 
        CurrentPage = AppPage.Login; 
    }

    [RelayCommand] 
    private void ShowRegister() 
    { 
        AuthMessage = "Novi račun mora odobriti SuperAdmin."; 
        CurrentPage = AppPage.Register; 
    }

    [RelayCommand]
    private async Task LoginAsync()
    {
        var email = LoginEmail.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(LoginPassword))
        {
            AuthMessage = "Unesite email adresu i lozinku.";
            return;
        }

        var user = await _db.Users.Include(u => u.CustomRole).SingleOrDefaultAsync(u => u.Email.ToLower() == email);
        if (user is null || !PasswordHasher.Verify(LoginPassword, user.PasswordHash)) 
        { 
            AuthMessage = "Email ili lozinka nisu ispravni."; 
            return; 
        }
        if (!user.IsApproved) 
        { 
            AuthMessage = "Vaš račun još uvijek čeka odobrenje administratora."; 
            return; 
        }
        if (!user.IsActive) 
        { 
            AuthMessage = "Ovaj račun je deaktiviran. Kontaktirajte administratora."; 
            return; 
        }

        user.LastActiveAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        CurrentUser = user; 
        LoginPassword = string.Empty; 
        
        await SyncDynamicDepartmentsAsync();
        await LoadRolesAsync();
        await LoadUsersCacheAsync();
        await LoadAllCompanyUsersAsync();
        await LoadChatConversationsAsync();
        await CheckSupportOnlineStatusAsync();
        _autoRefreshTimer.Start();

        if (user.CanViewAllTickets || user.CanWorkTickets || user.CanManageUsers)
        {
            CurrentPage = AppPage.Dashboard;
        }
        else
        {
            CurrentPage = AppPage.Employee;
        }

        await LoadTicketsAsync();
    }

    [RelayCommand]
    private async Task RegisterAsync()
    {
        var email = RegisterEmail.Trim().ToLowerInvariant();
        if (RegisterName.Trim().Length < 3 || !email.Contains('@') || RegisterPassword.Length < 8) 
        { 
            AuthMessage = "Unesite puno ime, ispravan email i lozinku od najmanje 8 znakova."; 
            return; 
        }
        if (await _db.Users.AnyAsync(u => u.Email.ToLower() == email)) 
        { 
            AuthMessage = "Korisnički račun s ovom email adresom već postoji."; 
            return; 
        }

        var employeeRole = await _db.CustomRoles.FirstOrDefaultAsync(r => r.Name == "Employee");

        _db.Users.Add(new User 
        { 
            FullName = RegisterName.Trim(), 
            Email = email, 
            PasswordHash = PasswordHasher.Hash(RegisterPassword), 
            Department = RegisterDepartment, 
            PhoneNumber = RegisterPhoneNumber.Trim(),
            JobTitle = RegisterJobTitle.Trim(),
            PersonalIdNumber = RegisterPersonalIdNumber.Trim(),
            ContractNumber = RegisterContractNumber.Trim(),
            Bio = RegisterBio.Trim(),
            IsApproved = false, 
            Role = UserRole.Employee,
            CustomRoleId = employeeRole?.Id,
            CreatedAtUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        RegisterName = RegisterEmail = RegisterPassword = RegisterPhoneNumber = RegisterJobTitle = RegisterPersonalIdNumber = RegisterContractNumber = RegisterBio = string.Empty;
        AuthMessage = "Registracija je uspjesna! Sacekajte da SuperAdmin odobri vas pristup.";
        CurrentPage = AppPage.Login;
    }

    [RelayCommand]
    private void Logout()
    {
        if (CurrentUser is not null)
        {
            try
            {
                var u = _db.Users.Find(CurrentUser.Id);
                if (u != null)
                {
                    u.LastActiveAtUtc = null;
                    _db.SaveChanges();
                }
            }
            catch { }
        }

        _autoRefreshTimer.Stop();
        CurrentUser = null; 
        SelectedTicket = null;
        SelectedEmployeeTicket = null;
        SelectedAsset = null;
        SelectedRole = null;
        SelectedChatContact = null;
        Tickets.Clear(); 
        SelectedTicketComments.Clear();
        SelectedTicketWorkLogs.Clear();
        ChatMessages.Clear();
        ChatContacts.Clear();
        AllCompanyUsers.Clear();
        FilteredCompanyUsers.Clear();
        IncomingChatRequests.Clear();
        OutgoingChatRequests.Clear();
        CurrentPage = AppPage.Login;
        AuthMessage = "Uspješno ste odjavljeni.";
    }

    [RelayCommand] 
    private async Task ShowDashboardAsync() 
    { 
        CurrentPage = AppPage.Dashboard; 
        await CheckSupportOnlineStatusAsync();
        await LoadTicketsAsync(); 
    }

    [RelayCommand] 
    private async Task ShowUsersAsync() 
    { 
        if (!CanManageUsers) return; 
        CurrentPage = AppPage.Users; 
        await SyncDynamicDepartmentsAsync();
        await LoadRolesAsync();
        await LoadUsersAsync(); 
    }

    [RelayCommand] 
    private async Task ShowDepartmentAsync() 
    { 
        if (!CanViewDepartments) return; 
        CurrentPage = AppPage.Department; 
        await SyncDynamicDepartmentsAsync();
        await LoadDepartmentOverviewAsync(); 
    }

    [RelayCommand] 
    private async Task ShowStatisticsAsync() 
    { 
        if (!CanViewReports) return;
        CurrentPage = AppPage.Statistics; 
        await LoadAnalyticsAsync(); 
    }

    [RelayCommand] 
    private async Task ShowAssetsAsync() 
    { 
        if (!CanManageAssets) return; 
        CurrentPage = AppPage.Assets; 
        await SyncDynamicDepartmentsAsync();
        await LoadAssetsAsync(); 
    }

    [RelayCommand] 
    private async Task ShowRolesAsync() 
    { 
        if (!CanManageRoles) return; 
        CurrentPage = AppPage.Roles; 
        await LoadRolesAsync(); 
    }

    [RelayCommand] 
    private void ShowSettings() 
    { 
        DetectedTimeZone = TimeZoneInfo.Local.DisplayName;
        SystemLocalTime = DateTime.Now.ToString("dd.MM.yyyy HH:mm");
        CurrentPage = AppPage.Settings; 
    }

    [RelayCommand] 
    private async Task ShowEmployeeAsync() 
    { 
        CurrentPage = AppPage.Employee; 
        await CheckSupportOnlineStatusAsync();
        await LoadTicketsAsync(); 
    }

    [RelayCommand]
    private async Task ShowChatAsync()
    {
        CurrentPage = AppPage.Chat;
        await CheckSupportOnlineStatusAsync();
        await LoadAllCompanyUsersAsync();
        await LoadChatConversationsAsync();
        if (SelectedChatContact is null)
            SelectedChatContact = ChatContacts.FirstOrDefault();
        await CheckConversationStatusForSelectedContactAsync();
        await LoadChatMessagesAsync();
    }

    [RelayCommand]
    private async Task ShowArchiveAsync()
    {
        if (!CanArchiveTickets) return;
        CurrentPage = AppPage.Archive;
        await LoadArchiveAsync();
    }

    [RelayCommand]
    private async Task ShowProfileAsync()
    {
        if (CurrentUser is null) return;
        _previousPage = CurrentPage == AppPage.Profile ? _previousPage : CurrentPage;
        CurrentPage = AppPage.Profile;

        ProfileFullName = CurrentUser.FullName;
        ProfileEmail = CurrentUser.Email;
        ProfilePhoneNumber = CurrentUser.PhoneNumber;
        ProfileJobTitle = CurrentUser.JobTitle;
        ProfileDepartment = CurrentUser.Department;
        ProfilePersonalIdNumber = CurrentUser.PersonalIdNumber;
        ProfileContractNumber = CurrentUser.ContractNumber;
        ProfileBio = CurrentUser.Bio;
        ProfileFeedbackMessage = string.Empty;
        ProfileJoinedDateDisplay = CurrentUser.CreatedAtUtc.ToLocalTime().ToString("dd.MM.yyyy");

        ProfileTicketsCount = await _db.Tickets.CountAsync(t => t.CreatedByUserId == CurrentUser.Id);
        ProfileAssetsCount = await _db.CompanyAssets.CountAsync(a => a.AssignedUserId == CurrentUser.Id);
    }

    [RelayCommand]
    private async Task SaveProfileAsync()
    {
        if (CurrentUser is null) return;

        if (string.IsNullOrWhiteSpace(ProfileFullName))
        {
            ProfileFeedbackMessage = "Ime i prezime ne mogu biti prazni.";
            return;
        }

        var user = await _db.Users.FindAsync(CurrentUser.Id);
        if (user is null) return;

        user.FullName = ProfileFullName.Trim();
        user.PhoneNumber = ProfilePhoneNumber?.Trim() ?? string.Empty;
        user.JobTitle = ProfileJobTitle?.Trim() ?? string.Empty;
        user.Department = ProfileDepartment ?? "IT";
        user.PersonalIdNumber = ProfilePersonalIdNumber?.Trim() ?? string.Empty;
        user.ContractNumber = ProfileContractNumber?.Trim() ?? string.Empty;
        user.Bio = ProfileBio?.Trim() ?? string.Empty;

        await _db.SaveChangesAsync();

        CurrentUser.FullName = user.FullName;
        CurrentUser.PhoneNumber = user.PhoneNumber;
        CurrentUser.JobTitle = user.JobTitle;
        CurrentUser.Department = user.Department;
        CurrentUser.PersonalIdNumber = user.PersonalIdNumber;
        CurrentUser.ContractNumber = user.ContractNumber;
        CurrentUser.Bio = user.Bio;

        OnPropertyChanged(nameof(CurrentUser));
        ProfileFeedbackMessage = "Vas profil je uspjesno azuriran.";
    }

    [RelayCommand]
    private async Task SendChatMessageAsync()
    {
        if (CurrentUser is null || string.IsNullOrWhiteSpace(ChatDraft)) return;

        var recipient = SelectedChatContact;
        if (recipient is null)
        {
            ChatStatusMessage = "Odaberite korisnika sa liste ili pretražite osobu kojoj šaljete poruku.";
            return;
        }

        if (!CanChatWithSelectedUser && !CanMonitorSupportChat)
        {
            ChatStatusMessage = "Morate poslati zahtjev za razgovor i sačekati da bude prihvaćen prije slanja poruka.";
            return;
        }

        _db.SupportChatMessages.Add(new SupportChatMessage
        {
            SenderId = CurrentUser.Id,
            RecipientId = recipient.Id,
            Content = ChatDraft.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
        ChatDraft = string.Empty;
        ChatStatusMessage = "Poruka je poslana.";
        await LoadChatMessagesAsync();
    }

    [RelayCommand]
    private void GoBack()
    {
        if (IsEmployee)
            CurrentPage = AppPage.Employee;
        else
            CurrentPage = AppPage.Dashboard;
    }

    private async Task LoadUsersCacheAsync()
    {
        var users = await _db.Users.Include(u => u.CustomRole).OrderBy(u => u.FullName).ToListAsync();
        Users.Clear();
        foreach (var u in users) Users.Add(u);
    }

    [RelayCommand]
    private async Task LoadTicketsAsync()
    {
        if (CurrentUser is null) return;

        IQueryable<Ticket> query = _db.Tickets
            .Include(t => t.CreatedByUser)
            .Include(t => t.AssignedAgent)
            .Include(t => t.Asset)
            .Where(t => !t.IsArchived)
            .OrderByDescending(t => t.CreatedAtUtc);

        if (!CanViewAllTickets) 
            query = query.Where(t => t.CreatedByUserId == CurrentUser.Id);

        if (!string.IsNullOrWhiteSpace(SearchText)) 
            query = query.Where(t => t.Title.ToLower().Contains(SearchText.ToLower()) || 
                                     t.Category.ToLower().Contains(SearchText.ToLower()) ||
                                     t.Description.ToLower().Contains(SearchText.ToLower()));

        if (SelectedStatus is not null) 
            query = query.Where(t => t.Status == SelectedStatus);

        if (SelectedPriority is not null)
            query = query.Where(t => t.Priority == SelectedPriority);
        
        var rows = await query.AsNoTracking().ToListAsync(); 
        Tickets.Clear(); 
        foreach (var row in rows) Tickets.Add(row);

        // Stats calculation
        var allStatsQuery = _db.Tickets.Where(t => !t.IsArchived);
        if (!CanViewAllTickets)
            allStatsQuery = allStatsQuery.Where(t => t.CreatedByUserId == CurrentUser.Id);

        var allRows = await allStatsQuery.AsNoTracking().ToListAsync();
        TotalTicketsCount = allRows.Count;
        OpenCount = allRows.Count(t => t.Status == TicketStatus.Open); 
        InProgressCount = allRows.Count(t => t.Status == TicketStatus.InProgress);
        var startOfMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc); 
        ResolvedThisMonth = allRows.Count(t => t.ResolvedAtUtc >= startOfMonth);

        if (allRows.Any(t => t.ResolvedAtUtc != null))
        {
            var resolved = allRows.Where(t => t.ResolvedAtUtc != null).ToList();
            AverageResolutionHours = Math.Round(resolved.Average(t => (t.ResolvedAtUtc!.Value - t.CreatedAtUtc).TotalHours), 1);
        }
        else
        {
            AverageResolutionHours = 0;
        }

        RepeatProblemCount = allRows.GroupBy(t => new { t.Category, Key = NormalizeTitle(t.Title) }).Count(g => g.Count() >= 2);

        if (SelectedTicket != null)
        {
            var updated = rows.FirstOrDefault(t => t.Id == SelectedTicket.Id);
            SelectedTicket = updated ?? rows.FirstOrDefault();
        }
        else if (rows.Count > 0)
        {
            SelectedTicket = rows[0];
        }

        if (SelectedEmployeeTicket != null)
        {
            SelectedEmployeeTicket = rows.FirstOrDefault(t => t.Id == SelectedEmployeeTicket.Id) ?? rows.FirstOrDefault();
        }
        else if (rows.Count > 0 && IsEmployee)
        {
            SelectedEmployeeTicket = rows[0];
        }
    }

    [RelayCommand]
    private async Task ClaimTicketAsync()
    {
        if (!CanWorkTickets || SelectedTicket is null || CurrentUser is null || IsTicketReadOnly) 
        { 
            FeedbackMessage = "Ovaj tiket se više ne može mijenjati ili nemate ovlasti za rad sa tiketima."; 
            return; 
        }

        var ticket = await _db.Tickets.FindAsync(SelectedTicket.Id); 
        if (ticket is null) return;

        if (ticket.AssignedAgentId is not null && ticket.AssignedAgentId != CurrentUser.Id && !CanManageRoles) 
        { 
            FeedbackMessage = "Tiket je već preuzeo drugi agent."; 
            return; 
        }

        ticket.AssignedAgentId = CurrentUser.Id; 
        ticket.Status = TicketStatus.InProgress; 
        ticket.UpdatedAtUtc = DateTime.UtcNow;

        _db.TicketComments.Add(new TicketComment 
        { 
            TicketId = ticket.Id, 
            AuthorId = CurrentUser.Id, 
            Content = $"Agent {CurrentUser.FullName} je preuzeo rad na ovom tiketu.",
            CreatedAtUtc = DateTime.UtcNow 
        });

        await _db.SaveChangesAsync(); 
        FeedbackMessage = "Tiket je uspješno preuzet."; 
        await LoadTicketsAsync();
        await LoadTicketDetailsAsync(ticket.Id);
    }

    [RelayCommand]
    private async Task SaveStatusAsync()
    {
        if (!CanWorkTickets || SelectedTicket is null || CurrentUser is null || IsTicketReadOnly) 
        { 
            FeedbackMessage = "Status zatvorenog ili riješenog tiketa se ne može mijenjati."; 
            return; 
        }

        var ticket = await _db.Tickets.FindAsync(SelectedTicket.Id); 
        if (ticket is null) return;

        ticket.AssignedAgentId ??= CurrentUser.Id;
        if (SelectedTicketStatus == TicketStatus.Resolved && ticket.ResolvedAtUtc is null) 
            ticket.ResolvedAtUtc = DateTime.UtcNow;
        else if (SelectedTicketStatus != TicketStatus.Resolved && SelectedTicketStatus != TicketStatus.Closed)
            ticket.ResolvedAtUtc = null;

        ticket.Status = SelectedTicketStatus; 
        ticket.UpdatedAtUtc = DateTime.UtcNow;

        _db.TicketComments.Add(new TicketComment 
        { 
            TicketId = ticket.Id, 
            AuthorId = CurrentUser.Id, 
            Content = $"Status tiketa promijenjen u: {SelectedTicketStatus}",
            CreatedAtUtc = DateTime.UtcNow 
        });

        await _db.SaveChangesAsync(); 
        FeedbackMessage = $"Status tiketa je promijenjen u '{SelectedTicketStatus}'."; 
        await LoadTicketsAsync();
        await LoadTicketDetailsAsync(ticket.Id);
    }

    [RelayCommand]
    private async Task ArchiveTicketAsync()
    {
        if (!CanArchiveTickets || SelectedTicket is null || CurrentUser is null) return;
        var ticket = await _db.Tickets.FindAsync(SelectedTicket.Id);
        if (ticket is null || ticket.IsArchived) return;

        ticket.IsArchived = true;
        ticket.ArchivedAtUtc = DateTime.UtcNow;
        ticket.Status = TicketStatus.Closed;
        ticket.UpdatedAtUtc = DateTime.UtcNow;
        _db.TicketComments.Add(new TicketComment
        {
            TicketId = ticket.Id,
            AuthorId = CurrentUser.Id,
            Content = "Tiket je arhiviran.",
            CreatedAtUtc = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
        FeedbackMessage = "Tiket je premješten u arhivu.";
        await LoadTicketsAsync();
    }

    [RelayCommand]
    private async Task AddCommentAsync()
    {
        if (SelectedTicket is null || CurrentUser is null || IsTicketReadOnly) 
        { 
            FeedbackMessage = "Komentari su onemogućeni na zaključenim tiketima."; 
            return; 
        }
        if (string.IsNullOrWhiteSpace(NewComment)) 
        { 
            FeedbackMessage = "Komentar ne može biti prazan."; 
            return; 
        }

        _db.TicketComments.Add(new TicketComment 
        { 
            TicketId = SelectedTicket.Id, 
            AuthorId = CurrentUser.Id, 
            Content = NewComment.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(); 
        NewComment = string.Empty; 
        FeedbackMessage = "Komentar je uspješno poslan.";
        await LoadTicketDetailsAsync(SelectedTicket.Id);
    }

    [RelayCommand]
    private async Task AddEmployeeCommentAsync()
    {
        if (SelectedEmployeeTicket is null || CurrentUser is null || SelectedEmployeeTicket.IsReadOnly) 
        { 
            FeedbackMessage = "Komentari su onemogućeni na zaključenim tiketima."; 
            return; 
        }
        if (string.IsNullOrWhiteSpace(EmployeeNewComment)) 
        { 
            FeedbackMessage = "Unesite tekst komentara."; 
            return; 
        }

        _db.TicketComments.Add(new TicketComment 
        { 
            TicketId = SelectedEmployeeTicket.Id, 
            AuthorId = CurrentUser.Id, 
            Content = EmployeeNewComment.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(); 
        EmployeeNewComment = string.Empty; 
        FeedbackMessage = "Vaš komentar je poslan IT podršci.";
        await LoadTicketDetailsAsync(SelectedEmployeeTicket.Id);
    }

    [RelayCommand]
    private async Task CreateEmployeeTicketAsync()
    {
        if (CurrentUser is null) return;
        if (string.IsNullOrWhiteSpace(EmployeeTicketTitle) || string.IsNullOrWhiteSpace(EmployeeTicketDescription)) 
        { 
            FeedbackMessage = "Molimo unesite naslov i detaljan opis problema."; 
            return; 
        }

        var newTicket = new Ticket 
        { 
            Title = EmployeeTicketTitle.Trim(), 
            Description = EmployeeTicketDescription.Trim(), 
            Category = EmployeeTicketCategory, 
            Priority = EmployeeTicketPriority, 
            Status = TicketStatus.Open,
            CreatedByUserId = CurrentUser.Id,
            CreatedAtUtc = DateTime.UtcNow
        };

        _db.Tickets.Add(newTicket);
        await _db.SaveChangesAsync();

        EmployeeTicketTitle = EmployeeTicketDescription = string.Empty; 
        FeedbackMessage = "Tiket je uspješno prijavljen. IT podrška je obaviještena!"; 
        await LoadTicketsAsync();
        SelectedEmployeeTicket = newTicket;
    }

    [RelayCommand]
    private async Task LoadUsersAsync()
    {
        var selectedUserId = SelectedUser?.Id;
        var users = await _db.Users
            .Include(u => u.Assets)
            .Include(u => u.CustomRole)
            .OrderBy(u => u.IsApproved)
            .ThenBy(u => u.FullName)
            .ToListAsync();

        Users.Clear(); 
        foreach (var user in users) Users.Add(user);
        FilterUsers();
        SelectedUser = selectedUserId is null
            ? FilteredUsers.FirstOrDefault()
            : FilteredUsers.FirstOrDefault(u => u.Id == selectedUserId) ?? FilteredUsers.FirstOrDefault();
        await LoadAvailableAssetsAsync();
    }

    private async Task LoadAvailableAssetsAsync()
    {
        var unassigned = await _db.CompanyAssets.Where(a => a.AssignedUserId == null).ToListAsync();
        AvailableAssets.Clear();
        foreach (var a in unassigned) AvailableAssets.Add(a);
    }

    private void FilterUsers()
    {
        var term = UserSearchText.Trim();
        var users = string.IsNullOrWhiteSpace(term) ? Users : Users.Where(u =>
            u.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            u.Email.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            u.Department.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            u.RoleName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            u.PersonalIdNumber.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            u.ContractNumber.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            u.Assets.Any(a => a.AssetTag.Contains(term, StringComparison.OrdinalIgnoreCase)));
        
        FilteredUsers.Clear(); 
        foreach (var user in users) FilteredUsers.Add(user);
    }

    private async Task LoadSelectedUserInsightsAsync(int userId)
    {
        var tickets = await _db.Tickets.Where(t => t.CreatedByUserId == userId).Include(t => t.WorkLogs).OrderByDescending(t => t.CreatedAtUtc).ToListAsync();
        var assets = await _db.CompanyAssets.Where(a => a.AssignedUserId == userId).ToListAsync();
        
        SelectedUserAssets.Clear(); 
        foreach (var asset in assets) SelectedUserAssets.Add(asset);

        SelectedUserTicketCount = tickets.Count;
        SelectedUserOpenTicketCount = tickets.Count(t => t.Status is TicketStatus.Open or TicketStatus.InProgress);
        SelectedUserResolvedTicketCount = tickets.Count(t => t.Status is TicketStatus.Resolved or TicketStatus.Closed);
        SelectedUserWorkHours = tickets.SelectMany(t => t.WorkLogs).Sum(w => w.HoursSpent);

        var repeated = tickets.GroupBy(t => new { t.Category, Key = NormalizeTitle(t.Title) }).Where(g => g.Count() >= 2).ToList();
        SelectedUserIssueHistory = tickets.Count == 0 
            ? "Korisnik nema prethodno prijavljenih tiketa." 
            : string.Join("\n", tickets.Take(6).Select(t => $"• {t.CreatedAtUtc:dd.MM.yyyy} — {t.Title} [{t.Category}] ({t.Status})"));
        
        SelectedUserRecommendation = repeated.Count == 0 
            ? "Nema detektovanih ponavljajućih problema." 
            : $"Preporuka sistema: problem '{repeated[0].First().Title}' se ponovio {repeated[0].Count()} puta. Provjerite hardversku ispravnost opreme ili zakažite edukaciju korisnika.";
    }

    // ==================== ASSETS MANAGEMENT ====================
    [RelayCommand]
    public async Task LoadAssetsAsync()
    {
        await LoadUsersCacheAsync();

        var assets = await _db.CompanyAssets
            .Include(a => a.AssignedUser)
            .Include(a => a.Tickets)
            .OrderBy(a => a.AssetTag)
            .ToListAsync();

        AssetsList.Clear();
        foreach (var a in assets) AssetsList.Add(a);

        TotalAssetsCount = assets.Count;
        AssignedAssetsCount = assets.Count(a => a.AssignedUserId != null);
        AvailableAssetsCount = assets.Count(a => a.AssignedUserId == null);

        FilterAssets();
        SelectedAsset ??= FilteredAssetsList.FirstOrDefault();
    }

    private void FilterAssets()
    {
        var term = AssetSearchText.Trim();
        IEnumerable<CompanyAsset> query = AssetsList;

        if (!string.IsNullOrWhiteSpace(term))
        {
            query = query.Where(a =>
                a.AssetTag.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.Department.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (a.AssignedUser != null && a.AssignedUser.FullName.Contains(term, StringComparison.OrdinalIgnoreCase)));
        }

        if (SelectedAssetStatusFilter == "Slobodno u skladištu")
            query = query.Where(a => a.AssignedUserId == null);
        else if (SelectedAssetStatusFilter == "Zaduženo kod zaposlenika")
            query = query.Where(a => a.AssignedUserId != null);

        if (!string.IsNullOrWhiteSpace(SelectedAssetDepartmentFilter) && SelectedAssetDepartmentFilter != "Svi odjeli")
        {
            query = query.Where(a => a.Department.Equals(SelectedAssetDepartmentFilter, StringComparison.OrdinalIgnoreCase));
        }

        FilteredAssetsList.Clear();
        foreach (var a in query) FilteredAssetsList.Add(a);
    }

    [RelayCommand]
    public async Task CreateAssetAsync()
    {
        if (string.IsNullOrWhiteSpace(NewAssetTag) || string.IsNullOrWhiteSpace(NewAssetName))
        {
            FeedbackMessage = "Molimo unesite Asset Tag (oznaku) i naziv/model opreme.";
            return;
        }

        var tag = NewAssetTag.Trim().ToUpperInvariant();
        if (await _db.CompanyAssets.AnyAsync(a => a.AssetTag.ToUpper() == tag))
        {
            FeedbackMessage = $"Oprema sa oznakom '{tag}' već postoji u bazi.";
            return;
        }

        var asset = new CompanyAsset
        {
            AssetTag = tag,
            Name = NewAssetName.Trim(),
            Department = NewAssetDepartment,
            AssignedUserId = NewAssetAssignUser?.Id,
            IsActive = true
        };

        _db.CompanyAssets.Add(asset);
        await _db.SaveChangesAsync();

        NewAssetTag = string.Empty;
        NewAssetName = string.Empty;
        NewAssetAssignUser = null;

        FeedbackMessage = $"Oprema '{asset.AssetTag} - {asset.Name}' je uspješno evidentirana u sistem!";
        await LoadAssetsAsync();
        SelectedAsset = asset;
    }

    [RelayCommand]
    public async Task AssignSelectedAssetAsync()
    {
        if (SelectedAsset is null)
        {
            FeedbackMessage = "Odaberite opremu koju želite zadužiti.";
            return;
        }

        if (SelectedAssetAssignee is null)
        {
            FeedbackMessage = "Odaberite zaposlenika kojem dodjeljujete opremu.";
            return;
        }

        var asset = await _db.CompanyAssets.FindAsync(SelectedAsset.Id);
        if (asset is null) return;

        asset.AssignedUserId = SelectedAssetAssignee.Id;
        asset.Department = SelectedAssetAssignee.Department;
        await _db.SaveChangesAsync();

        FeedbackMessage = $"Oprema '{asset.AssetTag}' je uspješno zadužena korisniku '{SelectedAssetAssignee.FullName}'.";
        await LoadAssetsAsync();
    }

    [RelayCommand]
    public async Task UnassignSelectedAssetAsync()
    {
        if (SelectedAsset is null) return;

        var asset = await _db.CompanyAssets.FindAsync(SelectedAsset.Id);
        if (asset is null) return;

        asset.AssignedUserId = null;
        await _db.SaveChangesAsync();

        FeedbackMessage = $"Oprema '{asset.AssetTag}' je razdužena i vraćena u skladište.";
        await LoadAssetsAsync();
    }

    [RelayCommand]
    public async Task DeleteSelectedAssetAsync()
    {
        if (!CanDeleteRecords || SelectedAsset is null) return;

        var asset = await _db.CompanyAssets.FindAsync(SelectedAsset.Id);
        if (asset is null) return;

        _db.CompanyAssets.Remove(asset);
        await _db.SaveChangesAsync();

        FeedbackMessage = $"Oprema '{asset.AssetTag}' je obrisana iz sistema.";
        SelectedAsset = null;
        await LoadAssetsAsync();
    }

    // ==================== DYNAMIC ROLES & PERMISSIONS (RBAC) ====================
    [RelayCommand]
    public async Task LoadRolesAsync()
    {
        var roles = await _db.CustomRoles
            .Include(r => r.Users)
            .OrderBy(r => !r.IsSystemRole)
            .ThenBy(r => r.Name)
            .ToListAsync();

        RolesList.Clear();
        foreach (var r in roles) RolesList.Add(r);

        SelectedRole ??= RolesList.FirstOrDefault();
    }

    [RelayCommand]
    public async Task CreateRoleAsync()
    {
        if (!CanManageRoles) return;
        if (string.IsNullOrWhiteSpace(NewRoleName))
        {
            FeedbackMessage = "Unesite naziv za novu ulogu (npr. 'Junior Admin', 'Oprema Menadžer').";
            return;
        }

        var name = NewRoleName.Trim();
        if (await _db.CustomRoles.AnyAsync(r => r.Name.ToLower() == name.ToLower()))
        {
            FeedbackMessage = $"Uloga s nazivom '{name}' već postoji.";
            return;
        }

        var role = new CustomRole
        {
            Name = name,
            Description = string.IsNullOrWhiteSpace(NewRoleDescription) ? "Korisnički kreirana uloga sa specifičnim ovlastima." : NewRoleDescription.Trim(),
            IsSystemRole = false,
            CanViewAllTickets = true,
            CanClaimAndEditTickets = false,
            CanAddWorkLogs = false,
            CanPostComments = true,
            CanManageAssets = false,
            CanManageUsers = false,
            CanViewDepartments = false,
            CanViewReports = false,
            CanManageRoles = false,
            CanDeleteRecords = false
        };

        _db.CustomRoles.Add(role);
        await _db.SaveChangesAsync();

        NewRoleName = string.Empty;
        NewRoleDescription = string.Empty;
        FeedbackMessage = $"Nova uloga '{role.Name}' je kreirana! Označite kvačicama permisije i sačuvajte.";
        await LoadRolesAsync();
        SelectedRole = role;
    }

    [RelayCommand]
    public async Task SaveRolePermissionsAsync()
    {
        if (!CanManageRoles || SelectedRole is null) return;

        var role = await _db.CustomRoles.FindAsync(SelectedRole.Id);
        if (role is null) return;

        // Dozvoli uređivanje naziva za sve uloge OSIM SuperAdmin
        if (!role.Name.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(EditRoleName))
        {
            role.Name = EditRoleName.Trim();
        }

        role.Description = EditRoleDescription?.Trim() ?? string.Empty;
        role.CanViewAllTickets = PermCanViewAllTickets;
        role.CanClaimAndEditTickets = PermCanClaimAndEditTickets;
        role.CanAddWorkLogs = PermCanAddWorkLogs;
        role.CanPostComments = PermCanPostComments;
        role.CanManageAssets = PermCanManageAssets;
        role.CanManageUsers = PermCanManageUsers;
        role.CanViewDepartments = PermCanViewDepartments;
        role.CanViewReports = PermCanViewReports;
        role.CanManageRoles = PermCanManageRoles;
        role.CanDeleteRecords = PermCanDeleteRecords;

        await _db.SaveChangesAsync();
        FeedbackMessage = $"Permisije i podaci za ulogu '{role.Name}' su uspješno ažurirani!";
        
        // Osvježi i trenutnog korisnika ako je u toj ulozi
        if (CurrentUser?.CustomRoleId == role.Id)
        {
            CurrentUser.CustomRole = role;
            OnPropertyChanged(nameof(CanWorkTickets));
            OnPropertyChanged(nameof(CanViewAllTickets));
            OnPropertyChanged(nameof(CanAddWorkLogs));
            OnPropertyChanged(nameof(CanManageAssets));
            OnPropertyChanged(nameof(CanManageUsers));
            OnPropertyChanged(nameof(CanViewDepartments));
            OnPropertyChanged(nameof(CanViewReports));
            OnPropertyChanged(nameof(CanManageRoles));
            OnPropertyChanged(nameof(CanDeleteRecords));
        }

        await LoadRolesAsync();
    }

    [RelayCommand]
    public async Task DeleteRoleAsync()
    {
        if (!CanManageRoles || SelectedRole is null) return;

        if (SelectedRole.Name.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase))
        {
            FeedbackMessage = "Uloga 'SuperAdmin' je trajno zaštićena i ne može se obrisati.";
            return;
        }

        var role = await _db.CustomRoles.Include(r => r.Users).FirstOrDefaultAsync(r => r.Id == SelectedRole.Id);
        if (role is null) return;

        var defaultRole = await _db.CustomRoles.FirstOrDefaultAsync(r => r.Name == "Employee" && r.Id != role.Id)
                       ?? await _db.CustomRoles.FirstOrDefaultAsync(r => r.Id != role.Id);

        var affectedCount = role.Users.Count;
        if (affectedCount > 0)
        {
            foreach (var user in role.Users)
            {
                user.CustomRoleId = defaultRole?.Id;
                user.Role = defaultRole != null ? GetSystemRole(defaultRole, UserRole.Employee) : UserRole.Employee;
            }
        }

        var deletedName = role.Name;
        _db.CustomRoles.Remove(role);
        await _db.SaveChangesAsync();

        FeedbackMessage = $"Uloga '{deletedName}' je uspješno obrisana! {(affectedCount > 0 ? $"({affectedCount} korisnika je prebačeno u zadani profil)." : "")}";
        SelectedRole = null;
        await LoadRolesAsync();
    }

    private async Task LoadAnalyticsAsync()
    {
        var allTickets = await _db.Tickets.AsNoTracking().ToListAsync();
        TotalTicketsCount = allTickets.Count;

        var completed = allTickets.Where(t => t.ResolvedAtUtc != null).ToList();
        AverageResolutionHours = completed.Count == 0 ? 0 : Math.Round(completed.Average(t => (t.ResolvedAtUtc!.Value - t.CreatedAtUtc).TotalHours), 1);
        RepeatProblemCount = allTickets.GroupBy(t => new { t.Category, Key = NormalizeTitle(t.Title) }).Count(g => g.Count() >= 2);

        var topAgentGroup = allTickets
            .Where(t => t.AssignedAgentId != null && t.Status == TicketStatus.Resolved)
            .GroupBy(t => t.AssignedAgentId)
            .OrderByDescending(g => g.Count())
            .FirstOrDefault();

        if (topAgentGroup != null)
        {
            var agent = await _db.Users.FindAsync(topAgentGroup.Key);
            TopAgentName = agent?.FullName ?? "N/A";
        }

        var now = DateTime.UtcNow;
        var agentStats = await _reportService.GetMonthlyAdminStatisticsAsync(now.Year, now.Month);
        MonthlyAgentStats.Clear();
        foreach (var s in agentStats) MonthlyAgentStats.Add(s);

        var catStats = await _reportService.GetCategoryDistributionAsync();
        CategoryStats.Clear();
        foreach (var c in catStats) CategoryStats.Add(c);
    }

    private static string NormalizeTitle(string title) => 
        new string(title.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());

    [RelayCommand]
    private async Task SaveUserAccessAsync()
    {
        if (!CanManageUsers || SelectedUser is null) return;
        var user = await _db.Users.FindAsync(SelectedUser.Id); 
        if (user is null) return;

        user.IsApproved = true;
        user.IsActive = true;
        user.CustomRoleId = SelectedUserCustomRole?.Id;
        user.Role = GetSystemRole(SelectedUserCustomRole, SelectedUserRole);
        user.Department = SelectedUserDepartment;
        user.PersonalIdNumber = EditPersonalIdNumber?.Trim() ?? string.Empty;
        user.ContractNumber = EditContractNumber?.Trim() ?? string.Empty;
        user.PhoneNumber = EditPhoneNumber?.Trim() ?? string.Empty;
        user.JobTitle = EditJobTitle?.Trim() ?? string.Empty;
        user.Bio = EditBio?.Trim() ?? string.Empty;

        var userId = user.Id;
        var userName = user.FullName;
        await _db.SaveChangesAsync();
        SelectedUser = null;
        await LoadUsersAsync();
        SelectedUser = Users.FirstOrDefault(u => u.Id == userId);
        FeedbackMessage = $"Pristup korisnika '{userName}' je odobren i nalog je aktivan (uloga: {SelectedUserCustomRole?.Name ?? user.Role.ToString()}).";
    }

    private static UserRole GetSystemRole(CustomRole? role, UserRole fallbackRole)
    {
        if (role is null) return fallbackRole;
        if (role.CanManageUsers || role.CanManageRoles || role.Name.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase))
            return UserRole.SuperAdmin;
        if (role.CanViewAllTickets || role.CanClaimAndEditTickets || role.Name.Contains("agent", StringComparison.OrdinalIgnoreCase))
            return UserRole.Agent;
        return UserRole.Employee;
    }

    [RelayCommand]
    private async Task ToggleUserActiveAsync()
    {
        if (!CanManageUsers || SelectedUser is null || SelectedUser.Id == CurrentUser?.Id) return;
        var user = await _db.Users.FindAsync(SelectedUser.Id); 
        if (user is null) return;

        user.IsActive = !user.IsActive; 
        await _db.SaveChangesAsync(); 
        await LoadUsersAsync();
        FeedbackMessage = user.IsActive ? $"Korisnik '{user.FullName}' je aktiviran." : $"Korisnik '{user.FullName}' je deaktiviran.";
    }

    [RelayCommand]
    private async Task DeleteUserAsync()
    {
        if (!CanDeleteRecords || SelectedUser is null || SelectedUser.Id == CurrentUser?.Id) return;
        var user = await _db.Users.Include(u => u.CreatedTickets).FirstOrDefaultAsync(u => u.Id == SelectedUser.Id);
        if (user is null) return;

        var createdTicketIds = user.CreatedTickets.Select(t => t.Id).ToList();
        if (createdTicketIds.Count > 0)
        {
            _db.TicketComments.RemoveRange(_db.TicketComments.Where(c => createdTicketIds.Contains(c.TicketId)));
            _db.TicketWorkLogs.RemoveRange(_db.TicketWorkLogs.Where(w => createdTicketIds.Contains(w.TicketId)));
            _db.Tickets.RemoveRange(user.CreatedTickets);
        }
        _db.SupportChatMessages.RemoveRange(_db.SupportChatMessages.Where(m => m.SenderId == user.Id || m.RecipientId == user.Id));
        await _db.CompanyAssets.Where(a => a.AssignedUserId == user.Id).ExecuteUpdateAsync(s => s.SetProperty(a => a.AssignedUserId, (int?)null));
        _db.Users.Remove(user); 
        await _db.SaveChangesAsync(); 
        SelectedUser = null; 
        await LoadUsersAsync();
        FeedbackMessage = "Korisnik je obrisan iz sistema.";
    }

    [RelayCommand]
    private async Task AssignAssetAsync()
    {
        if (!CanManageAssets || SelectedUser is null || SelectedAssetToAdd is null) return;
        var asset = await _db.CompanyAssets.FindAsync(SelectedAssetToAdd.Id);
        if (asset is null) return;

        asset.AssignedUserId = SelectedUser.Id;
        await _db.SaveChangesAsync();
        await LoadSelectedUserInsightsAsync(SelectedUser.Id);
        await LoadAvailableAssetsAsync();
        FeedbackMessage = $"Oprema '{asset.AssetTag}' je dodijeljena korisniku.";
    }

    [RelayCommand]
    private async Task UnassignAssetAsync(CompanyAsset? asset)
    {
        if (!CanManageAssets || asset is null || SelectedUser is null) return;
        var dbAsset = await _db.CompanyAssets.FindAsync(asset.Id);
        if (dbAsset is null) return;

        dbAsset.AssignedUserId = null;
        await _db.SaveChangesAsync();
        await LoadSelectedUserInsightsAsync(SelectedUser.Id);
        await LoadAvailableAssetsAsync();
        FeedbackMessage = $"Oprema '{asset.AssetTag}' je razdužena.";
    }

    [RelayCommand]
    private async Task AddNewAssetAsync()
    {
        if (!CanManageAssets || string.IsNullOrWhiteSpace(NewAssetTag) || string.IsNullOrWhiteSpace(NewAssetName)) return;

        var existing = await _db.CompanyAssets.AnyAsync(a => a.AssetTag.ToLower() == NewAssetTag.Trim().ToLower());
        if (existing)
        {
            FeedbackMessage = "Oznaka opreme (Asset Tag) već postoji u sistemu.";
            return;
        }

        var asset = new CompanyAsset
        {
            AssetTag = NewAssetTag.Trim().ToUpper(),
            Name = NewAssetName.Trim(),
            Department = SelectedUser?.Department ?? "IT",
            AssignedUserId = SelectedUser?.Id
        };

        _db.CompanyAssets.Add(asset);
        await _db.SaveChangesAsync();

        NewAssetTag = string.Empty;
        NewAssetName = string.Empty;
        if (SelectedUser != null)
            await LoadSelectedUserInsightsAsync(SelectedUser.Id);
        await LoadAvailableAssetsAsync();
        FeedbackMessage = "Nova oprema je uspješno dodana i evidentirana.";
    }

    private async Task LoadDepartmentOverviewAsync()
    {
        DepartmentStats.Clear();
        foreach (var dept in Departments)
        {
            var count = await _db.Users.CountAsync(u => u.Department == dept);
            var activeTickets = await _db.Tickets.CountAsync(t => t.CreatedByUser.Department == dept && t.Status != TicketStatus.Closed && t.Status != TicketStatus.Resolved);
            DepartmentStats.Add(new DepartmentStat { Name = dept, EmployeeCount = count, ActiveTicketsCount = activeTickets });
        }
        
        if (string.IsNullOrWhiteSpace(SelectedDepartment))
            SelectedDepartment = Departments.FirstOrDefault() ?? "IT";
        
        await LoadDepartmentUsersAsync(SelectedDepartment);
    }

    private async Task LoadDepartmentUsersAsync(string departmentName)
    {
        var users = await _db.Users
            .Where(u => u.Department == departmentName)
            .Include(u => u.CreatedTickets)
            .Include(u => u.Assets)
            .Include(u => u.CustomRole)
            .OrderBy(u => u.FullName)
            .ToListAsync();

        DepartmentUsers.Clear(); 
        foreach (var user in users) DepartmentUsers.Add(user);
    }
}
