using Microsoft.EntityFrameworkCore;
using TimeMoneyManager.Models;

namespace TimeMoneyManager.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<MoneyTransaction> Transactions => Set<MoneyTransaction>();
    public DbSet<Budget> Budgets => Set<Budget>();
    public DbSet<SavingsGoal> SavingsGoals => Set<SavingsGoal>();
    public DbSet<SavingsContribution> SavingsContributions => Set<SavingsContribution>();
    public DbSet<AppNotification> Notifications => Set<AppNotification>();
    public DbSet<AppSetting> Settings => Set<AppSetting>();
    public DbSet<Routine> Routines => Set<Routine>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<TaskItem>()
            .HasOne(t => t.Category)
            .WithMany()
            .HasForeignKey(t => t.CategoryId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<MoneyTransaction>()
            .HasOne(t => t.Category)
            .WithMany()
            .HasForeignKey(t => t.CategoryId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Budget>()
            .HasOne(b => b.Category)
            .WithMany()
            .HasForeignKey(b => b.CategoryId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Budget>()
            .HasIndex(b => new { b.CategoryId, b.Year, b.Month })
            .IsUnique();

        modelBuilder.Entity<SavingsContribution>()
            .HasOne(c => c.SavingsGoal)
            .WithMany(g => g.Contributions)
            .HasForeignKey(c => c.SavingsGoalId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TaskItem>()
            .HasOne(t => t.Routine)
            .WithMany()
            .HasForeignKey(t => t.RoutineId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Routine>()
            .HasOne(r => r.Category)
            .WithMany()
            .HasForeignKey(r => r.CategoryId)
            .OnDelete(DeleteBehavior.SetNull);

        // money columns
        modelBuilder.Entity<MoneyTransaction>().Property(t => t.Amount).HasPrecision(18, 2);
        modelBuilder.Entity<Budget>().Property(b => b.LimitAmount).HasPrecision(18, 2);
        modelBuilder.Entity<SavingsGoal>().Property(g => g.TargetAmount).HasPrecision(18, 2);
        modelBuilder.Entity<SavingsContribution>().Property(c => c.Amount).HasPrecision(18, 2);
    }
}
