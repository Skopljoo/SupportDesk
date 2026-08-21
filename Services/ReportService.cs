using Microsoft.EntityFrameworkCore;
using TicketSistemApp.Data;
using TicketSistemApp.Models;

namespace TicketSistemApp.Services;

public record AdminMonthlyStatistic(string AgentName, int ResolvedTickets, decimal TotalHours, double AvgResolutionHours);
public record CategoryStatistic(string Category, int TicketCount, double Percentage);

public class ReportService(AppDbContext db)
{
    public async Task<List<AdminMonthlyStatistic>> GetMonthlyAdminStatisticsAsync(int year, int month)
    {
        var start = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = start.AddMonths(1);

        var tickets = await db.Tickets.AsNoTracking()
            .Include(t => t.AssignedAgent)
            .Include(t => t.WorkLogs)
            .Where(t => t.AssignedAgentId != null && t.ResolvedAtUtc >= start && t.ResolvedAtUtc < end)
            .ToListAsync();

        return tickets
            .GroupBy(t => t.AssignedAgent?.FullName ?? "Nepoznat agent")
            .Select(g => new AdminMonthlyStatistic(
                g.Key,
                g.Count(),
                g.SelectMany(t => t.WorkLogs).Sum(w => w.HoursSpent),
                g.Average(t => (t.ResolvedAtUtc!.Value - t.CreatedAtUtc).TotalHours)
            ))
            .OrderByDescending(x => x.ResolvedTickets)
            .ToList();
    }

    public async Task<List<CategoryStatistic>> GetCategoryDistributionAsync()
    {
        var total = await db.Tickets.CountAsync();
        if (total == 0) return [];

        var groups = await db.Tickets.AsNoTracking()
            .GroupBy(t => t.Category)
            .Select(g => new { Category = g.Key, Count = g.Count() })
            .OrderByDescending(g => g.Count)
            .ToListAsync();

        return groups.Select(g => new CategoryStatistic(
            g.Category,
            g.Count,
            Math.Round((double)g.Count / total * 100, 1)
        )).ToList();
    }
}

