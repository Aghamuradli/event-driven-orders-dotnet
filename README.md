# Event-Driven Orders (.NET · MassTransit · RabbitMQ)

![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?style=flat-square&logo=dotnet&logoColor=white)
![MassTransit](https://img.shields.io/badge/MassTransit-Saga-orange?style=flat-square)
![RabbitMQ](https://img.shields.io/badge/RabbitMQ-message%20broker-FF6600?style=flat-square&logo=rabbitmq&logoColor=white)
![License](https://img.shields.io/badge/License-MIT-green?style=flat-square)

An event-driven order-processing system built with **MassTransit + RabbitMQ**,
coordinated by a **persistent saga (state machine)** with **compensation**,
a **transactional outbox**, and **idempotent consumers**.

## Architecture

```
                 ┌──────────────┐   POST /orders
        client ─►│  Order.Api    │   (REST + Swagger)
                 │  + Saga       │
                 └──────┬────────┘
                  publish (outbox)
                        ▼
            ┌───────────────────────┐   RabbitMQ
            │     Message Broker     │◄─────────────────┐
            └──┬─────────┬─────────┬─┘                  │
               ▼         ▼         ▼                     │
          Inventory   Payment   Notification ────────────┘
          (reserve/   (charge)  (confirm/cancel)
           release)
```

### Saga flow (orchestration)

```
OrderSubmitted ─► [AwaitingStock] ─StockReserved─► [AwaitingPayment] ─PaymentCompleted─► (Completed)
                       │                                  │
                  StockRejected                      PaymentFailed
                       │                                  │ compensation: ReleaseStock
                       └──────────────► (Cancelled) ◄─────┘
```

## What it demonstrates

- **MassTransit saga / state machine** — orchestrates a multi-step workflow across services
- **Compensation** — failed payment releases the reserved stock (no stuck state)
- **Transactional Outbox + Inbox** — publishing and DB commit are atomic; consumers are idempotent
- **RabbitMQ** as the message broker (publish/subscribe + command routing)
- **Persistent saga state** in PostgreSQL (survives restarts, optimistic concurrency)
- **Service isolation** — each service is its own process, communicating only via messages
- **Docker Compose** — the whole system (broker + db + 4 services) with one command

## Projects

| Project | Role |
|---|---|
| `BuildingBlocks/Contracts` | Shared message contracts (events & commands) |
| `Services/Order/Order.Api` | REST API + **saga** + outbox (owns its Postgres DB) |
| `Services/Inventory/Inventory.Worker` | Reserves / releases stock |
| `Services/Payment/Payment.Worker` | Charges payment (simulated) |
| `Services/Notification/Notification.Worker` | Sends confirmation / cancellation |

> The Order service owns persistent state (saga + outbox in Postgres). The downstream
> workers are kept lightweight for the demo; in production each would own its own store.

## Run it

```bash
docker compose up --build
```
- RabbitMQ UI: http://localhost:15672  (guest / guest)
- Order API + Swagger: http://localhost:8080/swagger

## Try the three paths

```bash
# 1) Happy path → Completed
curl -X POST http://localhost:8080/orders -H "Content-Type: application/json" \
  -d '{"customerEmail":"a@b.com","sku":"SKU-1","quantity":1,"amount":500}'

# 2) Out of stock (SKU-3 has 0) → Cancelled (rejected)
curl -X POST http://localhost:8080/orders -H "Content-Type: application/json" \
  -d '{"customerEmail":"a@b.com","sku":"SKU-3","quantity":1,"amount":500}'

# 3) Payment declined (amount > 1000) → stock reserved, then compensated → Cancelled
curl -X POST http://localhost:8080/orders -H "Content-Type: application/json" \
  -d '{"customerEmail":"a@b.com","sku":"SKU-1","quantity":1,"amount":5000}'

# check status (use the returned orderId)
curl http://localhost:8080/orders/<orderId>
```

Watch the saga move through states and the workers react in the container logs
(`docker compose logs -f`).

## Tech stack

.NET 8 · MassTransit · RabbitMQ · PostgreSQL · EF Core · Docker Compose · Serilog · Swagger

## License

MIT
