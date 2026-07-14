namespace TimeMoneyManager.Models;

public enum TaskPriority
{
    Low = 0,
    Medium = 1,
    High = 2,
    Urgent = 3
}

public enum TodoStatus
{
    Pending = 0,
    InProgress = 1,
    Completed = 2,
    Cancelled = 3
}

public enum CategoryKind
{
    Task = 0,
    Expense = 1,
    Income = 2
}

public enum TransactionType
{
    Income = 0,
    Expense = 1
}
