using CampusFix.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CampusFix.Data;
public static class Seed
{
    public static async Task Initialize(IServiceProvider services, bool demo)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync(db.Database.GetMigrations().Last());
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        var users = services.GetRequiredService<UserManager<Member>>();
        await using var tx = await db.Database.BeginTransactionAsync();
        foreach (var role in new[]
        {
            "Admin",
            "Student"
        }

        )
            if (!await roles.RoleExistsAsync(role))
                Check(await roles.CreateAsync(new(role)));
        if (!await db.Departments.AnyAsync())
        {
            db.Departments.AddRange(new[] { "Facilities", "IT Services", "Student Affairs", "Library Services" }.Select(n => new Department { Name = n }));
            db.Categories.AddRange(new[] { "Classroom", "Computer Laboratory", "Hostel", "Internet and Wi-Fi", "Library", "Electrical Maintenance", "Canteen", "Other" }.Select(n => new Category { Name = n }));
            await db.SaveChangesAsync();
        }

        async Task<Member> Create(string email, string name, string password, string role)
        {
            var existing = await users.FindByEmailAsync(email);
            if (existing != null)
                return existing;
            var member = new Member
            {
                UserName = email,
                Email = email,
                FullName = name,
                EmailConfirmed = true
            };
            Check(await users.CreateAsync(member, password));
            Check(await users.AddToRoleAsync(member, role));
            return member;
        }

        if (demo && await users.FindByEmailAsync("student@campusfix.test") == null)
        {
            await Create("admin@campusfix.test", "Avery Shah", "CampusAdmin@123", "Admin");
            var student = await Create("student@campusfix.test", "Asif Raja", "CampusStudent@123", "Student");
            var cats = await db.Categories.ToDictionaryAsync(c => c.Name);
            var departments = await db.Departments.ToDictionaryAsync(d => d.Name);
            var samples = new (string Title, string Location, string Category, Stage Status, string Department, string Detail)[]
            {
                ("Intermittent Wi-Fi during lectures", "Engineering · B204", "Internet and Wi-Fi", Stage.InProgress, "IT Services", "The connection drops during afternoon lectures."),
                ("Projector image flickers", "Main block · A103", "Classroom", Stage.Assigned, "Facilities", "The projected image flickers after ten minutes."),
                ("Reading lamp needs repair", "Library · Level 2", "Library", Stage.Pending, "Library Services", "The desk lamp near the reference shelves stays off."),
                ("Loose socket at workstation", "Computer lab · C12", "Electrical Maintenance", Stage.Resolved, "Facilities", "Socket cover is loose at the rear workstation."),
                ("Water cooler leaking", "Hostel · East wing", "Hostel", Stage.Resolved, "Facilities", "Water pools beneath the cooler near the entrance."),
                ("Keyboard keys sticking", "Lab 3 · Desk 08", "Computer Laboratory", Stage.Resolved, "IT Services", "Several keys stick on the keyboard at desk eight.")
            };
            for (int i = 0; i < samples.Length; i++)
            {
                var s = samples[i];
                var date = DateTime.UtcNow.AddDays(-i * i * 5);
                var c = new Complaint
                {
                    Title = s.Title,
                    Description = s.Detail,
                    Location = s.Location,
                    StudentId = student.Id,
                    CategoryId = cats[s.Category].Id,
                    Priority = i == 0 ? Priority.High : Priority.Normal,
                    Status = s.Status,
                    Created = date
                };
                c.Updates.Add(new() { Actor = student.FullName, Note = "Complaint submitted.", Created = date, Status = Stage.Pending });
                if (s.Status != Stage.Pending)
                {
                    c.DepartmentId = departments[s.Department].Id;
                    c.Updates.Add(new() { Actor = "Campus service desk", Status = s.Status, Created = date.AddMinutes(1), Note = s.Status == Stage.Resolved ? "Repair completed and checked by the department." : "Department notified for follow-up." });
                }

                db.Add(c);
            }
        }

        var config = services.GetRequiredService<IConfiguration>();
        if (!demo && config["Admin:Email"] is string email && config["Admin:Password"] is string pass)
            await Create(email, "Campus administrator", pass, "Admin");
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
