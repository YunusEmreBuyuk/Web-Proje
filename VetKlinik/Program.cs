using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// veritabani baglantisi (sqlite)
builder.Services.AddDbContext<VeritabaniContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("VeritabaniBaglantisi")));

// randevu is kurallari (MVC, API ve MCP ayni servisi kullanacak)
builder.Services.AddScoped<RandevuServisi>();

// identity (uyelik ve roller)
builder.Services.AddIdentity<Kullanici, IdentityRole>(options =>
    {
        // odevde admin sifresi "sau" oldugu icin sifre kurallarini gevsettik
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;

        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<VeritabaniContext>()
    .AddDefaultTokenProviders();

// giris yapilmadan korumali sayfaya gidilirse buraya yonlendir
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.LogoutPath = "/Hesap/Cikis";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";
});

var app = builder.Build();

// uygulama acilirken migrationlari uygula ve ornek verileri ekle
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<VeritabaniContext>();
    db.Database.Migrate();
    await BaslangicVerileri.EkleAsync(scope.ServiceProvider);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

// once kimlik dogrulama (kim?), sonra yetkilendirme (ne yapabilir?)
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
