using HistoricalStructureApp.Services;
using Microsoft.SemanticKernel;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// SKService'i kaydet
builder.Services.AddScoped<SKService>();

// Configuration'ý ekle (appsettings.json'dan okumasý için)
builder.Services.AddSingleton<IConfiguration>(builder.Configuration);

var app = builder.Build();

// Diðer middleware ayarlarý...
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=History}/{action=Index}/{id?}");

app.Run();