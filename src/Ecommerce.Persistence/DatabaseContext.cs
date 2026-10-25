using Microsoft.EntityFrameworkCore;
using Ecommerce.Domain.Entities;
using Ecommerce.Domain.Entities.Authorization;
using Ecommerce.Domain.Entities.Carts;
using Ecommerce.Domain.Entities.Product;
using Ecommerce.Domain.Entities.Transactions;
using Ecommerce.Domain.Entities.User;

namespace Ecommerce.Persistence;

internal class DatabaseContext : DbContext
{
    public DatabaseContext(DbContextOptions<DatabaseContext> options) : base(options)
    {
    }

    public DbSet<Users> Users => Set<Users>();
    public DbSet<MembershipTiers> MembershipTiers => Set<MembershipTiers>();
    public DbSet<UserMemberships> UserMemberships => Set<UserMemberships>();
    public DbSet<OAuthAccounts> OAuthAccounts => Set<OAuthAccounts>();
    public DbSet<EmailVerificationTokens> EmailVerificationTokens => Set<EmailVerificationTokens>();
    public DbSet<Addresses> Addresses => Set<Addresses>();
    public DbSet<Categories> Categories => Set<Categories>();
    public DbSet<Products> Products => Set<Products>();
    public DbSet<ProductImages> ProductImages => Set<ProductImages>();
    public DbSet<CartItems> CartItems => Set<CartItems>();
    public DbSet<Orders> Orders => Set<Orders>();
    public DbSet<OrderItems> OrderItems => Set<OrderItems>();
    public DbSet<Payments> Payments => Set<Payments>();
    public DbSet<MembershipPayments> MembershipPayments => Set<MembershipPayments>();
    public DbSet<RefreshTokens> RefreshTokens => Set<RefreshTokens>();
    public DbSet<TokenBlackLists> TokenBlacklists => Set<TokenBlackLists>();
    public DbSet<ProductReviews> ProductReviews => Set<ProductReviews>();
    public DbSet<Roles> Roles => Set<Roles>();
    public DbSet<UserRoles> UserRoles => Set<UserRoles>();
    public DbSet<AuditLogs> AuditLogs => Set<AuditLogs>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DatabaseContext).Assembly);
        modelBuilder.ConfigureAudit();

        if (!Database.IsNpgsql())
        {
            modelBuilder.Entity<Products>().Ignore(p => p.SearchVector);
        }

        base.OnModelCreating(modelBuilder);
    }
}
