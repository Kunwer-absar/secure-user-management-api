using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SecureUserManagement.Application.Abstractions;
using SecureUserManagement.Domain.Entities;
using SecureUserManagement.Domain.Enums;

namespace SecureUserManagement.Infrastructure.Persistence;

public sealed class DatabaseInitializer(
    ApplicationDbContext db,
    IPasswordHasher passwords,
    IConfiguration config
)
{
    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await db.Database.MigrateAsync(ct);
        foreach (var name in Enum.GetValues<RoleName>())
            if (!await db.Roles.AnyAsync(x => x.Name == name, ct))
                db.Roles.Add(new Role { Name = name });
        await db.SaveChangesAsync(ct);
        if (!config.GetValue<bool>("DemoAccounts:Enabled"))
            return;
        var pwd =
            config["DEMO_ACCOUNT_PASSWORD"]
            ?? Environment.GetEnvironmentVariable("DEMO_ACCOUNT_PASSWORD");
        if (string.IsNullOrWhiteSpace(pwd))
            throw new InvalidOperationException(
                "DEMO_ACCOUNT_PASSWORD must be supplied when DemoAccounts:Enabled=true."
            );
        var demos = new[]
        {
            ("admin@example.test", RoleName.Administrator, "Demo", "Admin"),
            ("developer@example.test", RoleName.Developer, "Demo", "Developer"),
            ("reviewer@example.test", RoleName.DataReviewer, "Demo", "Reviewer"),
            ("viewer@example.test", RoleName.Viewer, "Demo", "Viewer"),
        };
        foreach (var d in demos)
        {
            if (await db.Users.AnyAsync(x => x.Email == d.Item1, ct))
                continue;
            var role = await db.Roles.SingleAsync(x => x.Name == d.Item2, ct);
            db.Users.Add(
                new User
                {
                    Email = d.Item1,
                    PasswordHash = passwords.Hash(pwd),
                    FirstName = d.Item3,
                    LastName = d.Item4,
                    UserRoles = new List<UserRole> { new() { Role = role } },
                }
            );
        }
        await db.SaveChangesAsync(ct);
    }
}
