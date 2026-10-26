using Ecommerce.Domain.Entities.User;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Ecommerce.Persistence.Seeders;

// Creates the accounts configured under AdminSeed (ADMIN role) and SellerSeed (SELLER role) when
// the API starts, e.g. for a fresh staging database. Each section needs FullName, Username, Email
// and Password (env: AdminSeed__Email, ...); an empty section is skipped. An existing account with
// the same email only gets the role added: its password is never changed.
internal sealed class AccountSeeder(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<AccountSeeder> logger) : IHostedService
{
    private static readonly (string Section, string Role)[] SeededAccounts =
    [
        ("AdminSeed", "ADMIN"),
        ("SellerSeed", "SELLER"),
    ];

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        foreach (var (section, role) in SeededAccounts)
        {
            await SeedAsync(section, role, cancellationToken);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task SeedAsync(string section, string roleName, CancellationToken cancellationToken)
    {
        var fullName = configuration[$"{section}:FullName"]?.Trim();
        var username = configuration[$"{section}:Username"]?.Trim();
        var email = configuration[$"{section}:Email"]?.Trim().ToLowerInvariant();
        var password = configuration[$"{section}:Password"];

        var values = new[] { fullName, username, email, password };
        if (values.All(string.IsNullOrWhiteSpace))
        {
            logger.LogInformation("{Section} is not configured; no {Role} account is seeded.", section, roleName);
            return;
        }

        // Misconfiguration stops the start-up, so a deployment can't silently run without its accounts
        if (values.Any(string.IsNullOrWhiteSpace))
        {
            throw new InvalidOperationException($"{section}:FullName, Username, Email, and Password must all be configured.");
        }

        if (username!.Length is < 3 or > 15 || password!.Length < 12 || !IsValidEmail(email!))
        {
            throw new InvalidOperationException($"{section} settings are invalid. Use a valid email, a 3-15 character username, and a password of at least 12 characters.");
        }

        using var scope = scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DatabaseContext>();

        var role = await context.Roles.SingleOrDefaultAsync(r => r.Name == roleName, cancellationToken)
            ?? throw new InvalidOperationException($"{roleName} role is not configured. Apply database migrations before starting the API.");

        var existing = await context.Users.IgnoreQueryFilters()
            .Include(user => user.UserRoles)
            .FirstOrDefaultAsync(user => user.Email == email, cancellationToken);

        if (existing is not null)
        {
            if (existing.DeletedAt is not null)
            {
                throw new InvalidOperationException($"The {section} email belongs to a deleted account.");
            }

            if (!existing.UserRoles.Any(userRole => userRole.RoleId == role.Id))
            {
                existing.UserRoles.Add(new UserRoles
                {
                    UserId = existing.Id,
                    RoleId = role.Id,
                    Role = role,
                    AssignedAt = DateTime.UtcNow
                });
                await context.SaveChangesAsync(cancellationToken);
                logger.LogInformation("Added the {Role} role to existing account {Email}.", roleName, email);
            }
            else
            {
                logger.LogInformation("{Role} account {Email} already exists; its password was left unchanged.", roleName, email);
            }
            return;
        }

        var usernameTaken = await context.Users.IgnoreQueryFilters()
            .AnyAsync(user => user.Username == username, cancellationToken);
        if (usernameTaken)
        {
            throw new InvalidOperationException($"The {section} username already belongs to another account.");
        }

        var now = DateTime.UtcNow;
        var account = new Users
        {
            FullName = fullName!,
            Username = username,
            Email = email!,
            Password = BCrypt.Net.BCrypt.HashPassword(password),
            EmailVerified = true,
            EmailVerifiedAt = now,
            CreatedAt = now,
            CreatedBy = "SYSTEM"
        };
        account.UserRoles.Add(new UserRoles
        {
            User = account,
            Role = role,
            RoleId = role.Id,
            AssignedAt = now
        });

        context.Users.Add(account);
        await context.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Created {Role} account {Email}.", roleName, email);
    }

    private static bool IsValidEmail(string email) =>
        System.Net.Mail.MailAddress.TryCreate(email, out var address) && address.Address == email;
}
