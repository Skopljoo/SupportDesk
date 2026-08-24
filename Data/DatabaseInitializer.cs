using Microsoft.EntityFrameworkCore;
using TicketSistemApp.Models;
using TicketSistemApp.Security;

namespace TicketSistemApp.Data;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync()
    {
        await using var db = new AppDbContext();
        await db.Database.EnsureCreatedAsync();

        // Migracija kolona i tabela u razvoju
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE Users ADD COLUMN Department TEXT NOT NULL DEFAULT 'Neraspoređen'"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE Users ADD COLUMN IsApproved INTEGER NOT NULL DEFAULT 1"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE Users ADD COLUMN PersonalIdNumber TEXT NOT NULL DEFAULT ''"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE Users ADD COLUMN ContractNumber TEXT NOT NULL DEFAULT ''"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE Users ADD COLUMN CustomRoleId INTEGER NULL"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE Tickets ADD COLUMN AssetId INTEGER NULL"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE Tickets ADD COLUMN ImagePath TEXT NULL"); } catch { }

        await db.Database.ExecuteSqlRawAsync(@"CREATE TABLE IF NOT EXISTS CompanyAssets (
            Id INTEGER NOT NULL CONSTRAINT PK_CompanyAssets PRIMARY KEY AUTOINCREMENT,
            AssetTag TEXT NOT NULL, Name TEXT NOT NULL, Department TEXT NOT NULL,
            IsActive INTEGER NOT NULL, AssignedUserId INTEGER NULL)");

        await db.Database.ExecuteSqlRawAsync(@"CREATE TABLE IF NOT EXISTS CustomRoles (
            Id INTEGER NOT NULL CONSTRAINT PK_CustomRoles PRIMARY KEY AUTOINCREMENT,
            Name TEXT NOT NULL, Description TEXT NOT NULL, IsSystemRole INTEGER NOT NULL,
            CanViewAllTickets INTEGER NOT NULL, CanClaimAndEditTickets INTEGER NOT NULL,
            CanAddWorkLogs INTEGER NOT NULL, CanPostComments INTEGER NOT NULL,
            CanManageAssets INTEGER NOT NULL, CanManageUsers INTEGER NOT NULL,
            CanViewDepartments INTEGER NOT NULL, CanViewReports INTEGER NOT NULL,
            CanManageRoles INTEGER NOT NULL, CanDeleteRecords INTEGER NOT NULL)");

        // 1. Osiguraj postojanje uloga (RBAC)
        if (!await db.CustomRoles.AnyAsync())
        {
            var roleSuperAdmin = new CustomRole
            {
                Name = "SuperAdmin",
                Description = "Glavni administrator sa punim pravom pristupa svim funkcijama, ulogama i brisanju podataka.",
                IsSystemRole = true,
                CanViewAllTickets = true,
                CanClaimAndEditTickets = true,
                CanAddWorkLogs = true,
                CanPostComments = true,
                CanManageAssets = true,
                CanManageUsers = true,
                CanViewDepartments = true,
                CanViewReports = true,
                CanManageRoles = true,
                CanDeleteRecords = true
            };

            var roleAgent = new CustomRole
            {
                Name = "IT Agent",
                Description = "Standardni IT podrška agent za preuzimanje tiketa, unos radnih sati i upravljanje opremom.",
                IsSystemRole = false,
                CanViewAllTickets = true,
                CanClaimAndEditTickets = true,
                CanAddWorkLogs = true,
                CanPostComments = true,
                CanManageAssets = true,
                CanManageUsers = false,
                CanViewDepartments = false,
                CanViewReports = true,
                CanManageRoles = false,
                CanDeleteRecords = false
            };

            var roleJuniorAgent = new CustomRole
            {
                Name = "Junior Agent",
                Description = "Početni agent za pregled tiketa i komunikaciju s korisnicima; bez evidencije sati i upravljanja opremom.",
                IsSystemRole = false,
                CanViewAllTickets = true,
                CanClaimAndEditTickets = true,
                CanAddWorkLogs = false,
                CanPostComments = true,
                CanManageAssets = false,
                CanManageUsers = false,
                CanViewDepartments = false,
                CanViewReports = false,
                CanManageRoles = false,
                CanDeleteRecords = false
            };

            var roleAssetManager = new CustomRole
            {
                Name = "Oprema Menadžer",
                Description = "Administrator zadužen za unos novih laptopa, evidenciju serijskih brojeva i zaduženja zaposlenika.",
                IsSystemRole = false,
                CanViewAllTickets = true,
                CanClaimAndEditTickets = false,
                CanAddWorkLogs = false,
                CanPostComments = true,
                CanManageAssets = true,
                CanManageUsers = false,
                CanViewDepartments = false,
                CanViewReports = false,
                CanManageRoles = false,
                CanDeleteRecords = false
            };

            var roleEmployee = new CustomRole
            {
                Name = "Employee",
                Description = "Standardni zaposlenik sa pristupom korisničkom portalu za prijavu problema i praćenje statusa.",
                IsSystemRole = true,
                CanViewAllTickets = false,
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

            db.CustomRoles.AddRange(roleSuperAdmin, roleAgent, roleJuniorAgent, roleAssetManager, roleEmployee);
            await db.SaveChangesAsync();
        }

        var superAdminRole = await db.CustomRoles.FirstOrDefaultAsync(r => r.Name == "SuperAdmin");
        var itAgentRole = await db.CustomRoles.FirstOrDefaultAsync(r => r.Name == "IT Agent");
        var employeeRole = await db.CustomRoles.FirstOrDefaultAsync(r => r.Name == "Employee");

        if (await db.Users.AnyAsync()) 
        {
            // Osiguraj da postojeći korisnici imaju mapiran CustomRoleId
            var existingUsers = await db.Users.Where(u => u.CustomRoleId == null).ToListAsync();
            foreach (var u in existingUsers)
            {
                u.CustomRoleId = u.Role switch
                {
                    UserRole.SuperAdmin => superAdminRole?.Id,
                    UserRole.Agent => itAgentRole?.Id,
                    _ => employeeRole?.Id
                };
            }

            if (!await db.CompanyAssets.AnyAsync())
            {
                var users = await db.Users.ToListAsync();
                var emp = users.FirstOrDefault(u => u.Role == UserRole.Employee);
                var it = users.FirstOrDefault(u => u.Role == UserRole.Agent);
                db.CompanyAssets.AddRange(
                    new CompanyAsset { AssetTag = "LAP-FIN-012", Name = "Lenovo ThinkPad T14 Gen 3", Department = "Finansije", AssignedUserId = emp?.Id },
                    new CompanyAsset { AssetTag = "MON-FIN-044", Name = "Dell UltraSharp 27\" 4K", Department = "Finansije", AssignedUserId = emp?.Id },
                    new CompanyAsset { AssetTag = "LAP-IT-001", Name = "MacBook Pro 16\" M3 Max", Department = "IT", AssignedUserId = it?.Id },
                    new CompanyAsset { AssetTag = "SRV-IT-099", Name = "Dell PowerEdge R750 Server", Department = "IT" },
                    new CompanyAsset { AssetTag = "PRN-OFF-003", Name = "HP LaserJet Enterprise MFP", Department = "Operacije" }
                );
            }

            await db.SaveChangesAsync();
            return;
        }

        var employee = new User { FullName = "Amar Kovacevic", Email = "amar@firma.ba", PasswordHash = PasswordHasher.Hash("Demo123!"), Role = UserRole.Employee, Department = "Finansije", PersonalIdNumber = "1203995170012", ContractNumber = "UG-2024-089", IsApproved = true, CustomRoleId = employeeRole?.Id };
        var agent = new User { FullName = "Lejla Hadzic", Email = "lejla@firma.ba", PasswordHash = PasswordHasher.Hash("Demo123!"), Role = UserRole.Agent, Department = "IT", PersonalIdNumber = "0506992175023", ContractNumber = "UG-2023-014", IsApproved = true, CustomRoleId = itAgentRole?.Id };
        var manager = new User { FullName = "Super Admin", Email = "admin@firma.ba", PasswordHash = PasswordHasher.Hash("Admin123!"), Role = UserRole.SuperAdmin, Department = "IT", PersonalIdNumber = "1811988170055", ContractNumber = "UG-2021-001", IsApproved = true, CustomRoleId = superAdminRole?.Id };
        var pendingUser = new User { FullName = "Dino Mehmedovic", Email = "dino@firma.ba", PasswordHash = PasswordHasher.Hash("Demo123!"), Role = UserRole.Employee, Department = "Prodaja", PersonalIdNumber = "2408996170088", ContractNumber = "UG-2024-112", IsApproved = false, CustomRoleId = employeeRole?.Id };

        db.Users.AddRange(employee, agent, manager, pendingUser);
        await db.SaveChangesAsync();

        var asset1 = new CompanyAsset { AssetTag = "LAP-FIN-012", Name = "Lenovo ThinkPad T14 Gen 3", Department = "Finansije", AssignedUserId = employee.Id };
        var asset2 = new CompanyAsset { AssetTag = "MON-FIN-044", Name = "Dell UltraSharp 27\" 4K", Department = "Finansije", AssignedUserId = employee.Id };
        var asset3 = new CompanyAsset { AssetTag = "LAP-IT-001", Name = "MacBook Pro 16\" M3 Max", Department = "IT", AssignedUserId = agent.Id };
        var asset4 = new CompanyAsset { AssetTag = "PRN-OFF-003", Name = "HP LaserJet Enterprise MFP", Department = "Operacije" };
        db.CompanyAssets.AddRange(asset1, asset2, asset3, asset4);
        await db.SaveChangesAsync();

        var ticket1 = new Ticket { 
            Title = "VPN pristup ne radi", 
            Description = "Nakon ažuriranja operativnog sistema nije moguć pristup internim servisima. Javlja se greška certifikata.", 
            Category = "Mreža", 
            Priority = TicketPriority.Urgent, 
            Status = TicketStatus.Open,
            CreatedByUserId = employee.Id,
            AssetId = asset1.Id
        };
        var ticket2 = new Ticket { 
            Title = "Instalacija PDF alata", 
            Description = "Potreban je Adobe Acrobat Pro alat za potpisivanje ugovora i dokumenata u odjelu Finansija.", 
            Category = "Softver", 
            Priority = TicketPriority.Medium, 
            Status = TicketStatus.InProgress, 
            CreatedByUserId = employee.Id, 
            AssignedAgentId = agent.Id,
            AssetId = asset1.Id
        };
        var ticket3 = new Ticket { 
            Title = "Zamjena tonera u printeru", 
            Description = "Printer u prizemlju javlja da je crni toner potrošen. Zamjenski toner je u skladištu.", 
            Category = "Hardver", 
            Priority = TicketPriority.Low, 
            Status = TicketStatus.Resolved, 
            CreatedByUserId = employee.Id, 
            AssignedAgentId = agent.Id,
            ResolvedAtUtc = DateTime.UtcNow.AddHours(-3),
            AssetId = asset4.Id
        };

        db.Tickets.AddRange(ticket1, ticket2, ticket3);
        await db.SaveChangesAsync();

        db.TicketComments.AddRange(
            new TicketComment { TicketId = ticket2.Id, AuthorId = agent.Id, Content = "Zahtjev je zaprimljen. Pripremam licencu za instalaciju.", CreatedAtUtc = DateTime.UtcNow.AddHours(-2) },
            new TicketComment { TicketId = ticket2.Id, AuthorId = employee.Id, Content = "Hvala, javi kada možemo pokrenuti instalaciju.", CreatedAtUtc = DateTime.UtcNow.AddHours(-1) }
        );

        db.TicketWorkLogs.AddRange(
            new TicketWorkLog { TicketId = ticket2.Id, AgentId = agent.Id, Description = "Konfiguracija korisničkog naloga na Adobe Cloud portalu i dodjela licence.", HoursSpent = 0.5m, LoggedAtUtc = DateTime.UtcNow.AddHours(-1) },
            new TicketWorkLog { TicketId = ticket3.Id, AgentId = agent.Id, Description = "Zamijenjen toner na HP LaserJet štampaču i odrađen testni ispis.", HoursSpent = 0.25m, LoggedAtUtc = DateTime.UtcNow.AddHours(-3) }
        );

        await db.SaveChangesAsync();
    }
}