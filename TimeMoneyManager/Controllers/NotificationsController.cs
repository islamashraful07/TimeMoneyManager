using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TimeMoneyManager.Data;

namespace TimeMoneyManager.Controllers;

public class NotificationsController : Controller
{
    private readonly AppDbContext _db;

    public NotificationsController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var items = await _db.Notifications
            .OrderByDescending(n => n.CreatedAt).Take(200).ToListAsync();
        return View(items);
    }

    /// <summary>Polled by the client every 30s: unread count + newest items.</summary>
    [HttpGet]
    public async Task<IActionResult> Latest(int? afterId)
    {
        var unread = await _db.Notifications.CountAsync(n => !n.IsRead);
        var items = await _db.Notifications
            .OrderByDescending(n => n.CreatedAt).Take(8)
            .Select(n => new
            {
                id = n.Id,
                title = n.Title,
                message = n.Message,
                type = n.Type,
                isRead = n.IsRead,
                url = n.Url,
                createdAt = n.CreatedAt.ToString("yyyy-MM-ddTHH:mm:ss")
            })
            .ToListAsync();

        // items newer than afterId → the client shows browser notifications for them
        var fresh = afterId.HasValue ? items.Where(i => i.id > afterId.Value).ToList() : new();
        var maxId = await _db.Notifications.MaxAsync(n => (int?)n.Id) ?? 0;

        return Json(new { unread, items, fresh, maxId });
    }

    [HttpPost]
    public async Task<IActionResult> MarkRead(int id)
    {
        var n = await _db.Notifications.FindAsync(id);
        if (n == null) return NotFound();
        n.IsRead = true;
        await _db.SaveChangesAsync();
        return Json(new { ok = true });
    }

    [HttpPost]
    public async Task<IActionResult> MarkAllRead()
    {
        await _db.Notifications.Where(n => !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
        return Json(new { ok = true });
    }
}
