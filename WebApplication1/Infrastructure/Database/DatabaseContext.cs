using Microsoft.EntityFrameworkCore;
using WebApplication1.Domain.Entities;
using WebApplication1.Domain.Entities.Authorization;
using WebApplication1.Domain.Entities.Carts;
using WebApplication1.Domain.Entities.Product;
using WebApplication1.Domain.Entities.Transactions;
using WebApplication1.Domain.Entities.User;

namespace WebApplication1.Infrastructure.Persistances
{
    public class DatabaseContext : DbContext
    {
        public DatabaseContext(DbContextOptions<DatabaseContext> options) : base(options)
        {
        }

        public DbSet<Users> Users => Set<Users>();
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
        public DbSet<RefreshTokens> RefreshTokens => Set<RefreshTokens>();
        public DbSet<TokenBlackLists> TokenBlacklists => Set<TokenBlackLists>();
        public DbSet<ProductReviews> ProductReviews => Set<ProductReviews>();
        public DbSet<Roles> Roles => Set<Roles>();
        public DbSet<UserRoles> UserRoles => Set<UserRoles>();

        public DbSet<AuditLogs> AuditLogs => Set<AuditLogs>();

        //Initialize configuration every entity
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(DatabaseContext).Assembly);
            modelBuilder.ConfigureAudit();
            base.OnModelCreating(modelBuilder);
        }
    }
}
