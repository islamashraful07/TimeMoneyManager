using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TimeMoneyManager.Data;
using TimeMoneyManager.Models;
using TimeMoneyManager.Services;

namespace TimeMoneyManager.Controllers;

public class ReportsController : Controller
{
    private readonly AppDbContext _db;
    private readonly SettingsService _settings;

    public ReportsController(AppDbContext db, SettingsService settings)
    {
        _db = db;
        _settings = settings;
    }

    public IActionResult Index() => View();

    /// <summary>Month-by-month income / expense / savings for a year.</summary>
    [HttpGet]
    public async Task<IActionResult> MonthlyMoney(int year)
    {
        var start = new DateTime(year, 1, 1);
        var end = start.AddYears(1);

        var tx = await _db.Transactions
            .Where(t => t.Date >= start && t.Date < end)
            .Select(t => new { t.Type, t.Amount, t.Date })
            .ToListAsync();

        var savings = await _db.SavingsContributions
            .Where(c => c.Date >= start && c.Date < end)
            .Select(c => new { c.Amount, c.Date })
            .ToListAsync();

        var months = Enumerable.Range(1, 12).Select(m =>
        {
            var income = tx.Where(t => t.Date.Month == m && t.Type == TransactionType.Income).Sum(t => t.Amount);
            var expense = tx.Where(t => t.Date.Month == m && t.Type == TransactionType.Expense).Sum(t => t.Amount);
            return new
            {
                month = m,
                label = new DateTime(year, m, 1).ToString("MMM"),
                income,
                expense,
                balance = income - expense,
                saved = savings.Where(s => s.Date.Month == m).Sum(s => s.Amount)
            };
        }).ToList();

        return Json(new
        {
            year,
            months,
            totalIncome = months.Sum(m => m.income),
            totalExpense = months.Sum(m => m.expense),
            totalSaved = months.Sum(m => m.saved)
        });
    }

    /// <summary>Expense breakdown by category for one month.</summary>
    [HttpGet]
    public async Task<IActionResult> MonthBreakdown(int year, int month)
    {
        var start = new DateTime(year, month, 1);
        var end = start.AddMonths(1);

        var items = await _db.Transactions.Include(t => t.Category)
            .Where(t => t.Type == TransactionType.Expense && t.Date >= start && t.Date < end)
            .ToListAsync();

        var total = items.Sum(t => t.Amount);
        var byCategory = items
            .GroupBy(t => new
            {
                Name = t.Category?.Name ?? "Uncategorized",
                Color = t.Category?.Color ?? "#64748b",
                Icon = t.Category?.Icon ?? "bi-tag"
            })
            .Select(g => new
            {
                name = g.Key.Name,
                color = g.Key.Color,
                icon = g.Key.Icon,
                total = g.Sum(x => x.Amount),
                count = g.Count(),
                percent = total > 0 ? Math.Round(g.Sum(x => x.Amount) / total * 100, 1) : 0
            })
            .OrderByDescending(x => x.total)
            .ToList();

        return Json(new { total, byCategory });
    }

    /// <summary>Task productivity analysis over the last N days.</summary>
    [HttpGet]
    public async Task<IActionResult> TaskAnalysis(int days = 30)
    {
        days = Math.Clamp(days, 7, 365);
        var from = DateTime.Today.AddDays(-(days - 1));
        var to = DateTime.Today.AddDays(1);
        var now = DateTime.Now;

        var tasks = await _db.Tasks.Include(t => t.Category)
            .Where(t => t.StartAt >= from && t.StartAt < to)
            .ToListAsync();

        var total = tasks.Count(t => t.Status != TodoStatus.Cancelled);
        var completed = tasks.Count(t => t.Status == TodoStatus.Completed);
        var overdue = tasks.Count(t => t.StartAt < now && t.Status != TodoStatus.Completed && t.Status != TodoStatus.Cancelled);
        var fromRoutines = tasks.Count(t => t.RoutineId != null && t.Status != TodoStatus.Cancelled);

        // completed per day (last N days)
        var perDay = Enumerable.Range(0, days).Select(i =>
        {
            var day = from.AddDays(i);
            return new
            {
                label = day.ToString("MMM d"),
                completed = tasks.Count(t => t.Status == TodoStatus.Completed && t.StartAt.Date == day),
                total = tasks.Count(t => t.StartAt.Date == day && t.Status != TodoStatus.Cancelled)
            };
        }).ToList();

        var byCategory = tasks
            .Where(t => t.Status != TodoStatus.Cancelled)
            .GroupBy(t => new
            {
                Name = t.Category?.Name ?? "Uncategorized",
                Color = t.Category?.Color ?? "#64748b"
            })
            .Select(g => new
            {
                name = g.Key.Name,
                color = g.Key.Color,
                total = g.Count(),
                completed = g.Count(t => t.Status == TodoStatus.Completed)
            })
            .OrderByDescending(x => x.total)
            .ToList();

        var byPriority = Enumerable.Range(0, 4).Select(p => new
        {
            priority = p,
            total = tasks.Count(t => (int)t.Priority == p && t.Status != TodoStatus.Cancelled),
            completed = tasks.Count(t => (int)t.Priority == p && t.Status == TodoStatus.Completed)
        }).ToList();

        var byWeekday = Enumerable.Range(0, 7).Select(d => new
        {
            day = new[] { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" }[d],
            total = tasks.Count(t => (int)t.StartAt.DayOfWeek == d && t.Status != TodoStatus.Cancelled)
        }).ToList();

        return Json(new
        {
            days,
            total,
            completed,
            completionRate = total > 0 ? Math.Round(completed * 100.0 / total) : 0,
            overdue,
            fromRoutines,
            perDay,
            byCategory,
            byPriority,
            byWeekday,
            busiestDay = byWeekday.OrderByDescending(x => x.total).First().day
        });
    }

    /* ---------------- CSV downloads ---------------- */

    private FileContentResult Csv(StringBuilder sb, string fileName)
    {
        // UTF-8 BOM so Excel renders ৳ and other unicode correctly
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv", fileName);
    }

    private static string Q(string? s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";

    /// <summary>All transactions of a month as CSV.</summary>
    [HttpGet]
    public async Task<IActionResult> DownloadTransactionsCsv(int year, int month)
    {
        var start = new DateTime(year, month, 1);
        var end = start.AddMonths(1);
        var items = await _db.Transactions.Include(t => t.Category)
            .Where(t => t.Date >= start && t.Date < end)
            .OrderBy(t => t.Date).ThenBy(t => t.Id)
            .ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine($"Transactions report,{start:MMMM yyyy}");
        sb.AppendLine($"Currency,{_settings.Currency}");
        sb.AppendLine();
        sb.AppendLine("Date,Type,Category,Note,Payment Method,Amount");
        foreach (var t in items)
        {
            sb.AppendLine(string.Join(",",
                t.Date.ToString("yyyy-MM-dd"),
                t.Type,
                Q(t.Category?.Name ?? "Uncategorized"),
                Q(t.Note),
                Q(t.PaymentMethod),
                t.Amount.ToString("0.##")));
        }
        sb.AppendLine();
        var income = items.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount);
        var expense = items.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount);
        sb.AppendLine($"Total income,,,,,{income:0.##}");
        sb.AppendLine($"Total expense,,,,,{expense:0.##}");
        sb.AppendLine($"Balance,,,,,{income - expense:0.##}");

        return Csv(sb, $"transactions-{year}-{month:00}.csv");
    }

    /// <summary>Month-by-month summary + per-category expense for a whole year as CSV.</summary>
    [HttpGet]
    public async Task<IActionResult> DownloadYearlyCsv(int year)
    {
        var start = new DateTime(year, 1, 1);
        var end = start.AddYears(1);
        var tx = await _db.Transactions.Include(t => t.Category)
            .Where(t => t.Date >= start && t.Date < end)
            .ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine($"Yearly money report,{year}");
        sb.AppendLine($"Currency,{_settings.Currency}");
        sb.AppendLine();
        sb.AppendLine("Month,Income,Expense,Balance");
        for (int m = 1; m <= 12; m++)
        {
            var income = tx.Where(t => t.Date.Month == m && t.Type == TransactionType.Income).Sum(t => t.Amount);
            var expense = tx.Where(t => t.Date.Month == m && t.Type == TransactionType.Expense).Sum(t => t.Amount);
            sb.AppendLine($"{new DateTime(year, m, 1):MMMM},{income:0.##},{expense:0.##},{income - expense:0.##}");
        }
        sb.AppendLine($"TOTAL,{tx.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount):0.##},{tx.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount):0.##},");

        sb.AppendLine();
        sb.AppendLine("Expense by category");
        sb.AppendLine("Category," + string.Join(",", Enumerable.Range(1, 12).Select(m => new DateTime(year, m, 1).ToString("MMM"))) + ",Total");
        var categories = tx.Where(t => t.Type == TransactionType.Expense)
            .GroupBy(t => t.Category?.Name ?? "Uncategorized");
        foreach (var g in categories.OrderByDescending(g => g.Sum(t => t.Amount)))
        {
            var cells = Enumerable.Range(1, 12).Select(m => g.Where(t => t.Date.Month == m).Sum(t => t.Amount).ToString("0.##"));
            sb.AppendLine(Q(g.Key) + "," + string.Join(",", cells) + "," + g.Sum(t => t.Amount).ToString("0.##"));
        }

        return Csv(sb, $"money-report-{year}.csv");
    }

    /// <summary>Task list + productivity summary for the last N days as CSV.</summary>
    [HttpGet]
    public async Task<IActionResult> DownloadTaskCsv(int days = 30)
    {
        days = Math.Clamp(days, 7, 365);
        var from = DateTime.Today.AddDays(-(days - 1));
        var tasks = await _db.Tasks.Include(t => t.Category)
            .Where(t => t.StartAt >= from && t.StartAt < DateTime.Today.AddDays(1))
            .OrderBy(t => t.StartAt)
            .ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine($"Task report,last {days} days ({from:yyyy-MM-dd} to {DateTime.Today:yyyy-MM-dd})");
        sb.AppendLine();
        sb.AppendLine("Date,Time,Title,Category,Priority,Status,From routine");
        foreach (var t in tasks)
        {
            sb.AppendLine(string.Join(",",
                t.StartAt.ToString("yyyy-MM-dd"),
                t.IsAllDay ? "All day" : t.StartAt.ToString("HH:mm"),
                Q(t.Title),
                Q(t.Category?.Name ?? ""),
                t.Priority,
                t.Status,
                t.RoutineId != null ? "Yes" : "No"));
        }
        sb.AppendLine();
        var active = tasks.Where(t => t.Status != TodoStatus.Cancelled).ToList();
        sb.AppendLine($"Total tasks,{active.Count}");
        sb.AppendLine($"Completed,{active.Count(t => t.Status == TodoStatus.Completed)}");
        sb.AppendLine($"Completion rate,{(active.Count > 0 ? Math.Round(active.Count(t => t.Status == TodoStatus.Completed) * 100.0 / active.Count) : 0)}%");

        return Csv(sb, $"task-report-last-{days}-days.csv");
    }
}
