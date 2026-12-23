using GroundsForSupport.Server.Payments;
using GroundsForSupport.Server.Users;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GroundsForSupport.Server.Data;

internal sealed class Context(
  IOptions<ContextOptions> ctxOptions,
  DbContextOptions<Context> options
) : DbContext(options)
{
  private const string DataSourceKey = "Data Source=";
  private readonly ContextOptions _ctxOptions = ctxOptions.Value;

  public DbSet<Payment> Payments => Set<Payment>();
  public DbSet<User> Users => Set<User>();

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    modelBuilder.Entity<User>()
      .HasIndex(static u => u.GitHubId)
      .IsUnique();

    modelBuilder.Entity<Payment>()
      .HasOne(static p => p.User)
      .WithMany()
      .HasForeignKey(static p => p.UserId)
      .OnDelete(DeleteBehavior.SetNull);
  }

  protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
  {
    var dbPath = _ctxOptions.GetFullyQualifiedDatabasePath();
    var dbDirectory = Path.GetDirectoryName(dbPath) ?? throw new InvalidOperationException("Database directory path could not be determined.");

    if (Directory.Exists(dbDirectory) is false)
    {
      Directory.CreateDirectory(dbDirectory);
    }

    var connectionString = $"{DataSourceKey}{dbPath}";

    optionsBuilder.UseSqlite(connectionString);
  }
}