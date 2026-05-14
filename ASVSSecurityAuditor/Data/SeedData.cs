using ASVSSecurityAuditor.Models.Entities;
using Microsoft.AspNetCore.Identity;

namespace ASVSSecurityAuditor.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var context = services.GetRequiredService<ApplicationDbContext>();

        string[] roles = ["Admin", "Auditor", "Viewer"];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        const string adminEmail = "admin@asvs-auditor.local";
        if (await userManager.FindByEmailAsync(adminEmail) is null)
        {
            var admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FirstName = "System",
                LastName = "Administrator",
                Organization = "ASVS Auditor",
                JobTitle = "Administrator",
                IsActive = true,
                EmailConfirmed = true
            };
            var result = await userManager.CreateAsync(admin, "Admin@12345!");
            if (result.Succeeded)
                await userManager.AddToRoleAsync(admin, "Admin");
        }

        if (!context.AsvsChapters.Any())
        {
            var chapters = new List<AsvsChapter>
            {
                new() { ChapterNumber = "V1",  Name = "Architecture, Design and Threat Modeling",        DisplayOrder = 1 },
                new() { ChapterNumber = "V2",  Name = "Authentication",                                   DisplayOrder = 2 },
                new() { ChapterNumber = "V3",  Name = "Session Management",                               DisplayOrder = 3 },
                new() { ChapterNumber = "V4",  Name = "Access Control",                                   DisplayOrder = 4 },
                new() { ChapterNumber = "V5",  Name = "Validation, Sanitization and Encoding",            DisplayOrder = 5 },
                new() { ChapterNumber = "V6",  Name = "Stored Cryptography",                              DisplayOrder = 6 },
                new() { ChapterNumber = "V7",  Name = "Error Handling and Logging",                       DisplayOrder = 7 },
                new() { ChapterNumber = "V8",  Name = "Data Protection",                                  DisplayOrder = 8 },
                new() { ChapterNumber = "V9",  Name = "Communication",                                    DisplayOrder = 9 },
                new() { ChapterNumber = "V10", Name = "Malicious Code",                                   DisplayOrder = 10 },
                new() { ChapterNumber = "V11", Name = "Business Logic",                                   DisplayOrder = 11 },
                new() { ChapterNumber = "V12", Name = "Files and Resources",                              DisplayOrder = 12 },
                new() { ChapterNumber = "V13", Name = "API and Web Service",                              DisplayOrder = 13 },
                new() { ChapterNumber = "V14", Name = "Configuration",                                    DisplayOrder = 14 },
            };
            context.AsvsChapters.AddRange(chapters);
            await context.SaveChangesAsync();
        }
    }
}
