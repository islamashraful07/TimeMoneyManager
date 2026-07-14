using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TimeMoneyManager.Data;
using TimeMoneyManager.Models;

namespace TimeMoneyManager.Controllers;

public class SavingsController : Controller
{
    private readonly AppDbContext _db;

    public SavingsController(AppDbContext db) => _db = db;

    public IActionResult Index() => View();

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var goals = await _db.SavingsGoals.Include(g => g.Contributions)
            .OrderBy(g => g.CreatedAt).ToListAsync();

        return Json(goals.Select(g => new
        {
            id = g.Id,
            name = g.Name,
            target = g.TargetAmount,
            saved = g.Contributions.Sum(c => c.Amount),
            targetDate = g.TargetDate?.ToString("yyyy-MM-dd"),
            color = g.Color,
            contributions = g.Contributions.OrderByDescending(c => c.Date).ThenByDescending(c => c.Id)
                .Select(c => new { id = c.Id, amount = c.Amount, date = c.Date.ToString("yyyy-MM-dd"), note = c.Note })
        }));
    }

    [HttpPost]
    public async Task<IActionResult> Save(int id, string name, decimal targetAmount, DateTime? targetDate, string? color)
    {
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { message = "Goal name is required." });
        if (targetAmount <= 0)
            return BadRequest(new { message = "Target amount must be greater than zero." });

        SavingsGoal goal;
        if (id > 0)
        {
            var existing = await _db.SavingsGoals.FindAsync(id);
            if (existing == null) return NotFound();
            goal = existing;
        }
        else
        {
            goal = new SavingsGoal();
            _db.SavingsGoals.Add(goal);
        }

        goal.Name = name.Trim();
        goal.TargetAmount = targetAmount;
        goal.TargetDate = targetDate;
        if (!string.IsNullOrWhiteSpace(color)) goal.Color = color;

        await _db.SaveChangesAsync();
        return Json(new { ok = true, id = goal.Id });
    }

    [HttpPost]
    public async Task<IActionResult> Contribute(int goalId, decimal amount, DateTime? date, string? note)
    {
        var goal = await _db.SavingsGoals.FindAsync(goalId);
        if (goal == null) return NotFound();
        if (amount <= 0)
            return BadRequest(new { message = "Amount must be greater than zero." });

        _db.SavingsContributions.Add(new SavingsContribution
        {
            SavingsGoalId = goalId,
            Amount = amount,
            Date = (date ?? DateTime.Today).Date,
            Note = note?.Trim()
        });
        await _db.SaveChangesAsync();
        return Json(new { ok = true });
    }

    [HttpPost]
    public async Task<IActionResult> DeleteContribution(int id)
    {
        var contribution = await _db.SavingsContributions.FindAsync(id);
        if (contribution == null) return NotFound();
        _db.SavingsContributions.Remove(contribution);
        await _db.SaveChangesAsync();
        return Json(new { ok = true });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var goal = await _db.SavingsGoals.FindAsync(id);
        if (goal == null) return NotFound();
        _db.SavingsGoals.Remove(goal);
        await _db.SaveChangesAsync();
        return Json(new { ok = true });
    }
}
