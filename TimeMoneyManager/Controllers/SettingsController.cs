using Microsoft.AspNetCore.Mvc;
using TimeMoneyManager.Services;

namespace TimeMoneyManager.Controllers;

public class SettingsController : Controller
{
    private readonly SettingsService _settings;
    private readonly GoogleCalendarService _google;

    public SettingsController(SettingsService settings, GoogleCalendarService google)
    {
        _settings = settings;
        _google = google;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.Currency = _settings.Currency;
        ViewBag.DefaultReminderMinutes = _settings.DefaultReminderMinutes;
        ViewBag.GoogleConfigured = _google.IsConfigured;
        ViewBag.GoogleConnected = await _google.IsConnectedAsync();
        return View();
    }

    [HttpPost]
    public IActionResult Save(string currency, int defaultReminderMinutes)
    {
        if (string.IsNullOrWhiteSpace(currency)) currency = "$";
        _settings.Set("Currency", currency.Trim());
        _settings.Set("DefaultReminderMinutes", Math.Max(0, defaultReminderMinutes).ToString());
        return Json(new { ok = true });
    }
}
