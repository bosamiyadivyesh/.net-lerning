using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;
using DN_11.Models;
using DN_11.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSingleton<DataStore>();
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();
app.UseCors();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseSwagger();
app.UseSwaggerUI();

string[] categories = { "IT Support", "Maintenance", "Library", "Hostel", "Transport", "Other" };
string[] statuses = { "Submitted", "In Progress", "Resolved", "Rejected" };
string[] priorities = { "Low", "Medium", "High" };
string[] levels = { "Info", "Warning", "Urgent" };

app.MapGet("/api/health", () => Results.Ok(new { status = "Healthy", application = "DN-11 Smart Campus Service Portal" }));

// ---------------------------------------------------------------------------
// Service requests
// ---------------------------------------------------------------------------
IEnumerable<ServiceRequest> Filter(DataStore store, string? search, string? status, string? category, string? priority, bool overdueOnly)
{
    IEnumerable<ServiceRequest> result = store.AllRequests();
    if (!string.IsNullOrWhiteSpace(search))
        result = result.Where(x => $"{x.Id} SR-{x.Id:0000} {x.StudentName} {x.EnrollmentNo} {x.Subject} {x.Category} {x.AssignedTo}"
            .Contains(search.Trim(), StringComparison.OrdinalIgnoreCase));
    if (!string.IsNullOrWhiteSpace(status) && status != "All") result = result.Where(x => x.Status == status);
    if (!string.IsNullOrWhiteSpace(category) && category != "All") result = result.Where(x => x.Category == category);
    if (!string.IsNullOrWhiteSpace(priority) && priority != "All") result = result.Where(x => x.Priority == priority);
    if (overdueOnly) result = result.Where(x => x.IsOverdue);
    return result;
}

IEnumerable<ServiceRequest> Sort(IEnumerable<ServiceRequest> items, string? sort, string? dir)
{
    var desc = !string.Equals(dir, "asc", StringComparison.OrdinalIgnoreCase);
    int PriorityRank(ServiceRequest x) => x.Priority switch { "High" => 3, "Medium" => 2, _ => 1 };
    return (sort?.ToLowerInvariant()) switch
    {
        "priority" => desc ? items.OrderByDescending(PriorityRank).ThenByDescending(x => x.CreatedAt) : items.OrderBy(PriorityRank).ThenBy(x => x.CreatedAt),
        "status" => desc ? items.OrderByDescending(x => x.Status).ThenByDescending(x => x.CreatedAt) : items.OrderBy(x => x.Status).ThenBy(x => x.CreatedAt),
        "student" => desc ? items.OrderByDescending(x => x.StudentName) : items.OrderBy(x => x.StudentName),
        "due" => desc ? items.OrderByDescending(x => x.DueDate) : items.OrderBy(x => x.DueDate),
        _ => desc ? items.OrderByDescending(x => x.CreatedAt) : items.OrderBy(x => x.CreatedAt)
    };
}

app.MapGet("/api/requests", (DataStore store, string? search, string? status, string? category, string? priority,
                              bool? overdue, string? sort, string? dir, int? page, int? pageSize) =>
{
    var sorted = Sort(Filter(store, search, status, category, priority, overdue == true), sort, dir).ToList();
    var size = Math.Clamp(pageSize ?? 6, 1, 50);
    var totalPages = Math.Max(1, (int)Math.Ceiling(sorted.Count / (double)size));
    var current = Math.Clamp(page ?? 1, 1, totalPages);
    var items = sorted.Skip((current - 1) * size).Take(size).ToList();
    return Results.Ok(new { items, total = sorted.Count, page = current, pageSize = size, totalPages });
});

// CSV export (respects the same filters). Must be mapped before/alongside {id:int}; "export" is not an int so no clash.
app.MapGet("/api/requests/export", (DataStore store, string? search, string? status, string? category, string? priority, bool? overdue) =>
{
    var rows = Filter(store, search, status, category, priority, overdue == true).OrderBy(x => x.Id).ToList();

    static string Csv(string? value)
    {
        var v = value ?? "";
        // Neutralise spreadsheet formula injection.
        if (v.Length > 0 && "=+-@\t\r".Contains(v[0])) v = "'" + v;
        return "\"" + v.Replace("\"", "\"\"") + "\"";
    }

    var sb = new StringBuilder();
    sb.AppendLine("Id,Student,Enrollment,Email,Category,Subject,Priority,Status,AssignedTo,Created,Due,Overdue,Rating");
    foreach (var r in rows)
        sb.AppendLine(string.Join(",",
            $"SR-{r.Id:0000}", Csv(r.StudentName), Csv(r.EnrollmentNo), Csv(r.Email), Csv(r.Category), Csv(r.Subject),
            r.Priority, r.Status, Csv(r.AssignedTo),
            r.CreatedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
            r.DueDate.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
            r.IsOverdue ? "Yes" : "No", r.Rating?.ToString() ?? ""));

    var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    return Results.File(bytes, "text/csv; charset=utf-8", $"service-requests-{DateTime.Now:yyyyMMdd-HHmm}.csv");
});

app.MapGet("/api/requests/{id:int}", (DataStore store, int id) =>
    store.GetRequest(id) is { } item ? Results.Ok(item) : Results.NotFound(new { message = "Service request not found." }));

app.MapPost("/api/requests", (DataStore store, ServiceRequest request) =>
{
    var errors = Validate(request);
    if (errors.Count > 0) return Results.ValidationProblem(errors);
    if (!categories.Contains(request.Category)) return Results.BadRequest(new { message = "Invalid service category." });
    request.Priority = priorities.Contains(request.Priority) ? request.Priority : "Medium";
    var created = store.CreateRequest(request);
    return Results.Created($"/api/requests/{created.Id}", created);
});

app.MapPut("/api/requests/{id:int}", (DataStore store, int id, UpdateRequest update) =>
{
    if (store.GetRequest(id) is null) return Results.NotFound(new { message = "Service request not found." });
    var errors = Validate(update);
    if (errors.Count > 0) return Results.ValidationProblem(errors);
    if (!statuses.Contains(update.Status)) return Results.BadRequest(new { message = "Invalid status." });
    if (!priorities.Contains(update.Priority)) return Results.BadRequest(new { message = "Invalid priority." });
    return Results.Ok(store.UpdateRequest(id, update));
});

app.MapDelete("/api/requests/{id:int}", (DataStore store, int id) =>
    store.DeleteRequest(id) ? Results.NoContent() : Results.NotFound(new { message = "Service request not found." }));

// Comments / conversation thread
app.MapPost("/api/requests/{id:int}/comments", (DataStore store, int id, NewComment comment) =>
{
    var errors = Validate(comment);
    if (errors.Count > 0) return Results.ValidationProblem(errors);
    var updated = store.AddComment(id, comment);
    return updated is null ? Results.NotFound(new { message = "Service request not found." }) : Results.Ok(updated);
});

// Student feedback after resolution
app.MapPost("/api/requests/{id:int}/feedback", (DataStore store, int id, FeedbackDto dto) =>
{
    var errors = Validate(dto);
    if (errors.Count > 0) return Results.ValidationProblem(errors);
    var existing = store.GetRequest(id);
    if (existing is null) return Results.NotFound(new { message = "Service request not found." });
    if (existing.Status != "Resolved") return Results.BadRequest(new { message = "Feedback can only be given for resolved requests." });
    if (existing.Rating is not null) return Results.BadRequest(new { message = "Feedback has already been submitted." });
    return Results.Ok(store.SetFeedback(id, dto));
});

// ---------------------------------------------------------------------------
// Dashboard / insights
// ---------------------------------------------------------------------------
app.MapGet("/api/dashboard", (DataStore store) =>
{
    var all = store.AllRequests();
    var rated = all.Where(x => x.Rating.HasValue).ToList();
    var resolved = all.Where(x => x.Status == "Resolved" && x.ResolvedAt.HasValue).ToList();
    return Results.Ok(new
    {
        total = all.Count,
        submitted = all.Count(x => x.Status == "Submitted"),
        inProgress = all.Count(x => x.Status == "In Progress"),
        resolved = all.Count(x => x.Status == "Resolved"),
        rejected = all.Count(x => x.Status == "Rejected"),
        highPriority = all.Count(x => x.Priority == "High"),
        overdue = all.Count(x => x.IsOverdue),
        avgRating = rated.Count == 0 ? (double?)null : Math.Round(rated.Average(x => x.Rating!.Value), 1),
        ratingCount = rated.Count,
        resolutionRate = all.Count == 0 ? 0 : (int)Math.Round(100.0 * all.Count(x => x.Status == "Resolved") / all.Count),
        avgResolutionHours = resolved.Count == 0 ? (double?)null : Math.Round(resolved.Average(x => (x.ResolvedAt!.Value - x.CreatedAt).TotalHours), 1),
        byCategory = categories.Select(c => new { name = c, count = all.Count(x => x.Category == c) })
    });
});

// ---------------------------------------------------------------------------
// Announcements
// ---------------------------------------------------------------------------
app.MapGet("/api/announcements", (DataStore store) => Results.Ok(store.AllAnnouncements()));

app.MapPost("/api/announcements", (DataStore store, Announcement announcement) =>
{
    var errors = Validate(announcement);
    if (errors.Count > 0) return Results.ValidationProblem(errors);
    if (!levels.Contains(announcement.Level)) announcement.Level = "Info";
    var created = store.CreateAnnouncement(announcement);
    return Results.Created($"/api/announcements/{created.Id}", created);
});

app.MapDelete("/api/announcements/{id:int}", (DataStore store, int id) =>
    store.DeleteAnnouncement(id) ? Results.NoContent() : Results.NotFound(new { message = "Announcement not found." }));

app.Run();

static Dictionary<string, string[]> Validate(object model)
{
    var results = new List<ValidationResult>();
    Validator.TryValidateObject(model, new ValidationContext(model), results, true);
    return results
        .SelectMany(x => (x.MemberNames.Any() ? x.MemberNames : new[] { "model" })
            .Select(member => new { member, error = x.ErrorMessage ?? "Invalid value." }))
        .GroupBy(x => x.member)
        .ToDictionary(g => g.Key, g => g.Select(x => x.error).ToArray());
}
