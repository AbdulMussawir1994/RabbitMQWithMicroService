using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using PaymentBackgroundService.Entity;

namespace PaymentBackgroundService.DataContextDb;

public class PaymentDbContext : DbContext
{
    public PaymentDbContext(DbContextOptions<PaymentDbContext> options) : base(options)
    {
        try
        {
            var databaseCreator = Database.GetService<IDatabaseCreator>() as RelationalDatabaseCreator;

            if (databaseCreator is not null)
            {
                if (!databaseCreator.CanConnect())
                {
                    databaseCreator.Create();
                }

                if (!databaseCreator.HasTables())
                {
                    databaseCreator.CreateTables();
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Some thing issue in database creating", ex.Message);
        }
    }

    public DbSet<Payment> Payments => Set<Payment>();

    //public async Task InitializeDatabaseAsync(CancellationToken token = default)
    //{
    //    var creator = Database.GetService<IRelationalDatabaseCreator>();
    //    if (!await creator.ExistsAsync(token))
    //        await creator.CreateAsync(token);

    //    // Both services share this database: another table does not mean this one exists.
    //    var exists = await Database.SqlQueryRaw<int>(
    //        "SELECT COUNT(*) AS [Value] FROM sys.tables WHERE object_id = OBJECT_ID(N'dbo.Payment', N'U')")
    //        .SingleAsync(token);
    //    if (exists == 0)
    //        await creator.CreateTablesAsync(token);
    //}

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<Payment>(entity =>
        {
            entity.ToTable("Payment", "dbo");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).UseIdentityColumn();
            entity.Property(x => x.OrderId).ValueGeneratedNever().IsRequired();
            entity.HasIndex(x => x.OrderId).IsUnique().HasDatabaseName("IX_Payment_OrderId");
            entity.Property(x => x.TotalAmount).HasPrecision(18, 2).IsRequired();
            entity.Property(x => x.CreateDate).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()").IsRequired();
            entity.Property(x => x.EmailSent).HasDefaultValue(false).IsRequired();
        });
    }
}