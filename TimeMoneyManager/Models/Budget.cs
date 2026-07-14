using System.ComponentModel.DataAnnotations;

namespace TimeMoneyManager.Models;

public class Budget
{
    public int Id { get; set; }

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    public int Year { get; set; }
    public int Month { get; set; }

    [Range(0.01, 999999999)]
    public decimal LimitAmount { get; set; }

    /// <summary>"2026-07:80" or "2026-07:100" — last alert level sent for that period, to avoid duplicates.</summary>
    [StringLength(20)]
    public string? AlertedPeriod { get; set; }
}
