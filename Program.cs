using Microsoft.AspNetCore.Identity; // dotnet add package Microsoft.AspNetCore.Identity.EntityFrameworkCore
using Microsoft.EntityFrameworkCore; // dotnet add package Microsoft.EntityFrameworkCore.SqlServer
using WebApplication1.Data;
using WebApplication1.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 8; // мінімум 8
    options.Password.RequireDigit = true; // хоча б одна цифра
    options.Password.RequireUppercase = true; // хоча б одна велика літера
    options.Password.RequireNonAlphanumeric = true; 
    options.Password.RequireLowercase = true; // хоча б одна мала літера

    // !!! Lockout — захист від brute-force
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;
})
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders(); 

builder.Services.ConfigureApplicationCookie(options =>
{ 
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

var app = builder.Build();

// ініціалізацію бази даних було перенесено в Data / DbInitializer.cs, так краще
if (app.Environment.IsDevelopment())
{
    await DbInitializer.InitializeAsync(app.Services);
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute( 
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");

app.Run();