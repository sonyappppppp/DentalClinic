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
var app = builder.Build();

// ============================================
// DEBUG (удалить после проверки)
// ============================================
Console.WriteLine("=== CONFIG CHECK ===");
Console.WriteLine($"ApiKey: [{app.Configuration["YandexGpt:ApiKey"]}]");
Console.WriteLine($"FolderId: [{app.Configuration["YandexGpt:FolderId"]}]");
Console.WriteLine($"ModelUri: [{app.Configuration["YandexGpt:ModelUri"]}]");
Console.WriteLine("====================");

// ============================================
// MIDDLEWARE
// ============================================
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

// ============================================
// СОЗДАНИЕ РОЛЕЙ, ПОЛЬЗОВАТЕЛЕЙ И ВРАЧЕЙ (ОДИН using!)
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
    var context = services.GetRequiredService<ApplicationDbContext>();

    // ============================================
    // 1. СОЗДАЁМ РОЛИ В ТАБЛИЦЕ AspNetRoles
    // ============================================
    var roleNames = new[] { "Admin", "Dentist", "Patient" };
    var roles = new Dictionary<string, IdentityRole>();

    foreach (var roleName in roleNames)
    {
        // Проверяем, есть ли роль в таблице AspNetRoles
        var role = await roleManager.FindByNameAsync(roleName);
        if (role == null)
        {
            // Создаём роль в таблице
            var result = await roleManager.CreateAsync(new IdentityRole(roleName));
            if (result.Succeeded)
            {
                role = await roleManager.FindByNameAsync(roleName);
                Console.WriteLine($"✅ Роль '{roleName}' создана в таблице AspNetRoles (Id={role?.Id})");
            }
            else
            {
                Console.WriteLine($"❌ Ошибка создания роли '{roleName}': {string.Join(", ", result.Errors.Select(e => e.Description))}");
            }
        }
        else
        {
            Console.WriteLine($"ℹ️ Роль '{roleName}' уже есть в таблице (Id={role.Id})");
        }
        roles[roleName] = role!;
    }

    // ============================================
    // 2. СОЗДАЁМ ПАЦИЕНТА и назначаем роль ИЗ ТАБЛИЦЫ
    // ============================================
    var patientEmail = "patient@clinic.ru";
    if (await userManager.FindByEmailAsync(patientEmail) == null)
    {
        var patient = new ApplicationUser
        {
            UserName = patientEmail,
            Email = patientEmail,
            EmailConfirmed = true,
            FullName = "Петрова Мария Сергеевна"
        };

        var createResult = await userManager.CreateAsync(patient, "Patient123!");
        if (createResult.Succeeded)
        {
            // ✅ Назначаем роль ИЗ ТАБЛИЦЫ AspNetRoles
            var patientRole = roles["Patient"];
            await userManager.AddToRoleAsync(patient, patientRole.Name);
            Console.WriteLine($"✅ Пациент создан: {patientEmail} → роль '{patientRole.Name}' (Id={patientRole.Id})");
        }
    }

    // ============================================
    // 3. СОЗДАЁМ ВРАЧЕЙ и назначаем роль ИЗ ТАБЛИЦЫ
    // ============================================
    var dentistAccounts = new (string Email, string Name)[]
    {
        ("dentist@clinic.ru",  "Иванов Иван Иванович"),
        ("ortodont@clinic.ru", "Петрова Мария Сергеевна"),
        ("surgeon@clinic.ru",  "Сидоров Алексей Петрович"),
        ("parodont@clinic.ru", "Козлова Елена Дмитриевна"),
        ("ortoped@clinic.ru",  "Новиков Дмитрий Александрович"),
        ("kids@clinic.ru",     "Смирнова Ольга Викторовна"),
        ("implant@clinic.ru",  "Кузнецов Андрей Сергеевич"),
    };

    var dentistRole = roles["Dentist"];

    foreach (var (email, name) in dentistAccounts)
    {
        if (await userManager.FindByEmailAsync(email) == null)
        {
            var d = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = name
            };

            var createResult = await userManager.CreateAsync(d, "Dentist123!");
            if (createResult.Succeeded)
            {
                // ✅ Назначаем роль Dentist ИЗ ТАБЛИЦЫ AspNetRoles
                await userManager.AddToRoleAsync(d, dentistRole.Name);

                // Привязываем к карточке врача
                var doc = context.Doctors.FirstOrDefault(x => x.FullName == name);
                if (doc != null)
                {
                    doc.AspNetUserId = d.Id;
                    await context.SaveChangesAsync();
                }
                Console.WriteLine($"✅ Врач: {email} → роль '{dentistRole.Name}' (Id={dentistRole.Id}) → {name}");
            }
        }
    }

    // ============================================
    // 4. СОЗДАЁМ АДМИНА и назначаем роль ИЗ ТАБЛИЦЫ
    // ============================================
    var adminEmail = "admin@clinic.ru";
    if (await userManager.FindByEmailAsync(adminEmail) == null)
    {
        var admin = new ApplicationUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            EmailConfirmed = true,
            FullName = "Администратор Системы"
        };

        var createResult = await userManager.CreateAsync(admin, "Admin123!");
        if (createResult.Succeeded)
        {
            // ✅ Назначаем роль Admin ИЗ ТАБЛИЦЫ AspNetRoles
            var adminRole = roles["Admin"];
            await userManager.AddToRoleAsync(admin, adminRole.Name);
            Console.WriteLine($"✅ Админ создан: {adminEmail} → роль '{adminRole.Name}' (Id={adminRole.Id})");
        }
    }
}
// ============================================
// МАРШРУТЫ (СНАРУЖИ using!)
// ============================================
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();
app.MapHub<ChatHub>("/chatHub");
app.MapHub<NotificationHub>("/notificationHub");

// ============================================
// ЗАПУСК (СНАРУЖИ using!)
// ============================================
app.Run();