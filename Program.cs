using LMS_WEB_APP.Data;
using LMS_WEB_APP.Helpers;
using LMS_WEB_APP.Attributes;
using Microsoft.EntityFrameworkCore;
using LMS_WEB_APP.Services;

var builder = WebApplication.CreateBuilder(args);

// -------------------- Add Services --------------------

// Add MVC with views
builder.Services.AddControllersWithViews();

// Add Session Support
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(1);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Register DbContext
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Connection")));

// ✅ Register custom services for permission handling
builder.Services.AddScoped<PermissionHelper>();

builder.Services.AddScoped<ILedgerService, LedgerService>();


// builder.Services.AddScoped<RequireModuleAndSubPermissionFilter>();

builder.Services.AddAuthentication("Cookies")
    .AddCookie("Cookies", options =>
    {
        options.LoginPath = "/Auth/Login";
        options.AccessDeniedPath = "/Auth/AccessDenied";
    });
// ...existing code...


// -------------------- Build App --------------------
var app = builder.Build();

// -------------------- Configure Middleware --------------------

// Use Exception Handler in Production
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

// Enable Session
app.UseSession();

app.UseAuthentication();
app.UseAuthorization(); 

// ✅ Custom Middleware to Force Login Check
app.Use(async (context, next) =>
{
    var path = context.Request.Path.Value?.ToLower();
    if (!string.IsNullOrEmpty(path) &&
        !path.StartsWith("/auth/login") &&
        !path.StartsWith("/auth/logout") &&
        context.Session.GetInt32("UserId") == null)
    {
        context.Response.Redirect("/Auth/Login");
        return;
    }

    await next();
});

// -------------------- Configure Routes --------------------
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
