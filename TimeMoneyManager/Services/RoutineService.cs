using Microsoft.EntityFrameworkCore;
using TimeMoneyManager.Data;
using TimeMoneyManager.Models;

namespace TimeMoneyManager.Services;

/// <summary>
/// Turns active routines into concrete TaskItem instances, 7 days ahead.
/// Idempotent: each routine tracks GeneratedThrough, and existing instances
/// (even completed/edited ones) are never duplicated.
/// </summary>
public static class RoutineService
{
    public const int HorizonDays = 7;

    public static async Task MaterializeAsync(AppDbContext db)
    {
        var today = DateTime.Today;
        var horizon = today.AddDays(HorizonDays);

        var routines = await db.Routines.Where(r => r.IsActive).ToListAsync();
        if (routines.Count == 0) return;

        // existing instance dates per routine (avoid duplicates after a reset)
        var existing = (await db.Tasks
                .Where(t => t.RoutineId != null && t.StartAt >= today)
                .Select(t => new { t.RoutineId, t.StartAt })
                .ToListAsync())
            .GroupBy(x => x.RoutineId!.Value)
            .ToDictionary(g => g.Key, g => g.Select(x => x.StartAt.Date).ToHashSet());

        var changed = false;
        foreach (var routine in routines)
        {
            var from = routine.GeneratedThrough.HasValue && routine.GeneratedThrough.Value >= today
                ? routine.GeneratedThrough.Value.AddDays(1)
                : today;

            for (var day = from; day <= horizon; day = day.AddDays(1))
            {
                if ((routine.DaysOfWeek & (1 << (int)day.DayOfWeek)) == 0) continue;
                if (existing.TryGetValue(routine.Id, out var dates) && dates.Contains(day)) continue;

                var start = day + routine.TimeOfDay;
                db.Tasks.Add(new TaskItem
                {
                    Title = routine.Name,
                    Description = routine.Description,
                    StartAt = start,
                    EndAt = routine.DurationMinutes > 0 ? start.AddMinutes(routine.DurationMinutes) : null,
                    CategoryId = routine.CategoryId,
                    Priority = routine.Priority,
                    ReminderMinutes = routine.ReminderMinutes,
                    RoutineId = routine.Id
                });
                changed = true;
            }

            if ((routine.GeneratedThrough ?? DateTime.MinValue) < horizon)
            {
                routine.GeneratedThrough = horizon;
                changed = true;
            }
        }

        if (changed) await db.SaveChangesAsync();
    }

    /// <summary>Remove not-yet-done future instances (used when a routine is edited/deactivated/deleted).</summary>
    public static async Task ClearFutureInstancesAsync(AppDbContext db, int routineId)
    {
        var now = DateTime.Now;
        var future = await db.Tasks
            .Where(t => t.RoutineId == routineId && t.StartAt >= now
                        && t.Status != TodoStatus.Completed && t.Status != TodoStatus.Cancelled)
            .ToListAsync();
        db.Tasks.RemoveRange(future);
        await db.SaveChangesAsync();
    }
}
