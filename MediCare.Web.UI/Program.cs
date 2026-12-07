
using MediCare.Facade;
using MediCare.DataAccess;
using MediCare.Entities;
using MediCare.Web.UI.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' is missing. Add it to appsettings.json or User Secrets.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddIdentity<ApplicationUser, Role>(options =>
{
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;

    options.User.RequireUniqueEmail = true;

    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

builder.Services.AddFacade();

// Every minute: unconfirmed appointment holds become Expired and the slot is freed.
builder.Services.AddHostedService<AppointmentExpiryService>();

// Task 12: SMS & Email notifications (templates, sandbox sender, retry, delivery log, background job).
// Settings: "Notifications" section in appsettings / User Secrets (optional, safe defaults).
builder.Services.AddNotifications(builder.Configuration, builder.Environment);

// First admin account settings (email/password) come from configuration.
// Development: User Secrets. Production: environment variables.
// Used only when the database has no System Administrator yet.
builder.Services.Configure<AdminSeedOptions>(
    builder.Configuration.GetSection(AdminSeedOptions.SectionName));

var app = builder.Build();

// Seed required Identity roles, and the first administrator if none exists.
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    await IdentitySeeder.SeedRolesAsync(services);

    // Default SMS / email templates (only the missing ones).
    await NotificationSetup.SeedNotificationTemplatesAsync(services);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
