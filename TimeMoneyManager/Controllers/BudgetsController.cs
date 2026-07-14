using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TimeMoneyManager.Data;
using TimeMoneyManager.Models;

namespace TimeMoneyManager.Controllers;

public class BudgetsController : Controller
{
    private readonly AppDbContext _db;

    public BudgetsController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        ViewBag.ExpenseCategories = await _db.Categories
            .Where(c => c.Kind == CategoryKind.Expense).OrderBy(c => c.Name).ToListAsync();
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> List(int year, int month)
    {
        var monthStart = new DateTime(year, month, 1);
        var monthEnd = monthStart.AddMonths(1);

        var budgets = await _db.Budgets.Include(b => b.Category)
            .Where(b => b.Year == year && b.Month == month)
            .ToListAsync();

        // SQLite can't Sum decimals server-side — aggregate in memory
        var monthExpenses = await _db.Transactions
            .Where(t => t.Type == TransactionType.Expense && t.Date >= monthStart && t.Date < monthEnd && t.CategoryId != null)
            .Select(t => new { t.CategoryId, t.Amount })
            .ToListAsync();
        var spentByCategory = monthExpenses
            .GroupBy(t => t.CategoryId!.Value)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));

        return Json(budgets.Select(b =>
        {
            var spent = spentByCategory.GetValueOrDefault(b.CategoryId, 0m);
            return new
            {
                id = b.Id,
                categoryId = b.CategoryId,
                categoryName = b.Category?.Name ?? "?",
                categoryColor = b.Category?.Color ?? "#6366f1",
                categoryIcon = b.Category?.Icon ?? "bi-tag",
                limit = b.LimitAmount,
                spent,
                remaining = b.LimitAmount - spent
            };
        }));
    }

    [HttpPost]
    public async Task<IActionResult> Save(int id, int categoryId, int year, int month, decimal limitAmount)
    {
        if (limitAmount <= 0)
            return BadRequest(new { message = "Budget limit must be greater than zero." });

        Budget budget;
        if (id > 0)
        {
            var existing = await _db.Budgets.FindAsync(id);
            if (existing == null) return NotFound();
            budget = existing;
        }
        else
        {
            var duplicate = await _db.Budgets
                .AnyAsync(b => b.CategoryId == categoryId && b.Year == year && b.Month == month);
            if (duplicate)
                return BadRequest(new { message = "A budget for this category already exists for that month." });
            budget = new Budget();
            _db.Budgets.Add(budget);
        }

        budget.CategoryId = categoryId;
        budget.Year = year;
        budget.Month = month;
        budget.LimitAmount = limitAmount;
        budget.AlertedPeriod = null; // limit changed → allow alerts again

        await _db.SaveChangesAsync();
        return Json(new { ok = true, id = budget.Id });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var budget = await _db.Budgets.FindAsync(id);
        if (budget == null) return NotFound();
        _db.Budgets.Remove(budget);
        await _db.SaveChangesAsync();
        return Json(new { ok = true });
    }

    /// <summary>Copy all budgets from the previous month into the given month.</summary>
    [HttpPost]
    public async Task<IActionResult> CopyPrevious(int year, int month)
    {
        var prev = new DateTime(year, month, 1).AddMonths(-1);
        var prevBudgets = await _db.Budgets.Where(b => b.Year == prev.Year && b.Month == prev.Month).ToListAsync();
        var existingCatIds = await _db.Budgets.Where(b => b.Year == year && b.Month == month)
            .Select(b => b.CategoryId).ToListAsync();

        int copied = 0;
        foreach (var pb in prevBudgets.Where(pb => !existingCatIds.Contains(pb.CategoryId)))
        {
            _db.Budgets.Add(new Budget { CategoryId = pb.CategoryId, Year = year, Month = month, LimitAmount = pb.LimitAmount });
            copied++;
        }
        await _db.SaveChangesAsync();
        return Json(new { ok = true, copied });
    }
}
