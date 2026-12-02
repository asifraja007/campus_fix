using CampusFix.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CampusFix.Data;
public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<Member>(options)
{
    public DbSet<Complaint> Complaints => Set<Complaint>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<ComplaintUpdate> ComplaintUpdates => Set<ComplaintUpdate>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        model.Entity<Category>().Property(c => c.Name).UseCollation("NOCASE");
        model.Entity<Category>().HasIndex(c => c.Name).IsUnique();
        model.Entity<Complaint>().HasOne(c => c.Category).WithMany().OnDelete(DeleteBehavior.Restrict);
        model.Entity<Complaint>().HasIndex(c => c.Created);
    }
}
