using System.Text;
using CampusFix.Data;
using CampusFix.Models;
using CampusFix.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusFix.Controllers;
[Authorize(Roles = "Admin")]
public class AdminController(ApplicationDbContext db, UserManager<Member> users) : Controller
{
    public async Task<IActionResult> Categories() => View(await db.Categories.OrderBy(c => c.Name).ToListAsync());
    [HttpPost]
    public async Task<IActionResult> SaveCategory(int? id, string? name)
    {
        name = name?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > 60 || await db.Categories.AnyAsync(c => c.Name == name && c.Id != id))
        {
            TempData["Notice"] = "Enter a unique category name (1–60 characters).";
            return RedirectToAction(nameof(Categories));
        }

        var c = id.HasValue ? await db.Categories.FindAsync(id.Value) : new Category();
        if (c == null)
            return NotFound();
        c.Name = name;
        if (id == null)
            db.Add(c);
        try
        {
            await db.SaveChangesAsync();
            TempData["Notice"] = "Category saved.";
        }
        catch (DbUpdateException)
        {
            TempData["Notice"] = "Category changed. Check the current list.";
        }

        return RedirectToAction(nameof(Categories));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        var c = await db.Categories.FindAsync(id);
        if (c == null)
            return NotFound();
        db.Remove(c);
        try
        {
            await db.SaveChangesAsync();
            TempData["Notice"] = "Category removed.";
        }
        catch (DbUpdateException)
        {
            TempData["Notice"] = "This category is linked to complaints and must be kept.";
        }

        return RedirectToAction(nameof(Categories));
    }

    public async Task<IActionResult> Students() => View((await users.GetUsersInRoleAsync("Student")).OrderBy(u => u.FullName).ToList());
    [HttpPost]
    public async Task<IActionResult> Access(string id, bool suspend)
    {
        var u = await users.FindByIdAsync(id);
        if (u == null || !await users.IsInRoleAsync(u, "Student"))
            return NotFound();
        await using var tx = await db.Database.BeginTransactionAsync();
        var result = await users.SetLockoutEndDateAsync(u, suspend ? DateTimeOffset.MaxValue : null);
        if (result.Succeeded)
            result = await users.UpdateSecurityStampAsync(u);
        if (result.Succeeded)
            await tx.CommitAsync();
        TempData["Notice"] = result.Succeeded ? "Student access updated." : "Student changed. Try again.";
        return RedirectToAction(nameof(Students));
    }

    IQueryable<TicketRow> Report(TicketFilter filter, DateOnly? from, DateOnly? to)
    {
        var q = DeskService.Filter(db.Complaints, filter);
        if (from.HasValue)
        {
            var start = from.Value.ToDateTime(TimeOnly.MinValue);
            q = q.Where(t => t.Created >= start);
        }

        if (to.HasValue)
        {
            var end = to.Value.ToDateTime(TimeOnly.MaxValue);
            q = q.Where(t => t.Created <= end);
        }

        return DeskService.Rows(q);
    }

    public async Task<IActionResult> Reports([FromQuery] TicketFilter filter, DateOnly? from, DateOnly? to)
    {
        ViewBag.Filter = filter;
        ViewBag.Categories = await db.Categories.OrderBy(c => c.Name).ToListAsync();
        return View(await Report(filter, from, to).ToListAsync());
    }

    public async Task<IActionResult> Export([FromQuery] TicketFilter filter, DateOnly? from, DateOnly? to)
    {
        var rows = await Report(filter, from, to).ToListAsync();
        var csv = new StringBuilder("ID,Title,Location,Student,Category,Priority,Status,Submitted UTC\r\n");
        foreach (var r in rows)
            csv.AppendLine(string.Join(",", new[] { r.Id.ToString(), r.Title, r.Location, r.Student, r.Category, r.Priority.ToString(), Labels.StageName(r.Status), r.Created.ToString("yyyy-MM-dd HH:mm") }.Select(CsvCell)));
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray(), "text/csv", "CampusFix-complaints.csv");
    }

    static string CsvCell(string value)
    {
        if (value.TrimStart().FirstOrDefault()is '=' or '+' or '-' or '@' || value.StartsWith('\t') || value.StartsWith('\r'))
            value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
