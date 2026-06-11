using Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Order.Api.Persistence;
using Order.Api.Sagas;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) => cfg.ReadFrom.Configuration(ctx.Configuration).WriteTo.Console());

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var postgres = builder.Configuration.GetConnectionString("Postgres")
    ?? "Host=localhost;Database=orders;Username=postgres;Password=postgres";

builder.Services.AddDbContext<OrderStateDbContext>(o => o.UseNpgsql(postgres));

builder.Services.AddMassTransit(x =>
{
    // The order saga, persisted to Postgres with optimistic concurrency.
    x.AddSagaStateMachine<OrderStateMachine, OrderState>()
        .EntityFrameworkRepository(r =>
        {
            r.ConcurrencyMode = ConcurrencyMode.Optimistic;
            r.ExistingDbContext<OrderStateDbContext>();
            r.UsePostgres();
        });

    // Transactional outbox + inbox (atomic publish, idempotent delivery).
    x.AddEntityFrameworkOutbox<OrderStateDbContext>(o =>
    {
        o.UsePostgres();
        o.UseBusOutbox();
    });

    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host(
            builder.Configuration["RabbitMq:Host"] ?? "localhost", "/",
            h =>
            {
                h.Username(builder.Configuration["RabbitMq:Username"] ?? "guest");
                h.Password(builder.Configuration["RabbitMq:Password"] ?? "guest");
            });

        cfg.ConfigureEndpoints(context);
    });
});

var app = builder.Build();

// Apply migrations on startup (demo convenience).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrderStateDbContext>();
    await db.Database.MigrateAsync();
}

app.UseSwagger();
app.UseSwaggerUI();

// Place an order — starts the saga via an outbox-published event.
app.MapPost("/orders", async (CreateOrderRequest req, OrderStateDbContext db, IPublishEndpoint publish) =>
{
    var orderId = Guid.NewGuid();
    await publish.Publish(new OrderSubmitted(orderId, req.CustomerEmail, req.Sku, req.Quantity, req.Amount));
    await db.SaveChangesAsync(); // flushes the bus outbox
    return Results.Accepted($"/orders/{orderId}", new { orderId });
});

// Read order/saga status.
app.MapGet("/orders/{id:guid}", async (Guid id, OrderStateDbContext db) =>
{
    var s = await db.Set<OrderState>().FindAsync(id);
    return s is null
        ? Results.NotFound()
        : Results.Ok(new
        {
            orderId = s.CorrelationId,
            status = s.CurrentState,
            s.CustomerEmail,
            s.Sku,
            s.Quantity,
            s.Amount,
            s.Reason,
            s.SubmittedAt,
            s.CompletedAt
        });
});

app.MapGet("/health", () => Results.Ok("Healthy"));

app.Run();

public record CreateOrderRequest(string CustomerEmail, string Sku, int Quantity, decimal Amount);
