using TimeMoneyManager.Models;

namespace TimeMoneyManager.Data;

public static class DbSeeder
{
    public static void Seed(AppDbContext db, bool seedDemoData)
    {
        if (!db.Categories.Any())
        {
            db.Categories.AddRange(
                // Task categories
                new Category { Name = "Work",     Kind = CategoryKind.Task, Color = "#6366f1", Icon = "bi-briefcase" },
                new Category { Name = "Personal", Kind = CategoryKind.Task, Color = "#ec4899", Icon = "bi-person-heart" },
                new Category { Name = "Health",   Kind = CategoryKind.Task, Color = "#22c55e", Icon = "bi-heart-pulse" },
                new Category { Name = "Study",    Kind = CategoryKind.Task, Color = "#f59e0b", Icon = "bi-book" },
                new Category { Name = "Errands",  Kind = CategoryKind.Task, Color = "#06b6d4", Icon = "bi-cart3" },
                new Category { Name = "Family",   Kind = CategoryKind.Task, Color = "#8b5cf6", Icon = "bi-people" },
                // Expense categories
                new Category { Name = "Food & Dining", Kind = CategoryKind.Expense, Color = "#f97316", Icon = "bi-egg-fried" },
                new Category { Name = "Transport",     Kind = CategoryKind.Expense, Color = "#06b6d4", Icon = "bi-bus-front" },
                new Category { Name = "Rent & Bills",  Kind = CategoryKind.Expense, Color = "#ef4444", Icon = "bi-house" },
                new Category { Name = "Shopping",      Kind = CategoryKind.Expense, Color = "#ec4899", Icon = "bi-bag" },
                new Category { Name = "Health",        Kind = CategoryKind.Expense, Color = "#22c55e", Icon = "bi-capsule" },
                new Category { Name = "Entertainment", Kind = CategoryKind.Expense, Color = "#8b5cf6", Icon = "bi-controller" },
                new Category { Name = "Education",     Kind = CategoryKind.Expense, Color = "#f59e0b", Icon = "bi-mortarboard" },
                new Category { Name = "Other",         Kind = CategoryKind.Expense, Color = "#64748b", Icon = "bi-three-dots" },
                // Income categories
                new Category { Name = "Salary",    Kind = CategoryKind.Income, Color = "#10b981", Icon = "bi-cash-stack" },
                new Category { Name = "Freelance", Kind = CategoryKind.Income, Color = "#6366f1", Icon = "bi-laptop" },
                new Category { Name = "Business",  Kind = CategoryKind.Income, Color = "#f59e0b", Icon = "bi-shop" },
                new Category { Name = "Gift",      Kind = CategoryKind.Income, Color = "#ec4899", Icon = "bi-gift" },
                new Category { Name = "Other",     Kind = CategoryKind.Income, Color = "#64748b", Icon = "bi-plus-circle" }
            );
            db.SaveChanges();
        }

        if (!db.Settings.Any())
        {
            db.Settings.AddRange(
                new AppSetting { Key = "Currency", Value = "৳" },
                new AppSetting { Key = "DefaultReminderMinutes", Value = "30" }
            );
            db.SaveChanges();
        }

        if (seedDemoData && !db.Tasks.Any() && !db.Transactions.Any())
        {
            SeedDemo(db);
        }
    }

    private static void SeedDemo(AppDbContext db)
    {
        var today = DateTime.Today;
        Category Cat(string name, CategoryKind kind) =>
            db.Categories.First(c => c.Name == name && c.Kind == kind);

        var work = Cat("Work", CategoryKind.Task);
        var health = Cat("Health", CategoryKind.Task);
        var personal = Cat("Personal", CategoryKind.Task);
        var study = Cat("Study", CategoryKind.Task);
        var errands = Cat("Errands", CategoryKind.Task);

        db.Tasks.AddRange(
            new TaskItem { Title = "Morning workout", Description = "30 min cardio + stretching", StartAt = today.AddHours(7), EndAt = today.AddHours(7.5), CategoryId = health.Id, Priority = TaskPriority.Medium, Status = TodoStatus.Completed, ReminderSent = true },
            new TaskItem { Title = "Team stand-up meeting", StartAt = today.AddHours(10), EndAt = today.AddHours(10.5), CategoryId = work.Id, Priority = TaskPriority.High, Status = TodoStatus.Completed, ReminderSent = true },
            new TaskItem { Title = "Finish client proposal", Description = "Final review and send to client", StartAt = today.AddHours(14), EndAt = today.AddHours(16), CategoryId = work.Id, Priority = TaskPriority.Urgent },
            new TaskItem { Title = "Grocery shopping", StartAt = today.AddHours(18), EndAt = today.AddHours(19), CategoryId = errands.Id, Priority = TaskPriority.Low },
            new TaskItem { Title = "Read 20 pages", StartAt = today.AddHours(21), CategoryId = study.Id, Priority = TaskPriority.Low },
            new TaskItem { Title = "Doctor appointment", StartAt = today.AddDays(1).AddHours(11), EndAt = today.AddDays(1).AddHours(12), CategoryId = health.Id, Priority = TaskPriority.High },
            new TaskItem { Title = "Sprint planning", StartAt = today.AddDays(2).AddHours(9.5), EndAt = today.AddDays(2).AddHours(11), CategoryId = work.Id, Priority = TaskPriority.High },
            new TaskItem { Title = "Call parents", StartAt = today.AddDays(2).AddHours(20), CategoryId = personal.Id, Priority = TaskPriority.Medium },
            new TaskItem { Title = "Pay electricity bill", StartAt = today.AddDays(3).AddHours(12), CategoryId = errands.Id, Priority = TaskPriority.Urgent },
            new TaskItem { Title = "Weekend trip planning", StartAt = today.AddDays(4), IsAllDay = true, CategoryId = personal.Id, Priority = TaskPriority.Low },
            new TaskItem { Title = "Online course: module 4", StartAt = today.AddDays(5).AddHours(19), EndAt = today.AddDays(5).AddHours(21), CategoryId = study.Id, Priority = TaskPriority.Medium }
        );

        var food = Cat("Food & Dining", CategoryKind.Expense);
        var transport = Cat("Transport", CategoryKind.Expense);
        var rent = Cat("Rent & Bills", CategoryKind.Expense);
        var shopping = Cat("Shopping", CategoryKind.Expense);
        var entertainment = Cat("Entertainment", CategoryKind.Expense);
        var healthExp = Cat("Health", CategoryKind.Expense);
        var salary = Cat("Salary", CategoryKind.Income);
        var freelance = Cat("Freelance", CategoryKind.Income);

        var rng = new Random(42);
        // 6 months of history so the trend chart has data
        for (int m = 5; m >= 0; m--)
        {
            var monthStart = new DateTime(today.Year, today.Month, 1).AddMonths(-m);
            db.Transactions.Add(new MoneyTransaction { Type = TransactionType.Income, Amount = 3200, CategoryId = salary.Id, Date = monthStart.AddDays(0), Note = "Monthly salary", PaymentMethod = "Bank" });
            if (m % 2 == 0)
                db.Transactions.Add(new MoneyTransaction { Type = TransactionType.Income, Amount = 400 + rng.Next(0, 300), CategoryId = freelance.Id, Date = monthStart.AddDays(14), Note = "Side project", PaymentMethod = "Bank" });

            db.Transactions.Add(new MoneyTransaction { Type = TransactionType.Expense, Amount = 900, CategoryId = rent.Id, Date = monthStart.AddDays(2), Note = "Rent + utilities", PaymentMethod = "Bank" });
            db.Transactions.Add(new MoneyTransaction { Type = TransactionType.Expense, Amount = 260 + rng.Next(0, 120), CategoryId = food.Id, Date = monthStart.AddDays(6), Note = "Groceries", PaymentMethod = "Card" });
            db.Transactions.Add(new MoneyTransaction { Type = TransactionType.Expense, Amount = 45 + rng.Next(0, 60), CategoryId = transport.Id, Date = monthStart.AddDays(9), Note = "Fuel / rides", PaymentMethod = "Cash" });
            db.Transactions.Add(new MoneyTransaction { Type = TransactionType.Expense, Amount = 60 + rng.Next(0, 150), CategoryId = shopping.Id, Date = monthStart.AddDays(15), Note = "Shopping", PaymentMethod = "Card" });
            db.Transactions.Add(new MoneyTransaction { Type = TransactionType.Expense, Amount = 25 + rng.Next(0, 55), CategoryId = entertainment.Id, Date = monthStart.AddDays(20), Note = "Movies & streaming", PaymentMethod = "Card" });
        }
        // A couple of recent one-offs this month
        db.Transactions.Add(new MoneyTransaction { Type = TransactionType.Expense, Amount = 35, CategoryId = healthExp.Id, Date = today.AddDays(-2), Note = "Pharmacy", PaymentMethod = "Cash" });
        db.Transactions.Add(new MoneyTransaction { Type = TransactionType.Expense, Amount = 18.50m, CategoryId = food.Id, Date = today, Note = "Lunch out", PaymentMethod = "Cash" });

        db.Budgets.AddRange(
            new Budget { CategoryId = food.Id, Year = today.Year, Month = today.Month, LimitAmount = 400 },
            new Budget { CategoryId = transport.Id, Year = today.Year, Month = today.Month, LimitAmount = 120 },
            new Budget { CategoryId = shopping.Id, Year = today.Year, Month = today.Month, LimitAmount = 150 },
            new Budget { CategoryId = entertainment.Id, Year = today.Year, Month = today.Month, LimitAmount = 80 }
        );

        var laptopGoal = new SavingsGoal { Name = "New Laptop", TargetAmount = 1500, TargetDate = today.AddMonths(4), Color = "#6366f1" };
        laptopGoal.Contributions.Add(new SavingsContribution { Amount = 300, Date = today.AddMonths(-2), Note = "Initial deposit" });
        laptopGoal.Contributions.Add(new SavingsContribution { Amount = 250, Date = today.AddMonths(-1) });
        laptopGoal.Contributions.Add(new SavingsContribution { Amount = 250, Date = today.AddDays(-5) });

        var emergency = new SavingsGoal { Name = "Emergency Fund", TargetAmount = 5000, Color = "#10b981" };
        emergency.Contributions.Add(new SavingsContribution { Amount = 1000, Date = today.AddMonths(-3) });
        emergency.Contributions.Add(new SavingsContribution { Amount = 500, Date = today.AddMonths(-1) });

        db.SavingsGoals.AddRange(laptopGoal, emergency);

        db.Notifications.Add(new AppNotification
        {
            Title = "Welcome to TimeMoney Manager 🎉",
            Message = "Plan your day on the calendar, track every expense, and connect Google Calendar from Settings.",
            Type = "system"
        });

        db.SaveChanges();
    }
}
