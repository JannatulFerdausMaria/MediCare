
using MediCare.Facade;
using MediCare.DataAccess;
using MediCare.DataAccess.Audit;
using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Web.UI.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Task 20: a user with a temporary password is sent to "Change password" first.
builder.Services.AddControllersWithViews(options =>
    options.Filters.Add<MustChangePasswordFilter>());

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' is missing. Add it to appsettings.json or User Secrets.");

// Task 14: Audit & Compliance. Every save of the important tables writes an AuditLog row automatically
// (who, when, IP, old / new values). The user comes from the current web request.
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<IAuditUserProvider, HttpAuditUserProvider>();
builder.Services.AddSingleton<AuditSaveChangesInterceptor>();

builder.Services.AddDbContext<ApplicationDbContext>((services, options) =>
    options.UseSqlServer(connectionString)
           .AddInterceptors(services.GetRequiredService<AuditSaveChangesInterceptor>()));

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

// Task 20: reset-password and verify-email links in emails work for 2 hours only.
builder.Services.Configure<DataProtectionTokenProviderOptions>(options =>
    options.TokenLifespan = TimeSpan.FromHours(MediCare.Framework.AccountSecurity.LinkValidHours));

// Task 20: forgot password, reset password, change password, verify email.
builder.Services.AddMemoryCache();
builder.Services.AddScoped<AccountSecurityHelper>();

// Task 19: one login page for everyone; a page the role cannot open shows Access Denied.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});

// Task 19: when the Super Admin changes a role or deactivates an account, that user's login
// is checked again within 1 minute (they must log in again and get the new menu).
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.FromMinutes(1));

// Task 19: secure by default. Any page WITHOUT [Authorize] / [AllowAnonymous] needs a login,
// so a new controller can never be left open by mistake. Public pages say [AllowAnonymous].
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

builder.Services.AddFacade();

// Every minute: unconfirmed appointment holds become Expired and the slot is freed.
builder.Services.AddHostedService<AppointmentExpiryService>();

// Task 17: open referrals past their record-access end become Expired (every 10 minutes).
builder.Services.AddHostedService<ReferralExpiryService>();

// Task 12: SMS & Email notifications (templates, sandbox sender, retry, delivery log, background job).
// Settings: "Notifications" section in appsettings / User Secrets (optional, safe defaults).
builder.Services.AddNotifications(builder.Configuration, builder.Environment);

// Task 16: MediCare AI Assistant. Works without any key (rule-based).
// Optional online model: "AiAssistant" section; the API key ONLY in User Secrets ("AiAssistant:ApiKey").
builder.Services.AddAiAssistant(builder.Configuration);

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

// CSS / JS / images are public (the login page needs them too).
app.MapStaticAssets().AllowAnonymous();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
