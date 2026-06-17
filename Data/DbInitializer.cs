using CodeRoom.Core.Entities;
using Microsoft.AspNetCore.Identity;

namespace CodeRoom.Data
{
    public class DbInitializer
    {
        public static async Task SeedAsync(
     UserManager<AppUser> userManager,
     RoleManager<IdentityRole> roleManager)
        {
            if (!await roleManager.RoleExistsAsync("Admin"))
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole("Admin"));
                if (!roleResult.Succeeded)
                {
                    Console.WriteLine("Role creation failed:");
                    foreach (var error in roleResult.Errors)
                        Console.WriteLine(error.Description);
                    return;
                }
            }

            var adminUser = await userManager.FindByEmailAsync("admin@coderoom.com");

            if (adminUser == null)
            {
                adminUser = new AppUser
                {
                    Name = "System",
                    Surname = "Admin",
                    UserName = "admin",
                    Email = "admin@coderoom.com"
                };

                var userResult = await userManager.CreateAsync(adminUser, "Admin123!");
                if (!userResult.Succeeded)
                {
                    Console.WriteLine("User creation failed:");
                    foreach (var error in userResult.Errors)
                        Console.WriteLine(error.Description);
                    return;
                }
            }

            if (!await userManager.IsInRoleAsync(adminUser, "Admin"))
            {
                var roleAssignResult = await userManager.AddToRoleAsync(adminUser, "Admin");
                if (!roleAssignResult.Succeeded)
                {
                    Console.WriteLine("Role assignment failed:");
                    foreach (var error in roleAssignResult.Errors)
                        Console.WriteLine(error.Description);
                }
            }
        }

    }
}
