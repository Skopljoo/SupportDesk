using Microsoft.EntityFrameworkCore;
using TicketSistemApp.Models;

namespace TicketSistemApp.Data;

public class AppDbContext : DbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<TicketComment> TicketComments => Set<TicketComment>();
    public DbSet<TicketWorkLog> TicketWorkLogs => Set<TicketWorkLog>();
    public DbSet<CompanyAsset> CompanyAssets => Set<CompanyAsset>();
    public DbSet<CustomRole> CustomRoles => Set<CustomRole>();

    protected override void OnConfiguring(DbContextOptionsBuilder options) =>
        options.UseSqlite("Data Source=tickets.db");

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<User>().HasIndex(u => u.Email).IsUnique();
        model.Entity<CustomRole>().HasIndex(r => r.Name).IsUnique();
        model.Entity<User>().HasOne(u => u.CustomRole).WithMany(r => r.Users)
            .HasForeignKey(u => u.CustomRoleId).OnDelete(DeleteBehavior.SetNull);

        model.Entity<Ticket>().HasOne(t => t.CreatedByUser).WithMany(u => u.CreatedTickets)
            .HasForeignKey(t => t.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<Ticket>().HasOne(t => t.AssignedAgent).WithMany(u => u.AssignedTickets)
            .HasForeignKey(t => t.AssignedAgentId).OnDelete(DeleteBehavior.SetNull);
        model.Entity<TicketComment>().HasOne(c => c.Ticket).WithMany(t => t.Comments)
            .HasForeignKey(c => c.TicketId).OnDelete(DeleteBehavior.Cascade);
        model.Entity<TicketWorkLog>().HasOne(w => w.Ticket).WithMany(t => t.WorkLogs)
            .HasForeignKey(w => w.TicketId).OnDelete(DeleteBehavior.Cascade);
        model.Entity<TicketWorkLog>().Property(w => w.HoursSpent).HasPrecision(8, 2);
        model.Entity<CompanyAsset>().HasIndex(a => a.AssetTag).IsUnique();
        model.Entity<CompanyAsset>().HasOne(a => a.AssignedUser).WithMany(u => u.Assets)
            .HasForeignKey(a => a.AssignedUserId).OnDelete(DeleteBehavior.SetNull);
        model.Entity<Ticket>().HasOne(t => t.Asset).WithMany(a => a.Tickets)
            .HasForeignKey(t => t.AssetId).OnDelete(DeleteBehavior.SetNull);
    }
}
