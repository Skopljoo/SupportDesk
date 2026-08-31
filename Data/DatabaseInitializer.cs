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
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE Users ADD COLUMN PhoneNumber TEXT NOT NULL DEFAULT ''"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE Users ADD COLUMN JobTitle TEXT NOT NULL DEFAULT ''"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE Users ADD COLUMN Bio TEXT NOT NULL DEFAULT ''"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE Users ADD COLUMN ProfilePicturePath TEXT NOT NULL DEFAULT ''"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE Users ADD COLUMN CustomRoleId INTEGER NULL"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE Users ADD COLUMN LastActiveAtUtc TEXT NULL"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE Tickets ADD COLUMN AssetId INTEGER NULL"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE Tickets ADD COLUMN ImagePath TEXT NULL"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE Tickets ADD COLUMN IsArchived INTEGER NOT NULL DEFAULT 0"); } catch { }
        try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE Tickets ADD COLUMN ArchivedAtUtc TEXT NULL"); } catch { }

        await db.Database.ExecuteSqlRawAsync(@"CREATE TABLE IF NOT EXISTS ChatConversations (
            Id INTEGER NOT NULL CONSTRAINT PK_ChatConversations PRIMARY KEY AUTOINCREMENT,
            InitiatorId INTEGER NOT NULL, ReceiverId INTEGER NOT NULL,
            Status TEXT NOT NULL, CreatedAtUtc TEXT NOT NULL, RespondedAtUtc TEXT NULL,
            FOREIGN KEY (InitiatorId) REFERENCES Users(Id) ON DELETE RESTRICT,
            FOREIGN KEY (ReceiverId) REFERENCES Users(Id) ON DELETE RESTRICT)");
        await db.Database.ExecuteSqlRawAsync("CREATE INDEX IF NOT EXISTS IX_ChatConversations_InitiatorId_ReceiverId ON ChatConversations (InitiatorId, ReceiverId)");

        await db.Database.ExecuteSqlRawAsync(@"CREATE TABLE IF NOT EXISTS SupportChatMessages (
            Id INTEGER NOT NULL CONSTRAINT PK_SupportChatMessages PRIMARY KEY AUTOINCREMENT,
            Content TEXT NOT NULL, CreatedAtUtc TEXT NOT NULL, IsRead INTEGER NOT NULL,
            SenderId INTEGER NOT NULL, RecipientId INTEGER NOT NULL,
            FOREIGN KEY (SenderId) REFERENCES Users(Id) ON DELETE RESTRICT,
            FOREIGN KEY (RecipientId) REFERENCES Users(Id) ON DELETE RESTRICT)");
        await db.Database.ExecuteSqlRawAsync("CREATE INDEX IF NOT EXISTS IX_SupportChatMessages_SenderId_RecipientId_CreatedAtUtc ON SupportChatMessages (SenderId, RecipientId, CreatedAtUtc)");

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

            db.CustomRoles.AddRange(roleSuperAdmin, roleAgent, roleEmployee);
            await db.SaveChangesAsync();
        }

        var superAdminRole = await db.CustomRoles.FirstOrDefaultAsync(r => r.Name == "SuperAdmin");
        var employeeRole = await db.CustomRoles.FirstOrDefaultAsync(r => r.Name == "Employee");

        // Očisti sve demo podatke (demo korisnike, demo tikete, demo opremu poput Lenovo/Dell mock asseta)
        var demoUsers = await db.Users.Where(u => u.Email == "amar@firma.ba" || u.Email == "lejla@firma.ba" || u.Email == "dino@firma.ba").ToListAsync();
        if (demoUsers.Count != 0)
        {
            var demoUserIds = demoUsers.Select(u => u.Id).ToList();
            var demoTickets = await db.Tickets.Where(t => demoUserIds.Contains(t.CreatedByUserId) || (t.AssignedAgentId != null && demoUserIds.Contains(t.AssignedAgentId.Value))).ToListAsync();
            var demoTicketIds = demoTickets.Select(t => t.Id).ToList();
            var demoComments = await db.TicketComments.Where(c => demoTicketIds.Contains(c.TicketId) || demoUserIds.Contains(c.AuthorId)).ToListAsync();
            var demoWorklogs = await db.TicketWorkLogs.Where(w => demoTicketIds.Contains(w.TicketId) || demoUserIds.Contains(w.AgentId)).ToListAsync();
            var demoChatMsgs = await db.SupportChatMessages.Where(m => demoUserIds.Contains(m.SenderId) || demoUserIds.Contains(m.RecipientId)).ToListAsync();
            var demoConversations = await db.ChatConversations.Where(c => demoUserIds.Contains(c.InitiatorId) || demoUserIds.Contains(c.ReceiverId)).ToListAsync();

            db.TicketComments.RemoveRange(demoComments);
            db.TicketWorkLogs.RemoveRange(demoWorklogs);
            db.SupportChatMessages.RemoveRange(demoChatMsgs);
            db.ChatConversations.RemoveRange(demoConversations);
            db.Tickets.RemoveRange(demoTickets);
            db.Users.RemoveRange(demoUsers);
            await db.SaveChangesAsync();
        }

        // Ukloni nepostojeću mock opremu (Lenovo, Dell, MacBook koji su ranije bili dodani kao seed)
        var mockAssets = await db.CompanyAssets.Where(a => a.AssetTag == "LAP-FIN-012" || a.AssetTag == "MON-FIN-044" || a.AssetTag == "LAP-IT-001" || a.AssetTag == "SRV-IT-099" || a.AssetTag == "PRN-OFF-003").ToListAsync();
        if (mockAssets.Count != 0)
        {
            db.CompanyAssets.RemoveRange(mockAssets);
            await db.SaveChangesAsync();
        }

        // Osiguraj postojanje samo jednog početnog SuperAdmin korisnika ako nema korisnika
        if (!await db.Users.AnyAsync(u => u.Role == UserRole.SuperAdmin))
        {
            var superAdmin = new User
            {
                FullName = "Super Admin",
                Email = "admin@firma.ba",
                PasswordHash = PasswordHasher.Hash("Admin123!"),
                Role = UserRole.SuperAdmin,
                Department = "Uprava",
                JobTitle = "Glavni Administrator",
                PhoneNumber = "+387 61 000 000",
                PersonalIdNumber = "0101990170001",
                ContractNumber = "ADM-001",
                Bio = "Sistemski administrator zadužen za upravljanje IT podrškom i korisničkim računima.",
                IsApproved = true,
                IsActive = true,
                CustomRoleId = superAdminRole?.Id
            };
            db.Users.Add(superAdmin);
            await db.SaveChangesAsync();
        }
        else
        {
            // Osiguraj da postojeći korisnici imaju mapiran CustomRoleId
            var existingUsers = await db.Users.Where(u => u.CustomRoleId == null).ToListAsync();
            foreach (var u in existingUsers)
            {
                u.CustomRoleId = u.Role switch
                {
                    UserRole.SuperAdmin => superAdminRole?.Id,
                    _ => employeeRole?.Id
                };
            }
            await db.SaveChangesAsync();
        }
    }
}
