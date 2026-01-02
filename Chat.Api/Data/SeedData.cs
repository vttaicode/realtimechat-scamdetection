using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;

public static class SeedData
{
    public static async Task EnsureSeededAsync(IServiceProvider sp, IConfiguration config)
    {
        using var scope = sp.CreateScope();

        var roleMgr = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userMgr = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        var roles = new[] { "Admin", "User" };
        foreach (var r in roles)
            if (!await roleMgr.RoleExistsAsync(r))
                await roleMgr.CreateAsync(new IdentityRole(r));

        var adminEmail = config["AdminSeed:Email"]!;
        var admin = await userMgr.FindByEmailAsync(adminEmail);
        if (admin == null)
        {
            admin = new AppUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                DisplayName = config["AdminSeed:DisplayName"] ?? "Admin"
            };

            var ok = await userMgr.CreateAsync(admin, config["AdminSeed:Password"]!);
            if (ok.Succeeded)
                await userMgr.AddToRoleAsync(admin, "Admin");
        }
        else
        {
            var isAdmin = await userMgr.IsInRoleAsync(admin, "Admin");
            if (!isAdmin)
                await userMgr.AddToRoleAsync(admin, "Admin");
        }
    }
}
