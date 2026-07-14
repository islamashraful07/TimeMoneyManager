using Microsoft.EntityFrameworkCore;
using TimeMoneyManager.Data;
using TimeMoneyManager.Models;

namespace TimeMoneyManager.Services;

/// <summary>
/// Runs every minute: raises task reminders that are due and budget alerts
/// (80% warning and 100% exceeded) as in-app notifications.
/// </summary>
public class ReminderBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ReminderBackgroundService> _logger;

    public ReminderBackgroundService(IServiceScopeFactory scopeFactory, ILogger<ReminderBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // small delay so the app (and DB creation) finishes booting first
        await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        do
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await RoutineService.MaterializeAsync(db);
                await RaiseTaskRemindersAsync(db);
                await RaiseBudgetAlertsAsync(db);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Reminder scan failed");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private static async Task RaiseTaskRemindersAsync(AppDbContext db)
    {
        var now = DateTime.Now;
        var due = await db.Tasks
            .Where(t => !t.ReminderSent
                        && t.ReminderMinutes > 0
                        && t.Status != TodoStatus.Completed
                        && t.Status != TodoStatus.Cancelled
                        && !t.IsAllDay)
            .ToListAsync();

        foreach (var task in due)
        {
            var remindAt = task.StartAt.AddMinutes(-task.ReminderMinutes);
            // fire when the reminder time has arrived; skip tasks more than 1h past start
            if (now >= remindAt && now <= task.StartAt.AddHours(1))
            {
                db.Notifications.Add(new AppNotification
                {
                    Title = $"⏰ Upcoming: {task.Title}",
                    Message = task.StartAt > now
                        ? $"Starts at {task.StartAt:h:mm tt} (in {(int)Math.Ceiling((task.StartAt - now).TotalMinutes)} min)."
                        : $"Started at {task.StartAt:h:mm tt}.",
                    Type = "reminder",
                    Url = "/Tasks"
                });
                task.ReminderSent = true;
            }
            else if (now > task.StartAt.AddHours(1))
            {
                task.ReminderSent = true; // too old, don't spam
            }
        }
        await db.SaveChangesAsync();
    }

    private static async Task RaiseBudgetAlertsAsync(AppDbContext db)
    {
        var today = DateTime.Today;
        var period = $"{today:yyyy-MM}";

        var budgets = await db.Budgets.Include(b => b.Category)
            .Where(b => b.Year == today.Year && b.Month == today.Month)
            .ToListAsync();
        if (budgets.Count == 0) return;

        var monthStart = new DateTime(today.Year, today.Month, 1);
        var monthEnd = monthStart.AddMonths(1);

        // SQLite can't Sum decimals server-side — load the month's expenses and aggregate in memory
        var monthExpenses = await db.Transactions
            .Where(t => t.Type == TransactionType.Expense && t.Date >= monthStart && t.Date < monthEnd)
            .Select(t => new { t.CategoryId, t.Amount })
            .ToListAsync();

        foreach (var budget in budgets)
        {
            var spent = monthExpenses.Where(t => t.CategoryId == budget.CategoryId).Sum(t => t.Amount);

            if (budget.LimitAmount <= 0) continue;
            var pct = spent / budget.LimitAmount * 100;
            var catName = budget.Category?.Name ?? "category";

            if (pct >= 100 && budget.AlertedPeriod != $"{period}:100")
            {
                db.Notifications.Add(new AppNotification
                {
                    Title = $"🚨 Budget exceeded: {catName}",
                    Message = $"You've spent {spent:0.##} of your {budget.LimitAmount:0.##} budget this month.",
                    Type = "budget",
                    Url = "/Budgets"
                });
                budget.AlertedPeriod = $"{period}:100";
            }
            else if (pct >= 80 && pct < 100 && budget.AlertedPeriod != $"{period}:80" && budget.AlertedPeriod != $"{period}:100")
            {
                db.Notifications.Add(new AppNotification
                {
                    Title = $"⚠️ Budget warning: {catName}",
                    Message = $"You've used {pct:0}% of your {catName} budget ({spent:0.##} / {budget.LimitAmount:0.##}).",
                    Type = "budget",
                    Url = "/Budgets"
                });
                budget.AlertedPeriod = $"{period}:80";
            }
        }
        await db.SaveChangesAsync();
    }
}
