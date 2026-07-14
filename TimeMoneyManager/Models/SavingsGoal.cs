using System.ComponentModel.DataAnnotations;

namespace TimeMoneyManager.Models;

public class SavingsGoal
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Range(0.01, 999999999)]
    public decimal TargetAmount { get; set; }

    public DateTime? TargetDate { get; set; }

    [StringLength(9)]
    public string Color { get; set; } = "#10b981";

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public List<SavingsContribution> Contributions { get; set; } = new();
}

public class SavingsContribution
{
    public int Id { get; set; }

    public int SavingsGoalId { get; set; }
    public SavingsGoal? SavingsGoal { get; set; }

    [Range(0.01, 999999999)]
    public decimal Amount { get; set; }

    public DateTime Date { get; set; } = DateTime.Today;

    [StringLength(300)]
    public string? Note { get; set; }
}
