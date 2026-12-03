using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ClinicBook.Data;
using ClinicBook.Services;
using Microsoft.AspNetCore.Identity.UI.Services;
using ClinicBook.Localization;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Email settings: see the "Email" section in appsettings.json.
builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection("Email"));
var requireConfirmed = builder.Configuration.GetValue<bool>("Email:RequireConfirmedAccount");
builder.Services.AddDefaultIdentity<IdentityUser>(options => options.SignIn.RequireConfirmedAccount = requireConfirmed)
    .AddRoles<IdentityRole>()
    .AddErrorDescriber<LocalizedIdentityErrors>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

// An admin or a doctor who logs in lands on their own start page instead of the public home page.
// The sign-in event only marks the request; the redirect is changed just before it is sent.
builder.Services.ConfigureApplicationCookie(options =>
{
    var signedIn = options.Events.OnSignedIn;
    options.Events.OnSignedIn = async context =>
    {
        await signedIn(context);
        if (context.Principal?.IsInRole(AdminSetup.Role) == true) context.HttpContext.Items["PortalHome"] = "/Dashboard";
        else if (context.Principal?.IsInRole(AdminSetup.DoctorRole) == true) context.HttpContext.Items["PortalHome"] = "/DoctorPortal";
    };
});

// English and Bangla: see the Localization folder.
builder.Services.AddControllersWithViews().AddBangla();

// These come after AddDefaultIdentity, so our sender replaces the do-nothing one.
builder.Services.AddTransient<SmtpEmailSender>();
builder.Services.AddTransient<IEmailSender>(sp => sp.GetRequiredService<SmtpEmailSender>());
builder.Services.AddScoped<AppointmentMailer>();
builder.Services.AddScoped<AppointmentRescheduler>();
builder.Services.AddScoped<DoctorAccess>();
builder.Services.AddScoped<ClinicProfile>();
builder.Services.AddHostedService<ReminderService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        if (context.Items["PortalHome"] is string home && context.Response.StatusCode == StatusCodes.Status302Found
            && context.Response.Headers.Location.ToString() is "/" or "")
        {
            context.Response.Headers.Location = home;
        }
        return Task.CompletedTask;
    });
    await next();
});
app.UseBangla();

// Authentication finds out who you are; authorization decides what you may open.
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

// Create or update the database, then add sample doctors on the first run.
// After changing a model: dotnet ef migrations add <Name>  (see the README).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    DatabaseSetup.Migrate(db);
    SeedData.Ensure(db);
    await AdminSetup.EnsureAsync(scope.ServiceProvider, app.Configuration, app.Logger);
}

app.Run();
