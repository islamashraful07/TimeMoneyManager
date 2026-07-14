using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TimeMoneyManager.Data;
using TimeMoneyManager.Models;
using TimeMoneyManager.Services;

namespace TimeMoneyManager.Controllers;

public class TasksController : Controller
{
    private readonly AppDbContext _db;
    private readonly GoogleCalendarService _google;
    private readonly ILogger<TasksController> _logger;

    public TasksController(AppDbContext db, GoogleCalendarService google, ILogger<TasksController> logger)
    {
        _db = db;
        _google = google;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.Categories = await _db.Categories
            .Where(c => c.Kind == CategoryKind.Task).OrderBy(c => c.Name).ToListAsync();
        ViewBag.GoogleConnected = await _google.IsConnectedAsync();
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> List(string? filter, string? search, int? categoryId)
    {
        var now = DateTime.Now;
        var today = DateTime.Today;
        var q = _db.Tasks.Include(t => t.Category).AsQueryable();

        switch (filter)
        {
            case "today":
                q = q.Where(t => t.StartAt >= today && t.StartAt < today.AddDays(1) && t.Status != TodoStatus.Cancelled);
                break;
            case "upcoming":
                q = q.Where(t => t.StartAt >= today.AddDays(1) && t.Status == TodoStatus.Pending || t.StartAt >= today.AddDays(1) && t.Status == TodoStatus.InProgress);
                break;
            case "overdue":
                q = q.Where(t => t.StartAt < now && t.Status != TodoStatus.Completed && t.Status != TodoStatus.Cancelled);
                break;
            case "completed":
                q = q.Where(t => t.Status == TodoStatus.Completed);
                break;
        }

        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(t => t.Title.Contains(search) || (t.Description != null && t.Description.Contains(search)));

        if (categoryId.HasValue)
            q = q.Where(t => t.CategoryId == categoryId);

        var items = await q.OrderBy(t => t.StartAt).Take(300).ToListAsync();
        return Json(items.Select(ToDto));
    }

    [HttpGet]
    public async Task<IActionResult> Get(int id)
    {
        var task = await _db.Tasks.Include(t => t.Category).FirstOrDefaultAsync(t => t.Id == id);
        if (task == null) return NotFound();
        return Json(ToDto(task));
    }

    public class TaskInput
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string? Description { get; set; }
        public DateTime StartAt { get; set; }
        public DateTime? EndAt { get; set; }
        public bool IsAllDay { get; set; }
        public int Priority { get; set; } = 1;
        public int Status { get; set; }
        public int? CategoryId { get; set; }
        public int ReminderMinutes { get; set; } = 30;
        public bool SyncToGoogle { get; set; }
    }

    [HttpPost]
    public async Task<IActionResult> Save([FromForm] TaskInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Title))
            return BadRequest(new { message = "Title is required." });
        if (input.EndAt.HasValue && input.EndAt < input.StartAt)
            return BadRequest(new { message = "End time must be after start time." });

        TaskItem task;
        if (input.Id > 0)
        {
            var existing = await _db.Tasks.FindAsync(input.Id);
            if (existing == null) return NotFound();
            task = existing;
            // reschedule ⇒ re-arm the reminder
            if (task.StartAt != input.StartAt) task.ReminderSent = false;
        }
        else
        {
            task = new TaskItem();
            _db.Tasks.Add(task);
        }

        task.Title = input.Title.Trim();
        task.Description = input.Description?.Trim();
        task.StartAt = input.StartAt;
        task.EndAt = input.EndAt;
        task.IsAllDay = input.IsAllDay;
        task.Priority = (TaskPriority)Math.Clamp(input.Priority, 0, 3);
        task.Status = (TodoStatus)Math.Clamp(input.Status, 0, 3);
        task.CategoryId = input.CategoryId;
        task.ReminderMinutes = Math.Max(0, input.ReminderMinutes);

        await _db.SaveChangesAsync();

        var googleSynced = false;
        if ((input.SyncToGoogle || !string.IsNullOrEmpty(task.GoogleEventId)) && await _google.IsConnectedAsync())
        {
            try
            {
                task.GoogleEventId = await _google.PushTaskAsync(task);
                await _db.SaveChangesAsync();
                googleSynced = task.GoogleEventId != null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Google sync failed for task {TaskId}", task.Id);
            }
        }

        return Json(new { ok = true, id = task.Id, googleSynced });
    }

    [HttpPost]
    public async Task<IActionResult> SetStatus(int id, int status)
    {
        var task = await _db.Tasks.FindAsync(id);
        if (task == null) return NotFound();
        task.Status = (TodoStatus)Math.Clamp(status, 0, 3);
        await _db.SaveChangesAsync();
        return Json(new { ok = true });
    }

    /// <summary>Called by calendar drag &amp; drop / resize.</summary>
    [HttpPost]
    public async Task<IActionResult> Move(int id, DateTime startAt, DateTime? endAt, bool isAllDay)
    {
        var task = await _db.Tasks.FindAsync(id);
        if (task == null) return NotFound();
        task.StartAt = startAt;
        task.EndAt = endAt;
        task.IsAllDay = isAllDay;
        task.ReminderSent = false;
        await _db.SaveChangesAsync();

        if (!string.IsNullOrEmpty(task.GoogleEventId) && await _google.IsConnectedAsync())
        {
            try { task.GoogleEventId = await _google.PushTaskAsync(task); await _db.SaveChangesAsync(); }
            catch (Exception ex) { _logger.LogError(ex, "Google sync failed for task {TaskId}", task.Id); }
        }
        return Json(new { ok = true });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var task = await _db.Tasks.FindAsync(id);
        if (task == null) return NotFound();

        if (!string.IsNullOrEmpty(task.GoogleEventId))
        {
            try { await _google.DeleteEventAsync(task.GoogleEventId); }
            catch (Exception ex) { _logger.LogError(ex, "Google delete failed for task {TaskId}", task.Id); }
        }

        _db.Tasks.Remove(task);
        await _db.SaveChangesAsync();
        return Json(new { ok = true });
    }

    private static object ToDto(TaskItem t) => new
    {
        id = t.Id,
        title = t.Title,
        description = t.Description,
        startAt = t.StartAt.ToString("yyyy-MM-ddTHH:mm:ss"),
        endAt = t.EndAt?.ToString("yyyy-MM-ddTHH:mm:ss"),
        isAllDay = t.IsAllDay,
        priority = (int)t.Priority,
        status = (int)t.Status,
        categoryId = t.CategoryId,
        categoryName = t.Category?.Name,
        categoryColor = t.Category?.Color ?? "#6366f1",
        categoryIcon = t.Category?.Icon ?? "bi-tag",
        reminderMinutes = t.ReminderMinutes,
        googleSynced = !string.IsNullOrEmpty(t.GoogleEventId)
    };
}
