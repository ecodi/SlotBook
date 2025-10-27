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

// Add DbContext with SQLite
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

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

// Add Authentication (skip in Testing environment - handled by test infrastructure)
if (builder.Environment.EnvironmentName != "Testing")
{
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

app.UseHttpsRedirection();

// Add security headers
app.Use(async (context, next) =>
{
    context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Append("X-Frame-Options", "DENY");
    context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");
    await next();
});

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