using Ecommerce.Domain.Entities.User;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Ecommerce.Persistence.Seeders;

internal sealed class AdminAccountSeeder(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<AdminAccountSeeder> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var fullName = configuration["AdminSeed:FullName"]?.Trim();
        var username = configuration["AdminSeed:Username"]?.Trim();
        var email = configuration["AdminSeed:Email"]?.Trim().ToLowerInvariant();
        var password = configuration["AdminSeed:Password"];

        var values = new[] { fullName, username, email, password };
        if (values.All(string.IsNullOrWhiteSpace))
        {
            logger.LogInformation("Admin account seeding is disabled; AdminSeed settings are not configured.");
            return;
        }

        if (values.Any(string.IsNullOrWhiteSpace))
        {
            throw new InvalidOperationException("AdminSeed:FullName, Username, Email, and Password must all be configured.");
        }

        if (username!.Length is < 3 or > 15 || password!.Length < 12 || !IsValidEmail(email!))
        {
            throw new InvalidOperationException("AdminSeed settings are invalid. Use a valid email, a 3-15 character username, and a password of at least 12 characters.");
        }

        using var scope = scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
        var emailCollision = await context.Users.IgnoreQueryFilters()
            .Include(user => user.UserRoles)
            .ThenInclude(userRole => userRole.Role)
            .FirstOrDefaultAsync(user => user.Email == email, cancellationToken);

        var adminRole = await context.Roles.SingleOrDefaultAsync(role => role.Name == "ADMIN", cancellationToken)
            ?? throw new InvalidOperationException("Admin role is not configured. Apply database migrations before starting the API.");

        if (emailCollision is not null)
        {
            if (emailCollision.DeletedAt is not null)
            {
                throw new InvalidOperationException("The configured admin email belongs to a deleted account.");
            }

            if (!emailCollision.UserRoles.Any(userRole => userRole.RoleId == adminRole.Id))
            {
                emailCollision.UserRoles.Add(new UserRoles
                {
                    UserId = emailCollision.Id,
                    RoleId = adminRole.Id,
                    Role = adminRole,
                    AssignedAt = DateTime.UtcNow
                });
                await context.SaveChangesAsync(cancellationToken);
            }

            logger.LogInformation("Configured admin account {Email} already exists; its password was left unchanged.", email);
            return;
        }

        var usernameCollision = await context.Users.IgnoreQueryFilters()
            .AnyAsync(user => user.Username == username, cancellationToken);
        if (usernameCollision)
        {
            throw new InvalidOperationException("The configured admin username already belongs to another account.");
        }

        var now = DateTime.UtcNow;
        var admin = new Users
        {
            FullName = fullName!,
            Username = username!,
            Email = email!,
            Password = BCrypt.Net.BCrypt.HashPassword(password),
            EmailVerified = true,
            EmailVerifiedAt = now,
            CreatedAt = now,
            CreatedBy = "SYSTEM"
        };
        admin.UserRoles.Add(new UserRoles
        {
            User = admin,
            Role = adminRole,
            RoleId = adminRole.Id,
            AssignedAt = now
        });

        context.Users.Add(admin);
        await context.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Created configured admin account {Email}.", email);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private static bool IsValidEmail(string email) =>
        System.Net.Mail.MailAddress.TryCreate(email, out var address) && address.Address == email;
}
