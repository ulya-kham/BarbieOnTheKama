using Kama;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
string connection = builder.Configuration.GetConnectionString("Game")
    ?? "Host=127.0.0.1;Port=55438;Database=barbie_on_the_kama;" +
       "Username=kama;Passfile=" + Path.GetFullPath(
           "../.local/pgpass.conf", builder.Environment.ContentRootPath);
builder.Services.AddDbContext<GameDb>(options =>
    options.UseNpgsql(connection));
builder.Services.AddControllersWithViews(options =>
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
WebApplication app = builder.Build();
app.MapDefaultControllerRoute();
app.Run();
