using ASVSSecurityAuditor.Data;
using ASVSSecurityAuditor.Middleware;
using ASVSSecurityAuditor.Models.Entities;
using ASVSSecurityAuditor.Repositories;
using ASVSSecurityAuditor.Repositories.Interfaces;
using ASVSSecurityAuditor.Services;
using ASVSSecurityAuditor.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .WriteTo.File("logs/asvs-auditor-.log", rollingInterval: RollingInterval.Day)
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog();

    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? "Data Source=asvs-auditor.db";

    builder.Services.AddDbContext<ApplicationDbContext>(options =>
    {
        if (connectionString.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase)
            || connectionString.EndsWith(".db", StringComparison.OrdinalIgnoreCase))
            options.UseSqlite(connectionString);
        else
            options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure(3));
    });

    builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireUppercase = true;
        options.Password.RequireDigit = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

    builder.Services.ConfigureApplicationCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

    builder.Services.AddScoped<IAsvsRepository, AsvsRepository>();
    builder.Services.AddScoped<IAssessmentRepository, AssessmentRepository>();
    builder.Services.AddScoped<IAsvsImportService, AsvsImportService>();
    builder.Services.AddScoped<IAssessmentService, AssessmentService>();
    builder.Services.AddScoped<IAuditService, AuditService>();
    builder.Services.AddScoped<IAiAssistantService, AiAssistantService>();
    builder.Services.AddScoped<IPdfExportService, PdfExportService>();

    builder.Services.AddHttpClient();
    builder.Services.AddControllersWithViews();
    builder.Services.AddRouting(o => o.LowercaseUrls = true);
    builder.Services.AddAntiforgery(options => options.HeaderName = "X-CSRF-TOKEN");

    var app = builder.Build();

    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Home/Error");
        app.UseHsts();
    }
    else
    {
        app.UseDeveloperExceptionPage();
    }

    app.UseHttpsRedirection();
    app.UseStaticFiles();
    app.UseRouting();
    app.UseAuthentication();
    app.UseAuthorization();
    app.UseMiddleware<AuditMiddleware>();

    app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Dashboard}/{action=Index}/{id?}");

    using (var scope = app.Services.CreateScope())
    {
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        context.Database.Migrate();
        await SeedData.InitializeAsync(scope.ServiceProvider);
    }

    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application startup failed");
    throw;
}
finally
{
    Log.CloseAndFlush();
}
