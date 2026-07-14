using System.ComponentModel.DataAnnotations;

namespace TimeMoneyManager.Models;

public class MoneyTransaction
{
    public int Id { get; set; }

    public TransactionType Type { get; set; }

    [Range(0.01, 999999999)]
    public decimal Amount { get; set; }

    public int? CategoryId { get; set; }
    public Category? Category { get; set; }

    public DateTime Date { get; set; } = DateTime.Today;

    [StringLength(500)]
    public string? Note { get; set; }

    [StringLength(60)]
    public string? PaymentMethod { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
