using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore.ValueGeneration;
using OrderAPI.Entity;

namespace OrderAPI.DataContextDb;

public class OrderDbContext : DbContext
{
    public OrderDbContext(DbContextOptions<OrderDbContext> options) : base(options)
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
    public DbSet<Order> Orders => Set<Order>();

    //public async Task InitializeDatabaseAsync(CancellationToken token = default)
    //{
    //    var creator = Database.GetService<IRelationalDatabaseCreator>();
    //    if (!await creator.ExistsAsync(token))
    //        await creator.CreateAsync(token);

    //    var exists = await Database.SqlQueryRaw<int>(
    //        "SELECT COUNT(*) AS [Value] FROM sys.tables WHERE object_id = OBJECT_ID(N'dbo.Orders', N'U')")
    //        .SingleAsync(token);
    //    if (exists == 0)
    //        await creator.CreateTablesAsync(token);
    //}

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("Orders", "dbo");
            entity.HasKey(x => x.OrderId);
            entity.Property(x => x.OrderId).ValueGeneratedOnAdd().HasValueGenerator<SequentialGuidValueGenerator>();
            entity.Property(x => x.CustomerName).HasMaxLength(50).IsRequired();
            entity.Property(x => x.CustomerEmail).HasMaxLength(50);
            entity.Property(x => x.Message).HasMaxLength(100);
            entity.Property(x => x.TotalAmount).HasPrecision(18, 2).IsRequired();
            entity.Property(x => x.CreateDate).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()").IsRequired();
            entity.HasIndex(x => new { x.CustomerEmail, x.CreateDate })
                .IsDescending(false, true).HasDatabaseName("IX_Orders_Email_CreateDate");
        });
    }
}