
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.EntityFrameworkCore;
using TaskManager.data;
using TaskManager.Helpers;
using Microsoft.AspNetCore.Identity;
using TaskManager.Models;
using Microsoft.AspNetCore.Identity.UI.Services;

var builder = WebApplication.CreateBuilder(args);


// Configuration des services
builder.Services.AddControllersWithViews()
    .AddRazorOptions(options =>
    {
        // On garde UN SEUL chemin par défaut pour les Areas (obligatoire)
        options.AreaViewLocationFormats.Clear();
        options.AreaViewLocationFormats.Add("/Views/{2}/{1}/{0}.cshtml"); // Minimal pour satisfaire ASP.NET Core
        
        // Configuration principale pour vos vues
        options.ViewLocationFormats.Clear();
        options.ViewLocationFormats.Add("/Views/Admin/{1}/{0}.cshtml");
        options.ViewLocationFormats.Add("/Views/Membre/{1}/{0}.cshtml");
        options.ViewLocationFormats.Add("/Views/Shared/{0}.cshtml");
        options.ViewLocationFormats.Add("/Views/{1}/{0}.cshtml"); // Pour les contrôleurs racines
    });

// Configuration de la base de données
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySql(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        new MySqlServerVersion(new Version(8, 0, 33))
    ));
builder.Services.AddHttpClient();
// Configuration de l'identité et autres services...
builder.Services.AddIdentity<User, IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Admin", policy => policy.RequireRole("Admin"));
    options.AddPolicy("Member", policy => policy.RequireRole("Member"));
});
builder.Services.AddTransient<IEmailSender, EmailSender>();
var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var seeder = new DatabaseSeeder(
        services.GetRequiredService<UserManager<User>>(),
        services.GetRequiredService<RoleManager<IdentityRole>>());

    await seeder.SeedRolesAndUsersAsync(); // << Appel du seed ici
}


// Middleware pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
app.UseDeveloperExceptionPage(); // En tête pour voir les erreurs
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
// Ajouter pour éviter la mise en cache
app.Use(async (context, next) => 
{
    context.Response.Headers.Append("Cache-Control", "no-cache, no-store");
    await next();
});
// Dans Program.cs ou Startup.cs
app.Use(async (context, next) =>
{
    context.Request.EnableBuffering();
    await next();
});

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Workspace}/{action=Index}/{id?}");


app.MapControllerRoute(
    name: "chatbot",
    pattern: "ChatBot/{action=Index}/{id?}",
    defaults: new { controller = "ChatBot" });

app.MapControllerRoute(
    name: "team",
    pattern: "Team/{action=Index}/{id?}",
    defaults: new { controller = "Team" });


app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");


app.Run();