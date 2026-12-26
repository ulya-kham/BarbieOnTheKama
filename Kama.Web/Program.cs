using Kama;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.DataProtection;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
string local = Path.GetFullPath("../.local",
    builder.Environment.ContentRootPath);
string connection = builder.Configuration.GetConnectionString("Game")
    ?? "Host=127.0.0.1;Port=55438;Database=barbie_on_the_kama;" +
       "Username=kama_web;Passfile=" + Path.Combine(local,"pgpass.conf");
builder.Services.AddDbContext<GameDb>(options =>
    options.UseNpgsql(connection));
IDataProtectionBuilder protection = builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(local + "/keys"));
if (OperatingSystem.IsWindows())
{
    protection.ProtectKeysWithDpapi();
}
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.User.AllowedUserNameCharacters = "";
    options.Password.RequiredLength = 10;
    options.Password.RequireNonAlphanumeric = false;
    options.Lockout.MaxFailedAccessAttempts = 5;
}).AddEntityFrameworkStores<GameDb>();
builder.Services.Configure<SecurityStampValidatorOptions>(
    options => options.ValidationInterval = TimeSpan.FromMinutes(1));
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/Denied";
    options.Cookie.SameSite = SameSiteMode.Lax;
});
builder.Services.AddControllersWithViews(options =>
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddScoped<ProfileService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<FishingService>();
WebApplication app = builder.Build();
if (args.Contains("--migrate") || args.Contains("--admin"))
{
    using IServiceScope scope = app.Services.CreateScope();
    IServiceProvider services = scope.ServiceProvider;
    if (args.Contains("--migrate"))
    {
        await services.GetRequiredService<GameDb>()
            .Database.MigrateAsync();
    }
    else
    {
        await services.GetRequiredService<ProfileService>()
            .PromoteAsync(args.Last());
    }
    return;
}
app.UseExceptionHandler(error => error.Run(async context =>
{
    context.Response.StatusCode = 500;
    context.Response.ContentType = "text/plain; charset=utf-8";
    await context.Response.WriteAsync(
        "Не удалось выполнить действие. Проверьте подключение к базе.");
}));
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = file =>
        file.Context.Response.Headers.CacheControl = "public,max-age=86400"
});
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("admin",
    "{area:exists}/{controller=Catalog}/{action=Index}/{id?}");
app.MapDefaultControllerRoute();
app.Run();

