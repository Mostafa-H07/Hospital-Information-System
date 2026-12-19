using HospitalInformationSystem.Calendar;
using HospitalInformationSystem.Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(options =>
{
    // Checks the antiforgery token on every POST, so nobody has to remember
    // [ValidateAntiForgeryToken] on each action. Forms built with the form tag
    // helper (<form asp-action="...">) include the token automatically.
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

// The real connection string (with your password) goes in appsettings.Development.json,
// which is git-ignored. Copy appsettings.Development.example.json to create it.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("HospitalDb"))
           .UseSnakeCaseNamingConvention());

// One-way Google Calendar sync (see Calendar/GoogleCalendarSync.cs). A singleton: it holds the
// logged-in Google client for the whole app. Switched off by GoogleCalendar:Enabled = false or a missing key file.
builder.Services.AddSingleton<GoogleCalendarSync>();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.LogoutPath = "/logout";
        // Logged in, but the role isn't allowed on the page (e.g. a patient opening /Patients).
        options.AccessDeniedPath = "/access-denied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true; // each request within the 8 hours extends the session
    });

var app = builder.Build();

// Make sure the database, its tables (from database/*.sql) and the login accounts exist.
// "dotnet run -- --reset-db" recreates everything from the scripts (deletes all data).
// We also accept --reset-db when it reaches args without the "--" separator.
var resetDatabase = args.Any(a => string.Equals(a, "--reset-db", StringComparison.OrdinalIgnoreCase));
bool databaseReady;
// Creating the calendar sync here logs, at startup, whether sync is on or off.
var calendar = app.Services.GetRequiredService<GoogleCalendarSync>();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    databaseReady = await DatabaseInitializer.InitializeAsync(db, app.Environment, app.Logger, calendar, resetDatabase);
}
if (!databaseReady)
{
    // The error is already logged. Stop with a non-zero exit code instead of serving pages
    // on top of stale or missing data. DisposeAsync flushes the log to the console first.
    await app.DisposeAsync();
    return 1;
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
// MapStaticAssets only knows files that existed at build time; this serves files from disk, including uploaded photos.
app.UseStaticFiles();
app.UseRouting();

// Order matters: first find out WHO the user is (read the cookie),
// then decide WHETHER they may see the page.
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
return 0;
