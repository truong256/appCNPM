using Microsoft.EntityFrameworkCore;
using appCNPM.Data;
using appCNPM.Models;
using appCNPM.Services;
using GymManagementMvc.Models;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Đăng ký cấu hình Gemini từ appsettings.json
builder.Services.Configure<GeminiSettings>(
    builder.Configuration.GetSection("Gemini"));

// Đăng ký service AI tạo lịch tập
builder.Services.AddHttpClient<IAIWorkoutService, AIWorkoutService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var dbContext = services.GetRequiredService<AppDbContext>();
    dbContext.Database.Migrate();

    if (!dbContext.UserAccounts.Any(x => x.Role == UserRole.Admin))
    {
        var admin = new Admin
        {
            Name = "System Admin",
            Email = "admin@gym.local",
            Phone = "0123456789"
        };

        dbContext.Admins.Add(admin);
        dbContext.SaveChanges();

        var account = new UserAccount
        {
            UserName = "admin",
            Role = UserRole.Admin,
            IsActive = true,
            AdminId = admin.Id
        };

        var passwordHasher = new PasswordHasher<UserAccount>();
        account.PasswordHash = passwordHasher.HashPassword(account, "admin123");

        dbContext.UserAccounts.Add(account);
        dbContext.SaveChanges();
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Auth}/{action=Login}/{id?}");

app.Run();