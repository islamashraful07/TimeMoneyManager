using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TimeMoneyManager.Data;
using TimeMoneyManager.Models;

namespace TimeMoneyManager.Controllers;

public class TransactionsController : Controller
{
    private readonly AppDbContext _db;

    public TransactionsController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        ViewBag.ExpenseCategories = await _db.Categories
            .Where(c => c.Kind == CategoryKind.Expense).OrderBy(c => c.Name).ToListAsync();
        ViewBag.IncomeCategories = await _db.Categories
            .Where(c => c.Kind == CategoryKind.Income).OrderBy(c => c.Name).ToListAsync();
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> List(int year, int month, string? type, int? categoryId, string? search)
    {
        var monthStart = new DateTime(year, month, 1);
        var monthEnd = monthStart.AddMonths(1);

        var q = _db.Transactions.Include(t => t.Category)
            .Where(t => t.Date >= monthStart && t.Date < monthEnd);

        if (type == "income") q = q.Where(t => t.Type == TransactionType.Income);
        if (type == "expense") q = q.Where(t => t.Type == TransactionType.Expense);
        if (categoryId.HasValue) q = q.Where(t => t.CategoryId == categoryId);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(t => t.Note != null && t.Note.Contains(search));

        var items = await q.OrderByDescending(t => t.Date).ThenByDescending(t => t.Id).ToListAsync();

        var income = items.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount);
        var expense = items.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount);

        return Json(new
        {
            income,
            expense,
            balance = income - expense,
            items = items.Select(t => new
            {
                id = t.Id,
                type = (int)t.Type,
                amount = t.Amount,
                categoryId = t.CategoryId,
                categoryName = t.Category?.Name ?? "Uncategorized",
                categoryColor = t.Category?.Color ?? "#64748b",
                categoryIcon = t.Category?.Icon ?? "bi-tag",
                date = t.Date.ToString("yyyy-MM-dd"),
                note = t.Note,
                paymentMethod = t.PaymentMethod
            })
        });
    }

    public class TransactionInput
    {
        public int Id { get; set; }
        public int Type { get; set; }
        public decimal Amount { get; set; }
        public int? CategoryId { get; set; }
        public DateTime Date { get; set; } = DateTime.Today;
        public string? Note { get; set; }
        public string? PaymentMethod { get; set; }
    }

    [HttpPost]
    public async Task<IActionResult> Save([FromForm] TransactionInput input)
    {
        if (input.Amount <= 0)
            return BadRequest(new { message = "Amount must be greater than zero." });

        MoneyTransaction tx;
        if (input.Id > 0)
        {
            var existing = await _db.Transactions.FindAsync(input.Id);
            if (existing == null) return NotFound();
            tx = existing;
        }
        else
        {
            tx = new MoneyTransaction();
            _db.Transactions.Add(tx);
        }

        tx.Type = (TransactionType)Math.Clamp(input.Type, 0, 1);
        tx.Amount = input.Amount;
        tx.CategoryId = input.CategoryId;
        tx.Date = input.Date.Date;
        tx.Note = input.Note?.Trim();
        tx.PaymentMethod = input.PaymentMethod?.Trim();

        await _db.SaveChangesAsync();
        return Json(new { ok = true, id = tx.Id });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var tx = await _db.Transactions.FindAsync(id);
        if (tx == null) return NotFound();
        _db.Transactions.Remove(tx);
        await _db.SaveChangesAsync();
        return Json(new { ok = true });
    }
}
