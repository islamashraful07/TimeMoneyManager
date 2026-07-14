using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Calendar.v3;
using Google.Apis.Calendar.v3.Data;
using Google.Apis.Services;
using Google.Apis.Util.Store;
using TimeMoneyManager.Models;

namespace TimeMoneyManager.Services;

/// <summary>
/// Handles the OAuth 2.0 connection to Google Calendar and two-way usage:
/// pushing local tasks as events and reading the user's events for display.
/// Tokens are persisted in App_Data/google-tokens via FileDataStore.
/// </summary>
public class GoogleCalendarService
{
    private const string UserId = "local-user";
    private readonly IConfiguration _config;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<GoogleCalendarService> _logger;

    public GoogleCalendarService(IConfiguration config, IWebHostEnvironment env, ILogger<GoogleCalendarService> logger)
    {
        _config = config;
        _env = env;
        _logger = logger;
    }

    public string? ClientId => _config["Google:ClientId"];
    public string? ClientSecret => _config["Google:ClientSecret"];

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret) &&
        !ClientId!.StartsWith("YOUR_");

    private string TokenPath => Path.Combine(_env.ContentRootPath, "App_Data", "google-tokens");

    private GoogleAuthorizationCodeFlow CreateFlow() => new(new GoogleAuthorizationCodeFlow.Initializer
    {
        ClientSecrets = new ClientSecrets { ClientId = ClientId, ClientSecret = ClientSecret },
        Scopes = new[] { CalendarService.Scope.Calendar },
        DataStore = new FileDataStore(TokenPath, true)
    });

    public async Task<bool> IsConnectedAsync()
    {
        if (!IsConfigured) return false;
        var token = await CreateFlow().DataStore.GetAsync<TokenResponse>(UserId);
        return token != null;
    }

    public string GetAuthorizationUrl(string redirectUri)
    {
        var request = CreateFlow().CreateAuthorizationCodeRequest(redirectUri);
        request.State = "tm";
        var uri = request.Build();
        // access_type=offline + prompt=consent ensures we get a refresh token
        return uri + "&access_type=offline&prompt=consent";
    }

    public async Task ExchangeCodeAsync(string code, string redirectUri)
    {
        await CreateFlow().ExchangeCodeForTokenAsync(UserId, code, redirectUri, CancellationToken.None);
    }

    public async Task DisconnectAsync()
    {
        await CreateFlow().DataStore.DeleteAsync<TokenResponse>(UserId);
    }

    private async Task<CalendarService?> GetServiceAsync()
    {
        if (!IsConfigured) return null;
        var flow = CreateFlow();
        var token = await flow.DataStore.GetAsync<TokenResponse>(UserId);
        if (token == null) return null;

        var credential = new UserCredential(flow, UserId, token);
        return new CalendarService(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName = "TimeMoney Manager"
        });
    }

    /// <summary>Creates or updates the Google event for a task. Returns the Google event id, or null when not connected.</summary>
    public async Task<string?> PushTaskAsync(TaskItem task)
    {
        var service = await GetServiceAsync();
        if (service == null) return null;

        var ev = new Event
        {
            Summary = task.Title,
            Description = task.Description,
            Reminders = new Event.RemindersData
            {
                UseDefault = false,
                Overrides = task.ReminderMinutes > 0
                    ? new List<EventReminder> { new() { Method = "popup", Minutes = task.ReminderMinutes } }
                    : new List<EventReminder>()
            }
        };

        if (task.IsAllDay)
        {
            ev.Start = new EventDateTime { Date = task.StartAt.ToString("yyyy-MM-dd") };
            ev.End = new EventDateTime { Date = (task.EndAt ?? task.StartAt).AddDays(1).ToString("yyyy-MM-dd") };
        }
        else
        {
            var end = task.EndAt ?? task.StartAt.AddHours(1);
            ev.Start = new EventDateTime { DateTimeDateTimeOffset = task.StartAt, TimeZone = TimeZoneInfo.Local.Id };
            ev.End = new EventDateTime { DateTimeDateTimeOffset = end, TimeZone = TimeZoneInfo.Local.Id };
        }

        try
        {
            if (!string.IsNullOrEmpty(task.GoogleEventId))
            {
                var updated = await service.Events.Update(ev, "primary", task.GoogleEventId).ExecuteAsync();
                return updated.Id;
            }
            var created = await service.Events.Insert(ev, "primary").ExecuteAsync();
            return created.Id;
        }
        catch (Google.GoogleApiException ex) when (ex.HttpStatusCode == System.Net.HttpStatusCode.NotFound)
        {
            // Event was deleted on Google's side — recreate it
            var created = await service.Events.Insert(ev, "primary").ExecuteAsync();
            return created.Id;
        }
    }

    public async Task DeleteEventAsync(string googleEventId)
    {
        var service = await GetServiceAsync();
        if (service == null) return;
        try
        {
            await service.Events.Delete("primary", googleEventId).ExecuteAsync();
        }
        catch (Google.GoogleApiException ex)
        {
            _logger.LogWarning(ex, "Could not delete Google event {EventId}", googleEventId);
        }
    }

    /// <summary>Read the user's Google Calendar events in a window (for display on the app calendar).</summary>
    public async Task<IList<Event>> GetEventsAsync(DateTime start, DateTime end)
    {
        var service = await GetServiceAsync();
        if (service == null) return new List<Event>();

        var request = service.Events.List("primary");
        request.TimeMinDateTimeOffset = start;
        request.TimeMaxDateTimeOffset = end;
        request.SingleEvents = true;
        request.ShowDeleted = false;
        request.MaxResults = 250;
        request.OrderBy = EventsResource.ListRequest.OrderByEnum.StartTime;

        var result = await request.ExecuteAsync();
        return result.Items ?? new List<Event>();
    }
}
