using System.Net;
using Google;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Calendar.v3;
using Google.Apis.Calendar.v3.Data;
using Google.Apis.Services;

namespace HospitalInformationSystem.Calendar;

// ONE-WAY sync of appointments to the doctors' Google Calendars: our app -> Google, never back.
//
// Why this class exists (the one exception to "controllers use AppDbContext directly"):
// it wraps an EXTERNAL API, not our database. Keeping every Google call here means
//   - the controllers stay readable (one line per sync step instead of Google's request objects),
//   - there is one place that decides whether sync is switched on,
//   - there is one place that turns Google errors into "it didn't work" (null / false) plus a log line.
// It never touches the database: controllers pass in what it needs and save the results
// (calendar_id, google_event_id) themselves, AFTER their own database save.
//
// Registered as a singleton in Program.cs, because it holds the authenticated CalendarService
// (which reuses its access token until it expires, then fetches a new one by itself).
//
// Failure policy: the database is the source of truth and the calendar only a mirror. No method
// here throws for a Google problem: they log a warning and return null/false, and the caller
// shows a yellow warning. A booking never fails because Google is unreachable.
public class GoogleCalendarSync
{
    // Tag on every event we create (extendedProperties.private), so we can find our own events
    // again (the reset deletes them) without ever touching anything else in the calendar.
    public const string SourceTag = "hospital-info-system";

    private readonly CalendarService? _service; // null = sync switched off
    private readonly GoogleCalendarSettings _settings;
    private readonly ILogger<GoogleCalendarSync> _logger;

    public GoogleCalendarSync(IConfiguration configuration, IWebHostEnvironment env, ILogger<GoogleCalendarSync> logger)
    {
        _logger = logger;
        _settings = configuration.GetSection("GoogleCalendar").Get<GoogleCalendarSettings>() ?? new GoogleCalendarSettings();

        if (!_settings.Enabled)
        {
            logger.LogInformation("Google Calendar sync is OFF (GoogleCalendar:Enabled is false). Appointments are only saved in the database.");
            return;
        }

        // A relative path is taken from the project folder; an absolute path (outside the repo) is used as it is.
        var keyPath = string.IsNullOrWhiteSpace(_settings.KeyFilePath) ? "" : Path.Combine(env.ContentRootPath, _settings.KeyFilePath);
        if (!File.Exists(keyPath))
        {
            logger.LogWarning("Google Calendar sync is OFF: the service account key file was not found ({KeyFile}). Check GoogleCalendar:KeyFilePath.",
                string.IsNullOrWhiteSpace(_settings.KeyFilePath) ? "no path set" : keyPath);
            return;
        }

        try
        {
            // Service account login: the JSON key holds the account's email and private key. The
            // library signs a short request with that key and swaps it at Google for an access token
            // with the Calendar scope; the token goes with every API call. No user has to log in.
            // CredentialFactory replaces the older GoogleCredential.FromFile (marked obsolete),
            // and asking for ServiceAccountCredential refuses any other kind of key file.
            var credential = CredentialFactory.FromFile<ServiceAccountCredential>(keyPath)
                .ToGoogleCredential()
                .CreateScoped(CalendarService.Scope.Calendar);

            _service = new CalendarService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = "Hospital Information System",
            });
            logger.LogInformation("Google Calendar sync is ON (time zone {TimeZone}).", _settings.TimeZone);
        }
        catch (Exception ex)
        {
            // A damaged or wrong key file. Only the message is logged, never the file's contents.
            logger.LogWarning("Google Calendar sync is OFF: the key file could not be loaded ({Message}).", ex.Message);
        }
    }

    public bool IsEnabled => _service != null;

    // Seeded doctors' email -> calendar id (from the settings), used by the database initializer.
    public IReadOnlyDictionary<string, string> SeedDoctorCalendars => _settings.SeedDoctorCalendars;

    // Creates the event for a booked appointment. Returns the Google event id, or null if it failed.
    public async Task<string?> CreateEventAsync(string calendarId, CalendarAppointment appointment)
    {
        if (_service == null) return null;

        var newEvent = new Event
        {
            // PRIVACY: this puts the patient's name in a third-party calendar. A real clinic would
            // have to decide whether that is allowed (or show only the appointment type and id).
            // For this demo we show the name, so the calendar is easy to check.
            Summary = $"{TypeLabel(appointment.AppointmentType)}: {appointment.PatientName}",
            Description =
                $"Patient ID: {appointment.PatientId}\n" +
                $"Appointment ID: {appointment.AppointmentId}\n" +
                (string.IsNullOrWhiteSpace(appointment.Notes) ? "" : $"Notes: {appointment.Notes}\n") +
                "\nManaged by Hospital Information System. Changes made in Google Calendar are not synced back.",
            Start = EventTime(appointment.StartUtc),
            End = EventTime(appointment.StartUtc.AddMinutes(30)),
            ExtendedProperties = new Event.ExtendedPropertiesData
            {
                Private__ = new Dictionary<string, string>
                {
                    ["source"] = SourceTag,
                    ["appointmentId"] = appointment.AppointmentId.ToString(),
                },
            },
        };

        try
        {
            var created = await _service.Events.Insert(newEvent, calendarId).ExecuteAsync();
            return created.Id;
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Google Calendar: could not create the event for appointment {AppointmentId}: {Message}",
                appointment.AppointmentId, ex.Message);
            return null;
        }
    }

    // Moves an event to a new start (end = start + 30 minutes). Returns false if it failed.
    public async Task<bool> UpdateEventAsync(string calendarId, string eventId, DateTime newStartUtc)
    {
        if (_service == null) return false;

        try
        {
            // Patch sends only the fields we change; title, description and tags stay as they are.
            var changes = new Event { Start = EventTime(newStartUtc), End = EventTime(newStartUtc.AddMinutes(30)) };
            await _service.Events.Patch(changes, calendarId, eventId).ExecuteAsync();
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Google Calendar: could not update event {EventId}: {Message}", eventId, ex.Message);
            return false;
        }
    }

    // Deletes an event. Returns true when it is gone, including when Google says it was already
    // deleted (404 Not Found or 410 Gone, e.g. someone removed it by hand in Google Calendar).
    public async Task<bool> DeleteEventAsync(string calendarId, string eventId)
    {
        if (_service == null) return false;

        try
        {
            await _service.Events.Delete(calendarId, eventId).ExecuteAsync();
            return true;
        }
        catch (GoogleApiException ex) when (ex.HttpStatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone)
        {
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Google Calendar: could not delete event {EventId}: {Message}", eventId, ex.Message);
            return false;
        }
    }

    // Creates a calendar for a doctor the admin just added, and shares it (read-only) with the
    // doctor and with the demo viewer. Returns the new calendar's id, or null if it couldn't be created.
    //
    // Why the app creates the calendars itself: no manual Google setup per doctor. The calendar
    // belongs to our service account, and sharing it lets the doctor see it in their own Google
    // Calendar. A real hospital on Google Workspace would instead use domain-wide delegation: the
    // service account may then act as each staff member and write straight into the doctor's own
    // work calendar, with no extra calendars and no sharing.
    public async Task<string?> CreateDoctorCalendarAsync(string doctorName, string doctorEmail)
    {
        if (_service == null) return null;

        // Doctors are usually entered as "Dr. Name"; don't end up with "Dr. Dr. Name".
        var name = doctorName.StartsWith("Dr. ", StringComparison.OrdinalIgnoreCase) ? doctorName[4..] : doctorName;
        string calendarId;
        try
        {
            var calendar = await _service.Calendars.Insert(new Google.Apis.Calendar.v3.Data.Calendar
            {
                Summary = $"Dr. {name} – Dental Clinic",
                TimeZone = _settings.TimeZone,
            }).ExecuteAsync();
            calendarId = calendar.Id;
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Google Calendar: could not create a calendar for {Doctor}: {Message}", doctorName, ex.Message);
            return null;
        }

        // Sharing can fail on its own (e.g. the address isn't a Google account). The calendar
        // still works, so we only log it and carry on with the next address.
        var shareWith = new List<string> { doctorEmail };
        if (!string.IsNullOrWhiteSpace(_settings.DemoViewerEmail))
        {
            shareWith.Add(_settings.DemoViewerEmail.Trim());
        }
        foreach (var email in shareWith)
        {
            try
            {
                var rule = new AclRule { Role = "reader", Scope = new AclRule.ScopeData { Type = "user", Value = email } };
                await _service.Acl.Insert(rule, calendarId).ExecuteAsync();
                _logger.LogInformation("Google Calendar: shared {Calendar} with {Email} (reader).", calendarId, email);
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Google Calendar: could not share the calendar of {Doctor} with {Email}: {Message}",
                    doctorName, email, ex.Message);
            }
        }
        return calendarId;
    }

    // Used by the reset: deletes every event WE created in this calendar (tagged source =
    // hospital-info-system) and nothing else. Returns how many were deleted, or -1 if it failed.
    public async Task<int> ClearAppEventsAsync(string calendarId)
    {
        if (_service == null) return -1;

        try
        {
            var deleted = 0;
            string? pageToken = null;
            do
            {
                var request = _service.Events.List(calendarId);
                request.PrivateExtendedProperty = $"source={SourceTag}"; // Google filters by our tag
                request.MaxResults = 250;
                request.PageToken = pageToken;
                var page = await request.ExecuteAsync();

                foreach (var item in page.Items)
                {
                    if (await DeleteEventAsync(calendarId, item.Id))
                    {
                        deleted++;
                    }
                }
                pageToken = page.NextPageToken;
            } while (pageToken != null);
            return deleted;
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Google Calendar: could not clear the app's events in {Calendar}: {Message}", calendarId, ex.Message);
            return -1;
        }
    }

    // A time for Google: the exact moment plus the clinic's time zone, so Google shows it at the
    // right local time (and handles daylight saving) whatever zone the viewer is in.
    private EventDateTime EventTime(DateTime utc)
    {
        return new EventDateTime
        {
            DateTimeDateTimeOffset = new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc)),
            TimeZone = _settings.TimeZone,
        };
    }

    // "follow_up" -> "Follow-up", "treatment" -> "Treatment".
    private static string TypeLabel(string type)
    {
        var text = type.Replace('_', '-');
        return char.ToUpper(text[0]) + text[1..];
    }
}

// What the controllers pass in to create an event.
public record CalendarAppointment(int AppointmentId, int PatientId, string PatientName, string AppointmentType,
    DateTime StartUtc, string? Notes);

// The "GoogleCalendar" section of appsettings*.json.
public class GoogleCalendarSettings
{
    public bool Enabled { get; set; }

    // Path to the service account's JSON key. Keep it OUTSIDE the repo (it is a password).
    public string KeyFilePath { get; set; } = "";

    // The clinic's time zone, sent with every event (IANA name, e.g. "Africa/Cairo").
    public string TimeZone { get; set; } = "Africa/Cairo";

    // Optional: a Google account that also gets read access to calendars created for new doctors.
    public string DemoViewerEmail { get; set; } = "";

    // Seeded doctors' email -> the id of the test calendar prepared for them.
    public Dictionary<string, string> SeedDoctorCalendars { get; set; } = new();
}
