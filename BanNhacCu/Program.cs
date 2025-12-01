using BanNhacCu.Data;
using BanNhacCu.Models;
using BanNhacCu.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<ApplicationUser>(options => {
    options.SignIn.RequireConfirmedAccount = false; // Tạm tắt email confirmation cho dễ test
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 6;
})
    .AddRoles<IdentityRole>() // QUAN TRỌNG: Enable Role Management
    .AddEntityFrameworkStores<ApplicationDbContext>();

// Add Session support
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromDays(7); // Session timeout 7 ngày
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Add UserRegistrationService
builder.Services.AddScoped<UserRegistrationService>();

// Add PasswordHasher for NguoiDung model
builder.Services.AddScoped<IPasswordHasher<NguoiDung>, PasswordHasher<NguoiDung>>();

builder.Services.AddControllersWithViews();

var app = builder.Build();

// =============================================
// Seed database với roles và admin user
// =============================================
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        await DbSeeder.SeedAsync(services);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Lỗi khi seed database");
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// Enable Session (phải đặt trước UseAuthorization)
app.UseSession();

app.UseAuthorization();

// =============================================
// AREA ROUTING - Admin & Customer
// =============================================

// Admin Area Routing: /admin, /admin/products, /admin/orders, etc.
app.MapControllerRoute(
    name: "admin",
    pattern: "admin/{controller=Dashboard}/{action=Index}/{id?}",
    defaults: new { area = "Admin" });

// Root Controllers Routing: /account/login, /account/register, /manager, etc.
// QUAN TRỌNG: Đặt TRƯỚC Customer Area để Account/Manager không bị Customer Area bắt
app.MapControllerRoute(
    name: "rootControllers",
    pattern: "{controller}/{action=Index}/{id?}",
    constraints: new { controller = "Account|Manager" });

// Customer Area Routing: /, /products, /cart, etc.
app.MapControllerRoute(
    name: "customer",
    pattern: "{controller=Home}/{action=Index}/{id?}",
    defaults: new { area = "Customer" });

// Identity Razor Pages (Login, Register từ Areas/Identity)
app.MapRazorPages();

app.Run();
