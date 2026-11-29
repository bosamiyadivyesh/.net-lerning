using System.ComponentModel.DataAnnotations;

namespace DN_11.Models;

public class ServiceRequest
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    public string StudentName { get; set; } = "";

    [Required, StringLength(20)]
    public string EnrollmentNo { get; set; } = "";

    [Required, EmailAddress, StringLength(120)]
    public string Email { get; set; } = "";

    [Required]
    public string Category { get; set; } = "IT Support";

    [Required, StringLength(100)]
    public string Subject { get; set; } = "";

    [Required, StringLength(700, MinimumLength = 10)]
    public string Description { get; set; } = "";

    public string Priority { get; set; } = "Medium";
    public string Status { get; set; } = "Submitted";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public string? AdminRemark { get; set; }

    // ---- Feature extension fields ----
    public string? AssignedTo { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public int? Rating { get; set; }
    public string? Feedback { get; set; }
    public List<RequestComment> Comments { get; set; } = new();
    public List<StatusHistory> History { get; set; } = new();

    public bool IsOverdue =>
        (Status == "Submitted" || Status == "In Progress") && DateTime.Now > DueDate;
}

public class UpdateRequest
{
    [Required] public string Status { get; set; } = "Submitted";
    public string Priority { get; set; } = "Medium";
    [StringLength(300)] public string? AdminRemark { get; set; }
    [StringLength(60)] public string? AssignedTo { get; set; }
}

public class RequestComment
{
    public int Id { get; set; }
    public string Author { get; set; } = "";
    public bool IsStaff { get; set; }
    public string Message { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public class NewComment
{
    [Required, StringLength(80)] public string Author { get; set; } = "";
    [Required, StringLength(400, MinimumLength = 2)] public string Message { get; set; } = "";
    public bool IsStaff { get; set; }
}

public class StatusHistory
{
    public string Status { get; set; } = "";
    public string Note { get; set; } = "";
    public DateTime At { get; set; } = DateTime.Now;
}

public class FeedbackDto
{
    [Range(1, 5)] public int Rating { get; set; }
    [StringLength(300)] public string? Feedback { get; set; }
}
