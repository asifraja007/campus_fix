using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace CampusFix.Models;
public enum Stage
{
    Pending,
    Assigned,
    [Display(Name = "In progress")]
    InProgress,
    Resolved,
    Rejected
}

public enum Priority
{
    Low,
    Normal,
    High,
    Urgent
}

public class Member : IdentityUser
{
    [Required, StringLength(80)]
    public string FullName { get; set; } = "";
}

public class Category
{
    public int Id { get; set; }

    [Required, StringLength(60)]
    public string Name { get; set; } = "";
}

public class Department
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

public class Complaint
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Location { get; set; } = "";
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }
    public string StudentId { get; set; } = "";
    public Member Student { get; set; } = null!;
    public DateTime Created { get; set; } = DateTime.UtcNow;
    public Stage Status { get; set; }
    public Priority Priority { get; set; }
    public byte[]? Image { get; set; }
    public string? ImageType { get; set; }

    [ConcurrencyCheck]
    public int Revision { get; set; }
    public List<ComplaintUpdate> Updates { get; set; } = [];
}

public class ComplaintUpdate
{
    public int Id { get; set; }
    public int ComplaintId { get; set; }
    public string Actor { get; set; } = "";
    public string Note { get; set; } = "";
    public Stage Status { get; set; }
    public DateTime Created { get; set; } = DateTime.UtcNow;
}

public class TicketForm
{
    [Required, StringLength(100, MinimumLength = 5)]
    public string Title { get; set; } = "";

    [Required, StringLength(100, MinimumLength = 2)]
    public string Location { get; set; } = "";

    [Required, StringLength(2500, MinimumLength = 10)]
    public string Description { get; set; } = "";

    [Range(1, int.MaxValue), Display(Name = "Category")]
    public int CategoryId { get; set; }

    [EnumDataType(typeof(Priority))]
    public Priority Priority { get; set; } = Priority.Normal;
    public IFormFile? Attachment { get; set; }
    public int Revision { get; set; }
}

public class LoginForm
{
    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = "";
}

public class RegisterForm : LoginForm
{
    [Required, StringLength(80), Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    [Required, Compare(nameof(Password)), DataType(DataType.Password), Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = "";
}

public class ProfileForm
{
    [Required, StringLength(80), Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    [Phone, StringLength(24), Display(Name = "Phone number")]
    public string? Phone { get; set; }
}

public record TicketRow(int Id, string Title, string Location, string Category, string Student, Stage Status, Priority Priority, DateTime Created);
public record ChartPoint(string Label, int Count);
public record Overview(int Total, int Pending, int Resolved, int Students, List<ChartPoint> Months, List<ChartPoint> Categories, List<TicketRow> Recent);
public record TicketFilter(string? Q, Stage? Status, int? CategoryId, Priority? Priority);
