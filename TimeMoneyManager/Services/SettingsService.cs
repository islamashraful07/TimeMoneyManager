using TimeMoneyManager.Data;
using TimeMoneyManager.Models;

namespace TimeMoneyManager.Services;

public class SettingsService
{
    private readonly AppDbContext _db;

    public SettingsService(AppDbContext db) => _db = db;

    public string Get(string key, string fallback = "")
        => _db.Settings.Find(key)?.Value ?? fallback;

    public void Set(string key, string value)
    {
        var existing = _db.Settings.Find(key);
        if (existing == null)
            _db.Settings.Add(new AppSetting { Key = key, Value = value });
        else
            existing.Value = value;
        _db.SaveChanges();
    }

    public string Currency => Get("Currency", "৳");
    public int DefaultReminderMinutes => int.TryParse(Get("DefaultReminderMinutes", "30"), out var m) ? m : 30;
}
