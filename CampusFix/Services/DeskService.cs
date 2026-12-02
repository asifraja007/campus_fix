using System.Security.Claims;
using CampusFix.Data;
using CampusFix.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusFix.Services;
public class DeskService(ApplicationDbContext db)
{
    public IQueryable<Complaint> Visible(ClaimsPrincipal user)
    {
        var tickets = db.Complaints.AsQueryable();
        if (user.IsInRole("Admin"))
            return tickets;
        var id = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return tickets.Where(t => t.StudentId == id);
    }

    public static IQueryable<Complaint> Filter(IQueryable<Complaint> query, TicketFilter f)
    {
        if (!string.IsNullOrWhiteSpace(f.Q))
        {
            var term = f.Q.Trim().ToLowerInvariant();
            int.TryParse(term.Replace("cf-", "").TrimStart('#'), out var number);
            query = query.Where(t => t.Id == number || t.Title.ToLower().Contains(term) || t.Location.ToLower().Contains(term));
        }

        if (f.Status.HasValue)
            query = query.Where(t => t.Status == f.Status);
        if (f.Priority.HasValue)
            query = query.Where(t => t.Priority == f.Priority);
        if (f.CategoryId.HasValue)
            query = query.Where(t => t.CategoryId == f.CategoryId);
        return query;
    }

    public static IQueryable<TicketRow> Rows(IQueryable<Complaint> query) => query.OrderByDescending(t => t.Created).ThenByDescending(t => t.Id).Select(t => new TicketRow(t.Id, t.Title, t.Location, t.Category.Name, t.Student.FullName, t.Status, t.Priority, t.Created));
    public async Task<Overview> Overview(ClaimsPrincipal user)
    {
        var query = Visible(user);
        var counts = await query.GroupBy(t => t.Status).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
        var categories = await query.GroupBy(t => t.Category.Name).Select(g => new ChartPoint(g.Key, g.Count())).ToListAsync();
        var now = DateTime.UtcNow;
        var start = new DateTime(now.Year, now.Month, 1).AddMonths(-5);
        var dates = await query.Where(t => t.Created >= start).Select(t => t.Created).ToListAsync();
        var months = Enumerable.Range(0, 6).Select(i => start.AddMonths(i)).Select(m => new ChartPoint(m.ToString("MMM yy"), dates.Count(d => d.Year == m.Year && d.Month == m.Month))).ToList();
        var students = user.IsInRole("Admin") ? await (
            from ur in db.UserRoles
            join r in db.Roles on ur.RoleId equals r.Id
            where r.Name == "Student"
            select ur.UserId).CountAsync() : 0;
        return new(counts.Values.Sum(), counts.GetValueOrDefault(Stage.Pending), counts.GetValueOrDefault(Stage.Resolved), students, months, categories, await Rows(query).Take(5).ToListAsync());
    }
}
