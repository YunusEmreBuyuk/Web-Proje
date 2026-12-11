using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Mcp;
using VetKlinik.Models;
using VetKlinik.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        // API'de enum'lar sayi yerine yazi olarak donsun: "Durum": "Bekliyor"
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// veritabani baglantisi (sqlite)
builder.Services.AddDbContext<VeritabaniContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("VeritabaniBaglantisi")));

// randevu is kurallari (MVC, API ve MCP ayni servisi kullanacak)
builder.Services.AddScoped<RandevuServisi>();
builder.Services.AddScoped<AsiServisi>();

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

    // API isteklerinde giris sayfasina yonlendirmek yerine dogru durum kodunu don
    // (giris yok -> 401, yetki yok -> 403)
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }
        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };

    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// ---------------- MCP (Model Context Protocol) ----------------

// MCP istemcileri cerez kullanamadigi icin "Authorization: Bearer vk_..." anahtariyla giris yapiyor
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpAnahtarDogrulayici>(McpAnahtarDogrulayici.SemaAdi, null);

builder.Services.AddAuthorization(options =>
{
    // /mcp ucu sadece gecerli MCP anahtariyla gelen isteklere acik
    options.AddPolicy("McpPolitikasi", policy =>
    {
        policy.AddAuthenticationSchemes(McpAnahtarDogrulayici.SemaAdi);
        policy.RequireAuthenticatedUser();
    });
});

// MCP sunucusu: araclar Mcp/VetKlinikAraclari.cs icinde
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<VetKlinikAraclari>();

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

// api controller'lari ([Route("api/...")] ile tanimlananlar)
app.MapControllers();

// MCP ucu: http://localhost:5080/mcp (anahtarsiz istek 401 alir)
app.MapMcp("/mcp").RequireAuthorization("McpPolitikasi");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
