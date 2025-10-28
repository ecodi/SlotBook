using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SlotBook.Configuration;
using SlotBook.Models;
using SlotBook.Services;
using SlotBook.Services.Specifications;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Add Antiforgery services
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
});

// Add BookingSettings configuration with validation
builder.Services.AddOptions<BookingSettings>()
    .Bind(builder.Configuration.GetSection("BookingSettings"))
    .ValidateOnStart();

builder.Services.AddSingleton<IValidateOptions<BookingSettings>, BookingSettingsValidator>();

// Add DbContext
if (builder.Environment.EnvironmentName == "Testing")
{
    // Use in-memory database for E2E tests
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseInMemoryDatabase("E2ETestDb"));
}
else
{
    // Use SQLite for Development/Production
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));
}

// Register Business Services
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddScoped<ICalendarService, CalendarService>();

// Register Time Formatter based on configuration
builder.Services.AddScoped<ITimeFormatter>(sp =>
{
    var settings = sp.GetRequiredService<IOptions<BookingSettings>>().Value;
    return settings.TimeDisplayFormat == "12-hour"
        ? new TwelveHourTimeFormatter()
        : new TwentyFourHourTimeFormatter();
});

// Register Booking Specifications
builder.Services.AddScoped<IBookingSpecification, FutureDateSpecification>();
builder.Services.AddScoped<IBookingSpecification, BookingWindowSpecification>();
builder.Services.AddScoped<IBookingSpecification, WorkingHoursSpecification>();
builder.Services.AddScoped<IBookingSpecification, WorkingDaysSpecification>();
builder.Services.AddScoped<IBookingSpecification, SlotAlignmentSpecification>();

// Add Authentication
if (builder.Environment.EnvironmentName == "Testing")
{
    // Testing environment: Cookie auth only (TestAuthController handles login)
    builder.Services.AddAuthentication(options =>
        {
            options.DefaultScheme = "Cookies";
        })
        .AddCookie("Cookies", options =>
        {
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.None; // Allow HTTP in tests
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.ExpireTimeSpan = TimeSpan.FromHours(24);
            options.SlidingExpiration = true;
            options.LoginPath = "/test-login"; // Redirect to test login
        });
}
else
{
    // Production/Development: Cookie auth + Google OAuth
    builder.Services.AddAuthentication(options =>
        {
            options.DefaultScheme = "Cookies";
            options.DefaultChallengeScheme = "Google";
        })
        .AddCookie("Cookies", options =>
        {
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.ExpireTimeSpan = TimeSpan.FromHours(24);
            options.SlidingExpiration = true;
        })
        .AddGoogle("Google", options =>
        {
            options.ClientId = builder.Configuration["Authentication:Google:ClientId"]!;
            options.ClientSecret = builder.Configuration["Authentication:Google:ClientSecret"]!;
            options.SaveTokens = true;
        });
}

var app = builder.Build();

// Apply migrations automatically in development
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    db.Database.Migrate();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// Don't redirect to HTTPS in Testing environment
if (app.Environment.EnvironmentName != "Testing")
{
    app.UseHttpsRedirection();
}

// Add security headers
app.Use(async (context, next) =>
{
    context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Append("X-Frame-Options", "DENY");
    context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");
    await next();
});

// Enable static files for Testing environment
if (app.Environment.EnvironmentName == "Testing")
{
    app.UseStaticFiles(); // Serve wwwroot files
}

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Calendar}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();

// Make Program class accessible to test project
public partial class Program { }