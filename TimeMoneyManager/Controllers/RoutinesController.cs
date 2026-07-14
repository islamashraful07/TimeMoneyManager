using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TimeMoneyManager.Data;
using TimeMoneyManager.Models;
using TimeMoneyManager.Services;

namespace TimeMoneyManager.Controllers;

public class RoutinesController : Controller
{
    private readonly AppDbContext _db;

    public RoutinesController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        ViewBag.Categories = await _db.Categories
            .Where(c => c.Kind == CategoryKind.Task).OrderBy(c => c.Name).ToListAsync();
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var routines = await _db.Routines.Include(r => r.Category)
            .OrderByDescending(r => r.IsActive).ThenBy(r => r.TimeOfDay).ToListAsync();

        return Json(routines.Select(r => new
        {
            id = r.Id,
            name = r.Name,
            description = r.Description,
            timeOfDay = r.TimeOfDay.ToString(@"hh\:mm"),
            durationMinutes = r.DurationMinutes,
            daysOfWeek = r.DaysOfWeek,
            categoryId = r.CategoryId,
            categoryName = r.Category?.Name,
            categoryColor = r.Category?.Color ?? "#6366f1",
            categoryIcon = r.Category?.Icon ?? "bi-arrow-repeat",
            priority = (int)r.Priority,
            reminderMinutes = r.ReminderMinutes,
            isActive = r.IsActive
        }));
    }

    public class RoutineInput
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string? Description { get; set; }
        public string TimeOfDay { get; set; } = "09:00";
        public int DurationMinutes { get; set; } = 30;
        public int DaysOfWeek { get; set; }
        public int? CategoryId { get; set; }
        public int Priority { get; set; } = 1;
        public int ReminderMinutes { get; set; } = 30;
        public bool IsActive { get; set; } = true;
    }

    [HttpPost]
    public async Task<IActionResult> Save([FromForm] RoutineInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Name))
            return BadRequest(new { message = "Routine name is required." });
        if (input.DaysOfWeek <= 0 || input.DaysOfWeek > 127)
            return BadRequest(new { message = "Pick at least one day of the week." });
        if (!TimeSpan.TryParse(input.TimeOfDay, out var timeOfDay))
            return BadRequest(new { message = "Invalid time." });

        Routine routine;
        if (input.Id > 0)
        {
            var existing = await _db.Routines.FindAsync(input.Id);
            if (existing == null) return NotFound();
            routine = existing;
            // schedule changed → regenerate future instances
            await RoutineService.ClearFutureInstancesAsync(_db, routine.Id);
            routine.GeneratedThrough = null;
        }
        else
        {
            routine = new Routine();
            _db.Routines.Add(routine);
        }

        routine.Name = input.Name.Trim();
        routine.Description = input.Description?.Trim();
        routine.TimeOfDay = timeOfDay;
        routine.DurationMinutes = Math.Max(0, input.DurationMinutes);
        routine.DaysOfWeek = input.DaysOfWeek;
        routine.CategoryId = input.CategoryId;
        routine.Priority = (TaskPriority)Math.Clamp(input.Priority, 0, 3);
        routine.ReminderMinutes = Math.Max(0, input.ReminderMinutes);
        routine.IsActive = input.IsActive;

        await _db.SaveChangesAsync();
        await RoutineService.MaterializeAsync(_db); // instances appear on the calendar right away

        return Json(new { ok = true, id = routine.Id });
    }

    [HttpPost]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var routine = await _db.Routines.FindAsync(id);
        if (routine == null) return NotFound();

        routine.IsActive = !routine.IsActive;
        if (!routine.IsActive)
        {
            await RoutineService.ClearFutureInstancesAsync(_db, id);
        }
        else
        {
            routine.GeneratedThrough = null;
            await _db.SaveChangesAsync();
            await RoutineService.MaterializeAsync(_db);
        }
        await _db.SaveChangesAsync();
        return Json(new { ok = true, isActive = routine.IsActive });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var routine = await _db.Routines.FindAsync(id);
        if (routine == null) return NotFound();

        await RoutineService.ClearFutureInstancesAsync(_db, id);
        _db.Routines.Remove(routine);
        await _db.SaveChangesAsync();
        return Json(new { ok = true });
    }
}
