using DentalClinic.Data;
using DentalClinic.Hubs;
using DentalClinic.Models;
using DentalClinic.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Net.Http.Headers;

var builder = WebApplication.CreateBuilder(args);

// ============================================
// 1. РЕГИСТРАЦИЯ СЕРВИСОВ
// ============================================

// База данных
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// Identity с ролями
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
    options.Password.RequiredLength = 6;
    options.Password.RequireDigit = true;
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Настройка cookie авторизации
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

// HttpClient для YandexGPT
builder.Services.AddHttpClient<IChatBotService, YandexGptChatBotService>(client =>
{
    client.BaseAddress = new Uri("https://llm.api.cloud.yandex.net/");
    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
});

// SignalR
builder.Services.AddSignalR();

// MVC и Razor Pages
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

// ============================================
// 2. СОЗДАНИЕ ПРИЛОЖЕНИЯ
// ============================================
var app = builder.Build();

// ============================================
// 3. DEBUG-ВЫВОД КОНФИГА (удалить после проверки)
// ============================================
Console.WriteLine("=== CONFIG CHECK ===");
Console.WriteLine($"ApiKey: [{app.Configuration["YandexGpt:ApiKey"]}]");
Console.WriteLine($"FolderId: [{app.Configuration["YandexGpt:FolderId"]}]");
Console.WriteLine($"ModelUri: [{app.Configuration["YandexGpt:ModelUri"]}]");
Console.WriteLine("====================");

// ============================================
// 4. MIDDLEWARE (порядок важен!)
// ============================================
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

// ВАЖНО: Authentication ДО Authorization!
app.UseAuthentication();
app.UseAuthorization();

// ============================================
// 5. СОЗДАНИЕ РОЛЕЙ И ПОЛЬЗОВАТЕЛЕЙ
// ============================================
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

    var roles = new[] { "Admin", "Dentist", "Patient" };
    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new IdentityRole(role));
    }

    // ... (код создания dentist@clinic.ru и patient@clinic.ru как у вас) ...
}   // ← using закрывается ЗДЕСЬ, до маршрутов

// ============================================
// 6. МАРШРУТЫ (СНАРУЖИ using!)
// ============================================
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();
app.MapHub<ChatHub>("/chatHub");
app.MapHub<NotificationHub>("/notificationHub");

// ============================================
// 7. ЗАПУСК (СНАРУЖИ using!)
// ============================================
app.Run();