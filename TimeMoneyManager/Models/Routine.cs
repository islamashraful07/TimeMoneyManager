using System.ComponentModel.DataAnnotations;

namespace TimeMoneyManager.Models;

/// <summary>
/// A recurring daily/weekly routine (e.g. "Morning workout, Mon–Fri at 7:00").
/// Task instances are auto-generated 7 days ahead by RoutineService.
/// </summary>
public class Routine
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    public TimeSpan TimeOfDay { get; set; } = new(9, 0, 0);

    /// <summary>Duration in minutes; 0 = no end time.</summary>
    public int DurationMinutes { get; set; } = 30;

    /// <summary>Bitmask of weekdays: bit 0 = Sunday … bit 6 = Saturday.</summary>
    public int DaysOfWeek { get; set; } = 0b0111110; // Mon–Fri

    public int? CategoryId { get; set; }
    public Category? Category { get; set; }

    public TaskPriority Priority { get; set; } = TaskPriority.Medium;

    public int ReminderMinutes { get; set; } = 30;

    public bool IsActive { get; set; } = true;

    /// <summary>Date up to which task instances have been generated.</summary>
    public DateTime? GeneratedThrough { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
