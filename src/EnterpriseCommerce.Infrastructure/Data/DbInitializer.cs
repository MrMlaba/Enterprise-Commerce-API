using EnterpriseCommerce.Domain.Constants;
using EnterpriseCommerce.Infrastructure.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EnterpriseCommerce.Infrastructure.Data;

/// <summary>
/// Seeds roles and a minimal set of development accounts so the API is usable immediately after
/// migrations run. Only ever invoked in Development (see Program.cs) — these are well-known
/// credentials and must never exist in a real deployment. See README for the documented values.
/// </summary>
public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<ApplicationRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DbInitializer));

        foreach (var roleName in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new ApplicationRole(roleName));
                logger.LogInformation("Seeded role {Role}", roleName);
            }
        }

        await EnsureUserAsync(userManager, logger, "admin@enterprisecommerce.dev", "Admin123!", "Alex", "Admin", Roles.Admin);
        await EnsureUserAsync(userManager, logger, "manager@enterprisecommerce.dev", "Manager123!", "Morgan", "Manager", Roles.Manager);
        await EnsureUserAsync(userManager, logger, "customer@enterprisecommerce.dev", "Customer123!", "Casey", "Customer", Roles.Customer);
    }

    private static async Task EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        ILogger logger,
        string email,
        string password,
        string firstName,
        string lastName,
        string role)
    {
        if (await userManager.FindByEmailAsync(email) is not null)
            return;

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = firstName,
            LastName = lastName
        };

        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            logger.LogWarning(
                "Failed to seed user {Email}: {Errors}", email, string.Join(" ", result.Errors.Select(e => e.Description)));
            return;
        }

        await userManager.AddToRoleAsync(user, role);
        logger.LogInformation("Seeded {Role} user {Email}", role, email);
    }
}
