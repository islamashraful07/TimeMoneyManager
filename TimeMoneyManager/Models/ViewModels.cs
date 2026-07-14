namespace TimeMoneyManager.Models;

public class DashboardViewModel
{
    public List<TaskItem> TodayTasks { get; set; } = new();
    public List<TaskItem> UpcomingTasks { get; set; } = new();
    public int TodayTotal { get; set; }
    public int TodayCompleted { get; set; }
    public decimal MonthIncome { get; set; }
    public decimal MonthExpense { get; set; }
    public decimal Balance => MonthIncome - MonthExpense;
    public decimal TotalSavings { get; set; }
    public List<BudgetProgress> Budgets { get; set; } = new();
    public List<CategorySpend> ExpenseByCategory { get; set; } = new();
    public List<MonthlyTotals> Trend { get; set; } = new();
}

public class BudgetProgress
{
    public int BudgetId { get; set; }
    public string CategoryName { get; set; } = "";
    public string Color { get; set; } = "#6366f1";
    public string Icon { get; set; } = "bi-tag";
    public decimal Limit { get; set; }
    public decimal Spent { get; set; }
    public int Percent => Limit > 0 ? (int)Math.Min(100, Math.Round(Spent / Limit * 100)) : 0;
    public bool Over => Spent > Limit;
}

public class CategorySpend
{
    public string Name { get; set; } = "";
    public string Color { get; set; } = "#6366f1";
    public decimal Total { get; set; }
}

public class MonthlyTotals
{
    public string Label { get; set; } = "";
    public decimal Income { get; set; }
    public decimal Expense { get; set; }
}
