using MassTransit;
using MassTransit.EntityFrameworkCoreIntegration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Order.Api.Sagas;

namespace Order.Api.Persistence;

/// <summary>
/// Holds the saga state plus MassTransit's transactional outbox/inbox tables
/// (so publishing a message and committing DB state happen atomically, and
/// consumers are idempotent).
/// </summary>
public class OrderStateDbContext : SagaDbContext
{
    public OrderStateDbContext(DbContextOptions<OrderStateDbContext> options) : base(options) { }

    protected override IEnumerable<ISagaClassMap> Configurations
    {
        get { yield return new OrderStateMap(); }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.AddInboxStateEntity();
        modelBuilder.AddOutboxMessageEntity();
        modelBuilder.AddOutboxStateEntity();
    }
}

public class OrderStateMap : SagaClassMap<OrderState>
{
    protected override void Configure(EntityTypeBuilder<OrderState> entity, ModelBuilder model)
    {
        entity.Property(x => x.CurrentState).HasMaxLength(64);
        entity.Property(x => x.CustomerEmail).HasMaxLength(256);
        entity.Property(x => x.Sku).HasMaxLength(64);
        entity.Property(x => x.Reason).HasMaxLength(512);

        // Optimistic concurrency for the saga via Postgres' system xmin column.
        entity.Property<uint>("xmin").HasColumnName("xmin").IsRowVersion();
    }
}
