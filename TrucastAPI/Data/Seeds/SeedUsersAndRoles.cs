using Microsoft.EntityFrameworkCore;

namespace TrueCastMobileAPI.Data.Seeds
{
    public class SeedUsersAndRoles
    {
            public static async Task SeedAsync(IServiceProvider serviceProvider)
            {
                using var scope = serviceProvider.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<TruCastContext>();

                await SeedRoles(db);
                await SeedLoginDetails(db);
                await SeedAdminUser(db);
        }

        private static async Task SeedRoles(TruCastContext db)
            {
                if (!await db.UserRoles.AnyAsync(x=>x.Role=="StreamKastUser"))
                {
                  db.UserRoles.Add(new UserRole
                    {
                        Role = "StreamKastUser",
                        CreatedOn = DateTime.UtcNow
                    });

                    await db.SaveChangesAsync();
                }
            }
        private static async Task SeedLoginDetails(TruCastContext db)
        {
            if (!await db.LoginDetails.AnyAsync(x => x.UserEmail == "streamkastuser@gmail.com"))
            { 
                db.LoginDetails.Add(new LoginDetail
                {   UserId="User@StreamKastUser",
                    UserEmail = "streamkastuser@gmail.com",
                    Password = "StreamKastUser@123",
                    UserRole = await db.UserRoles.Where(x => x.Role == "StreamKastUser").Select(x => x.Id).FirstOrDefaultAsync()
                });
                await db.SaveChangesAsync();
            }
        }
        private static async Task SeedAdminUser(TruCastContext db)
        {
            if (!await db.UserDetails.AnyAsync(u => u.UserEmail == "streamkastuser@gmail.com"))
            {
                db.UserDetails.Add(new UserDetail
                {
                    UserId = await db.LoginDetails.Where(x => x.UserEmail == "streamkastuser@gmail.com").Select(x => x.UserId).FirstOrDefaultAsync(),
                    FirstName = "StreamKast User",
                    UserEmail = "streamkastuser@gmail.com",
                    UserRole = await db.UserRoles.Where(x => x.Role == "StreamKastUser").Select(x => x.Id).FirstOrDefaultAsync(),
                    CreatedOn = DateTime.UtcNow,
                    IsActive = true
                });

                await db.SaveChangesAsync();
            }
        }

    }
}
