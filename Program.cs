using System.Globalization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using NwptOhs;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;
var b = WebApplication.CreateBuilder(args);
b.Services.AddDbContext<Db>(o => o.UseSqlite("Data Source=ohs.db"));
b.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o => o.LoginPath = "/Account/Login");
b.Services.AddControllersWithViews();
var app = b.Build();
using (var s = app.Services.CreateScope()) Seed.Run(s.ServiceProvider.GetRequiredService<Db>());
app.UseStaticFiles(); app.UseRouting(); app.UseAuthentication(); app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Ohs}/{action=Dashboard}/{id?}");
app.Run();
