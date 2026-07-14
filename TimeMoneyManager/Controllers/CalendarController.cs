using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TimeMoneyManager.Data;
using TimeMoneyManager.Models;
using TimeMoneyManager.Services;

namespace TimeMoneyManager.Controllers;

public class CalendarController : Controller
{
    private readonly AppDbContext _db;
    private readonly GoogleCalendarService _google;
    private readonly ILogger<CalendarController> _logger;

    public CalendarController(AppDbContext db, GoogleCalendarService google, ILogger<CalendarController> logger)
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
        ViewBag.GoogleConfigured = _google.IsConfigured;
        return View();
    }

    /// <summary>FullCalendar event feed: local tasks + (if connected) Google events.</summary>
    [HttpGet]
    public async Task<IActionResult> Events(DateTime start, DateTime end)
    {
        var tasks = await _db.Tasks.Include(t => t.Category)
            .Where(t => t.StartAt < end && (t.EndAt ?? t.StartAt) >= start && t.Status != TodoStatus.Cancelled)
            .ToListAsync();

        var events = tasks.Select(t => new Dictionary<string, object?>
        {
            ["id"] = "task-" + t.Id,
            ["title"] = t.Title,
            ["start"] = t.IsAllDay ? t.StartAt.ToString("yyyy-MM-dd") : t.StartAt.ToString("yyyy-MM-ddTHH:mm:ss"),
            ["end"] = t.EndAt == null ? null
                : t.IsAllDay ? t.EndAt.Value.AddDays(1).ToString("yyyy-MM-dd") : t.EndAt.Value.ToString("yyyy-MM-ddTHH:mm:ss"),
            ["allDay"] = t.IsAllDay,
            ["backgroundColor"] = t.Category?.Color ?? "#6366f1",
            ["borderColor"] = t.Category?.Color ?? "#6366f1",
            ["classNames"] = t.Status == TodoStatus.Completed ? new[] { "tm-event", "tm-event-done" } : new[] { "tm-event" },
            ["extendedProps"] = new { source = "task", taskId = t.Id, status = (int)t.Status, priority = (int)t.Priority }
        }).ToList();

        if (await _google.IsConnectedAsync())
        {
            try
            {
                var syncedIds = tasks.Where(t => t.GoogleEventId != null).Select(t => t.GoogleEventId!).ToHashSet();
                var googleEvents = await _google.GetEventsAsync(start, end);
                foreach (var g in googleEvents.Where(g => !syncedIds.Contains(g.Id)))
                {
                    var isAllDay = g.Start?.DateTimeDateTimeOffset == null;
                    var gStart = g.Start?.DateTimeDateTimeOffset?.LocalDateTime.ToString("yyyy-MM-ddTHH:mm:ss") ?? g.Start?.Date;
                    var gEnd = g.End?.DateTimeDateTimeOffset?.LocalDateTime.ToString("yyyy-MM-ddTHH:mm:ss") ?? g.End?.Date;
                    if (gStart == null) continue;

                    events.Add(new Dictionary<string, object?>
                    {
                        ["id"] = "google-" + g.Id,
                        ["title"] = "🗓 " + (g.Summary ?? "(no title)"),
                        ["start"] = gStart,
                        ["end"] = gEnd,
                        ["allDay"] = isAllDay,
                        ["backgroundColor"] = "#0f9d58",
                        ["borderColor"] = "#0f9d58",
                        ["editable"] = false,
                        ["classNames"] = new[] { "tm-event", "tm-event-google" },
                        ["extendedProps"] = new { source = "google", htmlLink = g.HtmlLink }
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load Google events");
            }
        }

        return Json(events);
    }

    /// <summary>Push every not-yet-synced upcoming task to Google Calendar.</summary>
    [HttpPost]
    public async Task<IActionResult> SyncAllToGoogle()
    {
        if (!await _google.IsConnectedAsync())
            return BadRequest(new { message = "Google Calendar is not connected." });

        var tasks = await _db.Tasks
            .Where(t => t.GoogleEventId == null
                        && t.StartAt >= DateTime.Today
                        && t.Status != TodoStatus.Completed && t.Status != TodoStatus.Cancelled)
            .ToListAsync();

        int synced = 0, failed = 0;
        foreach (var task in tasks)
        {
            try
            {
                task.GoogleEventId = await _google.PushTaskAsync(task);
                if (task.GoogleEventId != null) synced++;
            }
            catch (Exception ex)
            {
                failed++;
                _logger.LogError(ex, "Sync failed for task {TaskId}", task.Id);
            }
        }
        await _db.SaveChangesAsync();
        return Json(new { ok = true, synced, failed });
    }
}
