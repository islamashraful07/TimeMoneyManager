using System.ComponentModel.DataAnnotations;

namespace TimeMoneyManager.Models;

public class AppNotification
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000)]
    public string Message { get; set; } = string.Empty;

    /// <summary>reminder | budget | system</summary>
    [StringLength(30)]
    public string Type { get; set; } = "system";

    public bool IsRead { get; set; }

    [StringLength(300)]
    public string? Url { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
