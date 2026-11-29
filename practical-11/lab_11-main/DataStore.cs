using System.Text.Json;
using DN_11.Models;

namespace DN_11.Services;

/// <summary>Thread-safe in-memory store persisted to App_Data/data.json.</summary>
public class DataStore
{
    private readonly object _gate = new();
    private readonly string _file;
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private Snapshot _data = new();

    private class Snapshot
    {
        public List<ServiceRequest> Requests { get; set; } = new();
        public List<Announcement> Announcements { get; set; } = new();
        public int NextRequestId { get; set; } = 1;
        public int NextAnnouncementId { get; set; } = 1;
        public int NextCommentId { get; set; } = 1;
    }

    public DataStore(IWebHostEnvironment env)
    {
        var dir = Path.Combine(env.ContentRootPath, "App_Data");
        Directory.CreateDirectory(dir);
        _file = Path.Combine(dir, "data.json");

        if (File.Exists(_file))
        {
            try { _data = JsonSerializer.Deserialize<Snapshot>(File.ReadAllText(_file), JsonOpts) ?? new Snapshot(); }
            catch { _data = new Snapshot(); }
        }
        if (_data.Requests.Count == 0 && _data.Announcements.Count == 0) Seed();
    }

    public static DateTime DueFor(string priority, DateTime from) => priority switch
    {
        "High" => from.AddDays(1),
        "Low" => from.AddDays(7),
        _ => from.AddDays(3)
    };

    // ---------- Requests ----------
    public List<ServiceRequest> AllRequests() { lock (_gate) return _data.Requests.ToList(); }

    public ServiceRequest? GetRequest(int id) { lock (_gate) return _data.Requests.FirstOrDefault(r => r.Id == id); }

    public ServiceRequest CreateRequest(ServiceRequest r)
    {
        lock (_gate)
        {
            r.Id = _data.NextRequestId++;
            r.CreatedAt = DateTime.Now;
            r.Status = "Submitted";
            r.DueDate = DueFor(r.Priority, r.CreatedAt);
            r.ResolvedAt = null;
            r.Rating = null;
            r.Feedback = null;
            r.Comments = new();
            r.History = new() { new StatusHistory { Status = "Submitted", Note = "Request submitted by student.", At = r.CreatedAt } };
            _data.Requests.Add(r);
            Save();
            return r;
        }
    }

    public ServiceRequest? UpdateRequest(int id, UpdateRequest u)
    {
        lock (_gate)
        {
            var r = _data.Requests.FirstOrDefault(x => x.Id == id);
            if (r is null) return null;

            var statusChanged = r.Status != u.Status;
            var priorityChanged = r.Priority != u.Priority;

            r.Status = u.Status;
            r.Priority = u.Priority;
            r.AdminRemark = u.AdminRemark;
            r.AssignedTo = string.IsNullOrWhiteSpace(u.AssignedTo) ? null : u.AssignedTo.Trim();
            if (priorityChanged && (r.Status == "Submitted" || r.Status == "In Progress"))
                r.DueDate = DueFor(r.Priority, r.CreatedAt);
            if (statusChanged)
            {
                r.ResolvedAt = u.Status == "Resolved" ? DateTime.Now : null;
                r.History.Add(new StatusHistory
                {
                    Status = u.Status,
                    Note = string.IsNullOrWhiteSpace(u.AdminRemark) ? $"Status changed to {u.Status}." : u.AdminRemark!,
                    At = DateTime.Now
                });
            }
            Save();
            return r;
        }
    }

    public bool DeleteRequest(int id)
    {
        lock (_gate)
        {
            var removed = _data.Requests.RemoveAll(r => r.Id == id) > 0;
            if (removed) Save();
            return removed;
        }
    }

    public ServiceRequest? AddComment(int id, NewComment c)
    {
        lock (_gate)
        {
            var r = _data.Requests.FirstOrDefault(x => x.Id == id);
            if (r is null) return null;
            r.Comments.Add(new RequestComment
            {
                Id = _data.NextCommentId++,
                Author = c.Author.Trim(),
                IsStaff = c.IsStaff,
                Message = c.Message.Trim(),
                CreatedAt = DateTime.Now
            });
            Save();
            return r;
        }
    }

    public ServiceRequest? SetFeedback(int id, FeedbackDto f)
    {
        lock (_gate)
        {
            var r = _data.Requests.FirstOrDefault(x => x.Id == id);
            if (r is null) return null;
            r.Rating = f.Rating;
            r.Feedback = f.Feedback?.Trim();
            Save();
            return r;
        }
    }

    // ---------- Announcements ----------
    public List<Announcement> AllAnnouncements()
    {
        lock (_gate) return _data.Announcements.OrderByDescending(a => a.CreatedAt).ToList();
    }

    public Announcement CreateAnnouncement(Announcement a)
    {
        lock (_gate)
        {
            a.Id = _data.NextAnnouncementId++;
            a.CreatedAt = DateTime.Now;
            _data.Announcements.Add(a);
            Save();
            return a;
        }
    }

    public bool DeleteAnnouncement(int id)
    {
        lock (_gate)
        {
            var removed = _data.Announcements.RemoveAll(a => a.Id == id) > 0;
            if (removed) Save();
            return removed;
        }
    }

    // ---------- Internals ----------
    private void Save()
    {
        var tmp = _file + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(_data, JsonOpts));
        File.Move(tmp, _file, overwrite: true);
    }

    private void Seed()
    {
        var now = DateTime.Now;
        ServiceRequest Make(string name, string enr, string mail, string cat, string subj, string desc,
                            string prio, string status, int daysAgo, string? remark, string? staff)
        {
            var created = now.AddDays(-daysAgo);
            var r = new ServiceRequest
            {
                Id = _data.NextRequestId++, StudentName = name, EnrollmentNo = enr, Email = mail, Category = cat,
                Subject = subj, Description = desc, Priority = prio, Status = status, CreatedAt = created,
                AdminRemark = remark, AssignedTo = staff, DueDate = DueFor(prio, created),
                History = new() { new StatusHistory { Status = "Submitted", Note = "Request submitted by student.", At = created } }
            };
            if (status != "Submitted")
                r.History.Add(new StatusHistory { Status = status, Note = remark ?? $"Status changed to {status}.", At = created.AddHours(5) });
            if (status == "Resolved") r.ResolvedAt = created.AddDays(1);
            return r;
        }

        var r1 = Make("Brij Sheth", "92400120404", "brij@example.com", "IT Support", "Wi-Fi connectivity issue",
            "Unable to connect to the campus Wi-Fi in the library reading area.", "High", "In Progress", 2,
            "Network team is checking the access point.", "Network Team");
        r1.Comments.Add(new RequestComment { Id = _data.NextCommentId++, Author = "Network Team", IsStaff = true,
            Message = "We have identified a faulty access point and are replacing it.", CreatedAt = now.AddDays(-1) });

        var r2 = Make("Dhyey Joshi", "92400120405", "dhyey@example.com", "Maintenance", "Classroom projector not working",
            "The projector in classroom C-204 does not turn on.", "Medium", "Submitted", 1, null, null);

        var r3 = Make("Jenil Delvadiya", "92400120406", "jenil@example.com", "Library", "Request to renew a book",
            "Please help renew the borrowed data structures textbook.", "Low", "Resolved", 4,
            "Renewal completed.", "Library Desk");
        r3.Rating = 5; r3.Feedback = "Quick and helpful!";

        _data.Requests.AddRange(new[] { r1, r2, r3 });

        _data.Announcements.Add(new Announcement { Id = _data.NextAnnouncementId++, Title = "IT Helpdesk Timings",
            Message = "Support desk is available Monday to Friday, 9:00 AM – 5:00 PM.", Source = "Campus IT Services",
            Level = "Info", CreatedAt = now.AddDays(-3) });
        _data.Announcements.Add(new Announcement { Id = _data.NextAnnouncementId++, Title = "Library Service Update",
            Message = "Book renewal and membership queries can be submitted through this portal.", Source = "Central Library",
            Level = "Warning", CreatedAt = now.AddDays(-2) });
        Save();
    }
}
