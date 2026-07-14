using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TimeMoneyManager.Data;
using TimeMoneyManager.Models;

namespace TimeMoneyManager.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _db;

    public HomeController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var monthEnd = monthStart.AddMonths(1);

        var vm = new DashboardViewModel();

        vm.TodayTasks = await _db.Tasks.Include(t => t.Category)
            .Where(t => t.StartAt >= today && t.StartAt < tomorrow && t.Status != TodoStatus.Cancelled)
            .OrderBy(t => t.IsAllDay ? 0 : 1).ThenBy(t => t.StartAt)
            .ToListAsync();

        vm.TodayTotal = vm.TodayTasks.Count;
        vm.TodayCompleted = vm.TodayTasks.Count(t => t.Status == TodoStatus.Completed);

        vm.UpcomingTasks = await _db.Tasks.Include(t => t.Category)
            .Where(t => t.StartAt >= tomorrow && t.StartAt < today.AddDays(8)
                        && t.Status != TodoStatus.Completed && t.Status != TodoStatus.Cancelled)
            .OrderBy(t => t.StartAt)
            .Take(6)
            .ToListAsync();

        // note: aggregates run in memory — SQLite can't Sum decimals server-side
        var monthTx = await _db.Transactions.Include(t => t.Category)
            .Where(t => t.Date >= monthStart && t.Date < monthEnd)
            .ToListAsync();
        vm.MonthIncome = monthTx.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount);
        vm.MonthExpense = monthTx.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount);

        vm.TotalSavings = (await _db.SavingsContributions.Select(c => c.Amount).ToListAsync()).Sum();

        var budgets = await _db.Budgets.Include(b => b.Category)
            .Where(b => b.Year == today.Year && b.Month == today.Month)
            .ToListAsync();
        foreach (var b in budgets)
        {
            var spent = monthTx
                .Where(t => t.Type == TransactionType.Expense && t.CategoryId == b.CategoryId)
                .Sum(t => t.Amount);
            vm.Budgets.Add(new BudgetProgress
            {
                BudgetId = b.Id,
                CategoryName = b.Category?.Name ?? "?",
                Color = b.Category?.Color ?? "#6366f1",
                Icon = b.Category?.Icon ?? "bi-tag",
                Limit = b.LimitAmount,
                Spent = spent
            });
        }

        vm.ExpenseByCategory = monthTx
            .Where(t => t.Type == TransactionType.Expense && t.Category != null)
            .GroupBy(t => new { t.Category!.Name, t.Category.Color })
            .Select(g => new CategorySpend { Name = g.Key.Name, Color = g.Key.Color, Total = g.Sum(x => x.Amount) })
            .OrderByDescending(c => c.Total)
            .ToList();

        var sixMonthsAgo = monthStart.AddMonths(-5);
        var trendTx = await _db.Transactions.Where(t => t.Date >= sixMonthsAgo).ToListAsync();
        for (int m = 5; m >= 0; m--)
        {
            var ms = monthStart.AddMonths(-m);
            var me = ms.AddMonths(1);
            var slice = trendTx.Where(t => t.Date >= ms && t.Date < me).ToList();
            vm.Trend.Add(new MonthlyTotals
            {
                Label = ms.ToString("MMM"),
                Income = slice.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount),
                Expense = slice.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount)
            });
        }

        return View(vm);
    }

    public IActionResult Error() => View();
}
