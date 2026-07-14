using System.ComponentModel.DataAnnotations;

namespace TimeMoneyManager.Models;

public class TaskItem
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    public DateTime StartAt { get; set; }

    public DateTime? EndAt { get; set; }

    public bool IsAllDay { get; set; }

    public TaskPriority Priority { get; set; } = TaskPriority.Medium;

    public TodoStatus Status { get; set; } = TodoStatus.Pending;

    public int? CategoryId { get; set; }
    public Category? Category { get; set; }

    /// <summary>Minutes before StartAt to raise a reminder. 0 = no reminder.</summary>
    public int ReminderMinutes { get; set; } = 30;

    public bool ReminderSent { get; set; }

    /// <summary>Id of the synced event in Google Calendar, if pushed.</summary>
    [StringLength(128)]
    public string? GoogleEventId { get; set; }

    /// <summary>Set when this task was auto-generated from a routine.</summary>
    public int? RoutineId { get; set; }
    public Routine? Routine { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
