using System.Security.Claims;
using CampusFix.Data;
using CampusFix.Models;
using CampusFix.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusFix.Controllers;
[Authorize]
public class TicketsController(ApplicationDbContext db, DeskService desk) : Controller
{
    async Task Choices() => ViewBag.Categories = await db.Categories.OrderBy(c => c.Name).ToListAsync();
    public async Task<IActionResult> Index([FromQuery] TicketFilter filter)
    {
        await Choices();
        ViewBag.Filter = filter;
        return View(await DeskService.Rows(DeskService.Filter(desk.Visible(User), filter)).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var t = await desk.Visible(User).Include(x => x.Category).Include(x => x.Student).Include(x => x.Department).Include(x => x.Updates).FirstOrDefaultAsync(x => x.Id == id);
        if (t == null)
            return NotFound();
        ViewBag.Departments = await db.Departments.OrderBy(d => d.Name).ToListAsync();
        return View(t);
    }

    public async Task<IActionResult> Image(int id)
    {
        var item = await desk.Visible(User).Where(t => t.Id == id).Select(t => new { t.Image, t.ImageType }).FirstOrDefaultAsync();
        if (item?.Image == null)
            return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers.CacheControl = "private, no-store";
        Response.Headers["Content-Security-Policy"] = "default-src 'none'; sandbox";
        return File(item.Image, item.ImageType!);
    }

    [Authorize(Roles = "Student"), HttpGet]
    public async Task<IActionResult> Create()
    {
        await Choices();
        return View("Form", new TicketForm());
    }

    [Authorize(Roles = "Student"), HttpPost, RequestSizeLimit(4000000)]
    public Task<IActionResult> Create(TicketForm form) => Save(form, null);
    [Authorize(Roles = "Student"), HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var t = await desk.Visible(User).FirstOrDefaultAsync(x => x.Id == id);
        if (t == null)
            return NotFound();
        if (t.Status != Stage.Pending)
            return Forbid();
        await Choices();
        return View("Form", new TicketForm { Title = t.Title, Location = t.Location, Description = t.Description, CategoryId = t.CategoryId, Priority = t.Priority, Revision = t.Revision });
    }

    [Authorize(Roles = "Student"), HttpPost, RequestSizeLimit(4000000)]
    public Task<IActionResult> Edit(int id, TicketForm form) => Save(form, id);
    async Task<IActionResult> Save(TicketForm form, int? id)
    {
        var t = id.HasValue ? await desk.Visible(User).FirstOrDefaultAsync(x => x.Id == id) : new Complaint
        {
            StudentId = User.FindFirstValue(ClaimTypes.NameIdentifier)!
        };
        if (t == null)
            return NotFound();
        if (t.Status != Stage.Pending)
            return Forbid();
        if (t.Revision != form.Revision)
            return Conflict("The complaint changed. Reload the page and try again.");
        if (!await db.Categories.AnyAsync(c => c.Id == form.CategoryId))
            ModelState.AddModelError("CategoryId", "Choose an available category.");
        if (form.Attachment is { } upload)
        {
            if (upload.Length < 12 || upload.Length > 3 * 1024 * 1024)
                ModelState.AddModelError("Attachment", "Choose a PNG or JPEG under 3 MB.");
            else
            {
                using var bytes = new MemoryStream();
                await upload.CopyToAsync(bytes);
                var content = bytes.ToArray();
                var mime = CampusImage.Format(content);
                if (mime == null)
                    ModelState.AddModelError("Attachment", "Choose a valid PNG or JPEG image.");
                else
                {
                    t.Image = content;
                    t.ImageType = mime;
                }
            }
        }

        if (!ModelState.IsValid)
        {
            await Choices();
            return View("Form", form);
        }

        t.Title = form.Title.Trim();
        t.Location = form.Location.Trim();
        t.Description = form.Description.Trim();
        t.CategoryId = form.CategoryId;
        t.Priority = form.Priority;
        t.Revision++;
        t.Updates.Add(new() { Actor = User.Identity!.Name!, Status = t.Status, Note = id.HasValue ? "Complaint details edited." : "Complaint submitted." });
        if (!id.HasValue)
            db.Add(t);
        return await Commit(t, "Complaint saved.");
    }

    [Authorize(Roles = "Admin"), HttpPost]
    public async Task<IActionResult> Triage(int id, Stage status, Priority priority, int? department, string? remarks, int revision)
    {
        var t = await db.Complaints.FindAsync(id);
        if (t == null)
            return NotFound();
        if (!ModelState.IsValid || !Enum.IsDefined(status) || !Enum.IsDefined(priority) || remarks?.Length > 1200 || (department.HasValue && !await db.Departments.AnyAsync(d => d.Id == department)) || ((status == Stage.InProgress || status == Stage.Assigned) && !department.HasValue) || ((status == Stage.Resolved || status == Stage.Rejected) && string.IsNullOrWhiteSpace(remarks)))
        {
            TempData["Notice"] = "Check the assignment. Active work needs a department. Closing a complaint needs a remark (up to 1200 characters).";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (t.Revision != revision)
            return Conflict("Another user updated this complaint. Reload before saving.");
        t.Status = status;
        t.Priority = priority;
        t.DepartmentId = department;
        t.Revision++;
        var team = department.HasValue ? await db.Departments.Where(d => d.Id == department).Select(d => d.Name).SingleAsync() : "Unassigned";
        db.ComplaintUpdates.Add(new() { ComplaintId = id, Actor = User.Identity!.Name!, Status = status, Note = $"{team} · {priority} priority. {remarks?.Trim()}" });
        return await Commit(t, "Complaint updated.");
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id, int revision)
    {
        var t = await desk.Visible(User).FirstOrDefaultAsync(c => c.Id == id);
        if (t == null)
            return NotFound();
        if (!User.IsInRole("Admin") && t.Status != Stage.Pending)
            return Forbid();
        if (t.Revision != revision)
            return Conflict("Complaint changed. Reload before deleting.");
        db.Remove(t);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("Complaint changed. Reload the list.");
        }

        TempData["Notice"] = "Complaint deleted.";
        return RedirectToAction(nameof(Index));
    }

    async Task<IActionResult> Commit(Complaint t, string notice)
    {
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("Complaint changed. Reload the page and try again.");
        }

        TempData["Notice"] = notice;
        return RedirectToAction(nameof(Details), new { id = t.Id });
    }
}
