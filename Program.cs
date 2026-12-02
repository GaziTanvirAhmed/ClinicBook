using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ClinicBook.Data;
using ClinicBook.Services;
using Microsoft.AspNetCore.Identity.UI.Services;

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
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddControllersWithViews();

// These come after AddDefaultIdentity, so our sender replaces the do-nothing one.
builder.Services.AddTransient<SmtpEmailSender>();
builder.Services.AddTransient<IEmailSender>(sp => sp.GetRequiredService<SmtpEmailSender>());
builder.Services.AddScoped<AppointmentMailer>();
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

// Create the database on first run and add sample doctors.
// While the models are still changing: after changing one, delete clinicbook.db.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    db.Database.EnsureCreated();
    SeedData.Ensure(db);
    await AdminSetup.EnsureAsync(scope.ServiceProvider, app.Configuration, app.Logger);
}

app.Run();
