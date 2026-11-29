using System.ComponentModel.DataAnnotations;

namespace DN_11.Models;

public class Announcement
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    public string Title { get; set; } = "";

    [Required, StringLength(300, MinimumLength = 5)]
    public string Message { get; set; } = "";

    [Required, StringLength(60)]
    public string Source { get; set; } = "Campus Services";

    public string Level { get; set; } = "Info"; // Info | Warning | Urgent
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
