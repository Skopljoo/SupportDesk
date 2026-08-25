using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Avalonia;
using Avalonia.Styling;
using Microsoft.EntityFrameworkCore;
using TicketSistemApp.Data;
using TicketSistemApp.Models;
using TicketSistemApp.Security;
using TicketSistemApp.Services;

namespace TicketSistemApp.ViewModels;

public enum AppPage { Login, Register, Dashboard, Users, Department, Statistics, Assets, Settings, Employee }

public class DepartmentStat
{
    public string Name { get; set; } = string.Empty;
    public int EmployeeCount { get; set; }
    public int ActiveTicketsCount { get; set; }
}

public partial class MainWindowViewModel : ObservableObject
{
    private readonly AppDbContext _db = new();
    private readonly ReportService _reportService;

    public MainWindowViewModel()
    {
        _reportService = new ReportService(_db);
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
    public ObservableCollection<DepartmentStat> DepartmentStats { get; } = [];
    public ObservableCollection<User> DepartmentUsers { get; } = [];
    public ObservableCollection<AdminMonthlyStatistic> MonthlyAgentStats { get; } = [];
    public ObservableCollection<CategoryStatistic> CategoryStats { get; } = [];

    public Array Statuses { get; } = Enum.GetValues<TicketStatus>();
    public Array Roles { get; } = Enum.GetValues<UserRole>();
    public Array Priorities { get; } = Enum.GetValues<TicketPriority>();
    public string[] Departments { get; } = ["IT", "Finansije", "Ljudski resursi", "Prodaja", "Operacije", "Neraspoređen"];
    public string[] AssetDepartments { get; } = ["Svi odjeli", "IT", "Finansije", "Ljudski resursi", "Prodaja", "Operacije", "Skladište / Neraspoređeno"];
    public string[] AssetStatuses { get; } = ["Svi statusi", "Slobodno u skladištu", "Zaduženo kod zaposlenika"];
    public string[] Categories { get; } = ["Hardver", "Softver", "Mreža", "Pristup i nalozi", "Email i komunikacija", "Oprema i periferija", "Drugo"];

    [ObservableProperty] private AppPage currentPage = AppPage.Login;
    [ObservableProperty] private User? currentUser;

    // Auth
    [ObservableProperty] private string loginEmail = string.Empty;
    [ObservableProperty] private string loginPassword = string.Empty;
    [ObservableProperty] private string registerName = string.Empty;
    [ObservableProperty] private string registerEmail = string.Empty;
    [ObservableProperty] private string registerPassword = string.Empty;
    [ObservableProperty] private string registerDepartment = "IT";
    [ObservableProperty] private string authMessage = "Prijavite se za pristup internom sistemu podrške.";

    // Tickets
    [ObservableProperty] private string searchText = string.Empty;
    [ObservableProperty] private TicketStatus? selectedStatus;
    [ObservableProperty] private TicketPriority? selectedPriority;
    [ObservableProperty] private Ticket? selectedTicket;
    [ObservableProperty] private TicketStatus selectedTicketStatus;
    [ObservableProperty] private string newComment = string.Empty;
    [ObservableProperty] private string workDescription = string.Empty;
    [ObservableProperty] private decimal workHours;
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
    [ObservableProperty] private string selectedUserDepartment = "IT";
    [ObservableProperty] private string editPersonalIdNumber = string.Empty;
    [ObservableProperty] private string editContractNumber = string.Empty;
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

    // Departments
    [ObservableProperty] private string selectedDepartment = "IT";
    [ObservableProperty] private DepartmentStat? selectedDepartmentStat;

    // Employee creation & details
    [ObservableProperty] private string employeeTicketTitle = string.Empty;
    [ObservableProperty] private string employeeTicketDescription = string.Empty;
    [ObservableProperty] private string employeeTicketCategory = "Softver";
    [ObservableProperty] private TicketPriority employeeTicketPriority = TicketPriority.Medium;
    [ObservableProperty] private Ticket? selectedEmployeeTicket;
    [ObservableProperty] private string employeeNewComment = string.Empty;

    // Theme & Settings
    [ObservableProperty] private bool isDarkMode;
    [ObservableProperty] private string settingsMessage = "Svijetla tema je aktivna.";

    // Navigation Flags
    public bool IsLoginPage => CurrentPage == AppPage.Login;
    public bool IsRegisterPage => CurrentPage == AppPage.Register;
    public bool IsDashboardPage => CurrentPage == AppPage.Dashboard;
    public bool IsUsersPage => CurrentPage == AppPage.Users;
    public bool IsDepartmentPage => CurrentPage == AppPage.Department;
    public bool IsStatisticsPage => CurrentPage == AppPage.Statistics;
    public bool IsAssetsPage => CurrentPage == AppPage.Assets;
    public bool IsSettingsPage => CurrentPage == AppPage.Settings;
    public bool IsEmployeePage => CurrentPage == AppPage.Employee;

    public bool IsSuperAdmin => CurrentUser?.Role == UserRole.SuperAdmin;
    public bool CanWorkTickets => CurrentUser?.Role is UserRole.Agent or UserRole.SuperAdmin;
    public bool IsEmployee => CurrentUser?.Role == UserRole.Employee;

    public bool IsTicketReadOnly => SelectedTicket?.IsReadOnly ?? false;
    public bool CanEditSelectedTicket => CanWorkTickets && !IsTicketReadOnly;

    partial void OnCurrentPageChanged(AppPage value)
    {
        OnPropertyChanged(nameof(IsLoginPage));
        OnPropertyChanged(nameof(IsRegisterPage));
        OnPropertyChanged(nameof(IsDashboardPage));
        OnPropertyChanged(nameof(IsUsersPage)); 
        OnPropertyChanged(nameof(IsDepartmentPage));
        OnPropertyChanged(nameof(IsStatisticsPage));
        OnPropertyChanged(nameof(IsAssetsPage));
        OnPropertyChanged(nameof(IsSettingsPage));
        OnPropertyChanged(nameof(IsEmployeePage));
    }

    partial void OnCurrentUserChanged(User? value)
    {
        OnPropertyChanged(nameof(IsSuperAdmin));
        OnPropertyChanged(nameof(CanWorkTickets));
        OnPropertyChanged(nameof(IsEmployee));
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

    partial void OnSelectedUserChanged(User? value)
    {
        if (value is null) return;
        SelectedUserRole = value.Role; 
        SelectedUserDepartment = value.Department;
        EditPersonalIdNumber = value.PersonalIdNumber;
        EditContractNumber = value.ContractNumber;

        if (CanWorkTickets)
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

    partial void OnUserSearchTextChanged(string value) => FilterUsers();
    partial void OnAssetSearchTextChanged(string value) => FilterAssets();
    partial void OnSelectedAssetStatusFilterChanged(string value) => FilterAssets();
    partial void OnSelectedAssetDepartmentFilterChanged(string value) => FilterAssets();

    partial void OnSelectedDepartmentChanged(string value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            _ = LoadDepartmentUsersAsync(value);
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

        var user = await _db.Users.SingleOrDefaultAsync(u => u.Email.ToLower() == email);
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

        CurrentUser = user; 
        LoginPassword = string.Empty; 
        
        if (user.Role == UserRole.Employee)
        {
            CurrentPage = AppPage.Employee;
        }
        else
        {
            CurrentPage = AppPage.Dashboard;
        }

        await LoadTicketsAsync();
        await LoadUsersCacheAsync();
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

        _db.Users.Add(new User 
        { 
            FullName = RegisterName.Trim(), 
            Email = email, 
            PasswordHash = PasswordHasher.Hash(RegisterPassword), 
            Department = RegisterDepartment, 
            IsApproved = false, 
            Role = UserRole.Employee 
        });

        await _db.SaveChangesAsync();
        RegisterName = RegisterEmail = RegisterPassword = string.Empty;
        AuthMessage = "Registracija je uspješna! Sačekajte da SuperAdmin odobri vaš pristup.";
        CurrentPage = AppPage.Login;
    }

    [RelayCommand]
    private void Logout()
    {
        CurrentUser = null; 
        SelectedTicket = null;
        SelectedEmployeeTicket = null;
        SelectedAsset = null;
        Tickets.Clear(); 
        SelectedTicketComments.Clear();
        SelectedTicketWorkLogs.Clear();
        CurrentPage = AppPage.Login;
        AuthMessage = "Uspješno ste odjavljeni.";
    }

    [RelayCommand] 
    private async Task ShowDashboardAsync() 
    { 
        CurrentPage = AppPage.Dashboard; 
        await LoadTicketsAsync(); 
    }

    [RelayCommand] 
    private async Task ShowUsersAsync() 
    { 
        if (!IsSuperAdmin) return; 
        CurrentPage = AppPage.Users; 
        await LoadUsersAsync(); 
    }

    [RelayCommand] 
    private async Task ShowDepartmentAsync() 
    { 
        if (!IsSuperAdmin) return; 
        CurrentPage = AppPage.Department; 
        await LoadDepartmentOverviewAsync(); 
    }

    [RelayCommand] 
    private async Task ShowStatisticsAsync() 
    { 
        CurrentPage = AppPage.Statistics; 
        await LoadAnalyticsAsync(); 
    }

    [RelayCommand] 
    private async Task ShowAssetsAsync() 
    { 
        if (!CanWorkTickets) return; 
        CurrentPage = AppPage.Assets; 
        await LoadAssetsAsync(); 
    }

    [RelayCommand] 
    private void ShowSettings() => CurrentPage = AppPage.Settings;

    [RelayCommand] 
    private async Task ShowEmployeeAsync() 
    { 
        CurrentPage = AppPage.Employee; 
        await LoadTicketsAsync(); 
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
        var users = await _db.Users.OrderBy(u => u.FullName).ToListAsync();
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
            .OrderByDescending(t => t.CreatedAtUtc);

        if (CurrentUser.Role == UserRole.Employee) 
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
        var allStatsQuery = _db.Tickets.AsQueryable();
        if (CurrentUser.Role == UserRole.Employee)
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
            FeedbackMessage = "Ovaj tiket se više ne može mijenjati jer je završen ili nemate ovlasti."; 
            return; 
        }

        var ticket = await _db.Tickets.FindAsync(SelectedTicket.Id); 
        if (ticket is null) return;

        if (ticket.AssignedAgentId is not null && ticket.AssignedAgentId != CurrentUser.Id && !IsSuperAdmin) 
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
    private async Task AddWorkLogAsync()
    {
        if (!CanWorkTickets || SelectedTicket is null || CurrentUser is null || IsTicketReadOnly) 
        { 
            FeedbackMessage = "Ne možete dodavati radne zapise na riješene ili zatvorene tikete."; 
            return; 
        }
        if (string.IsNullOrWhiteSpace(WorkDescription)) 
        { 
            FeedbackMessage = "Molimo unesite opis izvršenog rada."; 
            return; 
        }
        if (WorkHours <= 0)
        {
            WorkHours = 0.25m;
        }

        _db.TicketWorkLogs.Add(new TicketWorkLog 
        { 
            TicketId = SelectedTicket.Id, 
            AgentId = CurrentUser.Id, 
            Description = WorkDescription.Trim(), 
            HoursSpent = WorkHours,
            LoggedAtUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(); 
        WorkDescription = string.Empty; 
        WorkHours = 0; 
        FeedbackMessage = "Radni zapis (WorkLog) je uspješno evidentiran.";
        await LoadTicketDetailsAsync(SelectedTicket.Id);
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
        var users = await _db.Users.Include(u => u.Assets).OrderBy(u => u.IsApproved).ThenBy(u => u.FullName).ToListAsync();
        Users.Clear(); 
        foreach (var user in users) Users.Add(user);
        FilterUsers();
        SelectedUser ??= FilteredUsers.FirstOrDefault();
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

    // ==================== DEDICATED ASSET MANAGEMENT LOGIC ====================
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
        if (!IsSuperAdmin || SelectedAsset is null) return;

        var asset = await _db.CompanyAssets.FindAsync(SelectedAsset.Id);
        if (asset is null) return;

        _db.CompanyAssets.Remove(asset);
        await _db.SaveChangesAsync();

        FeedbackMessage = $"Oprema '{asset.AssetTag}' je obrisana iz sistema.";
        SelectedAsset = null;
        await LoadAssetsAsync();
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
        if (!IsSuperAdmin || SelectedUser is null) return;
        var user = await _db.Users.FindAsync(SelectedUser.Id); 
        if (user is null) return;

        user.IsApproved = true; 
        user.Role = SelectedUserRole; 
        user.Department = SelectedUserDepartment;
        user.PersonalIdNumber = EditPersonalIdNumber?.Trim() ?? string.Empty;
        user.ContractNumber = EditContractNumber?.Trim() ?? string.Empty;

        await _db.SaveChangesAsync(); 
        await LoadUsersAsync(); 
        FeedbackMessage = $"Profil korisnika '{user.FullName}' je uspješno ažuriran i odobren.";
    }

    [RelayCommand]
    private async Task ToggleUserActiveAsync()
    {
        if (!IsSuperAdmin || SelectedUser is null || SelectedUser.Id == CurrentUser?.Id) return;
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
        if (!IsSuperAdmin || SelectedUser is null || SelectedUser.Id == CurrentUser?.Id) return;
        var user = await _db.Users.Include(u => u.CreatedTickets).FirstOrDefaultAsync(u => u.Id == SelectedUser.Id);
        if (user is null) return;

        var createdTicketIds = user.CreatedTickets.Select(t => t.Id).ToList();
        if (createdTicketIds.Count > 0)
        {
            _db.TicketComments.RemoveRange(_db.TicketComments.Where(c => createdTicketIds.Contains(c.TicketId)));
            _db.TicketWorkLogs.RemoveRange(_db.TicketWorkLogs.Where(w => createdTicketIds.Contains(w.TicketId)));
            _db.Tickets.RemoveRange(user.CreatedTickets);
        }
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
        if (!IsSuperAdmin || SelectedUser is null || SelectedAssetToAdd is null) return;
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
        if (!IsSuperAdmin || asset is null || SelectedUser is null) return;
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
        if (!IsSuperAdmin || string.IsNullOrWhiteSpace(NewAssetTag) || string.IsNullOrWhiteSpace(NewAssetName)) return;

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
            .OrderBy(u => u.FullName)
            .ToListAsync();

        DepartmentUsers.Clear(); 
        foreach (var user in users) DepartmentUsers.Add(user);
    }
}