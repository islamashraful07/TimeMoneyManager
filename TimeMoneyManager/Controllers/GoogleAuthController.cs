using Microsoft.AspNetCore.Mvc;
using TimeMoneyManager.Services;

namespace TimeMoneyManager.Controllers;

public class GoogleAuthController : Controller
{
    private readonly GoogleCalendarService _google;
    private readonly ILogger<GoogleAuthController> _logger;

    public GoogleAuthController(GoogleCalendarService google, ILogger<GoogleAuthController> logger)
    {
        _google = google;
        _logger = logger;
    }

    private string RedirectUri => Url.Action("Callback", "GoogleAuth", null, Request.Scheme)!;

    public IActionResult Connect()
    {
        if (!_google.IsConfigured)
            return RedirectToAction("Setup");
        return Redirect(_google.GetAuthorizationUrl(RedirectUri));
    }

    public async Task<IActionResult> Callback(string? code, string? error)
    {
        if (!string.IsNullOrEmpty(error) || string.IsNullOrEmpty(code))
        {
            TempData["Toast"] = "Google connection was cancelled or failed.";
            TempData["ToastType"] = "error";
            return RedirectToAction("Index", "Settings");
        }

        try
        {
            await _google.ExchangeCodeAsync(code, RedirectUri);
            TempData["Toast"] = "Google Calendar connected successfully! 🎉";
            TempData["ToastType"] = "success";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Google token exchange failed");
            TempData["Toast"] = "Could not complete the Google connection: " + ex.Message;
            TempData["ToastType"] = "error";
        }
        return RedirectToAction("Index", "Settings");
    }

    [HttpPost]
    public async Task<IActionResult> Disconnect()
    {
        await _google.DisconnectAsync();
        return Json(new { ok = true });
    }

    /// <summary>Shown when Google API credentials have not been configured yet.</summary>
    public IActionResult Setup()
    {
        ViewBag.RedirectUri = RedirectUri;
        return View();
    }
}
