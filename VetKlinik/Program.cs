using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// veritabani baglantisi (sqlite)
builder.Services.AddDbContext<VeritabaniContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("VeritabaniBaglantisi")));

var app = builder.Build();

// uygulama acilirken migrationlari uygula ve ornek verileri ekle
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<VeritabaniContext>();
    db.Database.Migrate();
    BaslangicVerileri.Ekle(db);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
