using System;
using System.Linq;
using System.Threading.Tasks;
using HTruyen.Domain.Entities;
using HTruyen.Application.Helpers;

namespace HTruyen.Infrastructure.Persistence
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(HTruyenDbContext context)
        {
            context.Database.EnsureCreated(); // Ensure DB is created

            // 1. Seed Roles
            var roles = new[] { "Admin", "Moderator", "User" };
            foreach (var roleName in roles)
            {
                if (!context.Roles.Any(r => r.Name == roleName))
                {
                    context.Roles.Add(new Role { Name = roleName });
                }
            }
            await context.SaveChangesAsync();

            // 2. Seed default Admin User if not exists
            var adminUsername = "admin";
            if (!context.Users.Any(u => u.Username == adminUsername))
            {
                var adminRole = context.Roles.FirstOrDefault(r => r.Name == "Admin");
                if (adminRole != null)
                {
                    var adminUser = new User
                    {
                        Username = adminUsername,
                        Email = "admin@htruyen.com",
                        PasswordHash = SecurityHelper.HashPassword("admin123"), // Default password
                        AvatarUrl = "https://api.dicebear.com/7.x/bottts/svg?seed=admin",
                        CreatedAt = DateTime.UtcNow
                    };

                    context.Users.Add(adminUser);
                    await context.SaveChangesAsync();

                    var userRoleLink = new UserRole
                    {
                        UserId = adminUser.Id,
                        RoleId = adminRole.Id
                    };
                    context.UserRoles.Add(userRoleLink);
                    await context.SaveChangesAsync();
                }
            }
        }
    }
}
