# JorgeCostaMacia.Bus

**Transport-agnostic messaging contracts** — the root of the `JorgeCostaMacia.Bus.*` family: messages, read-only message contexts (composable envelope facets) and point-to-point / pub-sub buses. No transport, no framework — the Kafka and RabbitMQ implementations live in their own repositories, [bus-kafka-dotnet](https://github.com/JorgeCostaMacia/bus-kafka-dotnet) and [bus-rabbitmq-dotnet](https://github.com/JorgeCostaMacia/bus-rabbitmq-dotnet), and release on their own.

[![NuGet](https://img.shields.io/nuget/v/JorgeCostaMacia.Bus.svg)](https://www.nuget.org/packages/JorgeCostaMacia.Bus/)
[![Downloads](https://img.shields.io/nuget/dt/JorgeCostaMacia.Bus.svg)](https://www.nuget.org/packages/JorgeCostaMacia.Bus/)
[![Build](https://github.com/JorgeCostaMacia/bus-dotnet/actions/workflows/release.yml/badge.svg?branch=main)](https://github.com/JorgeCostaMacia/bus-dotnet/actions/workflows/release.yml)
[![License](https://img.shields.io/github/license/JorgeCostaMacia/bus-dotnet.svg)](https://github.com/JorgeCostaMacia/bus-dotnet/blob/main/LICENSE.txt)

---

## Install

```bash
dotnet add package JorgeCostaMacia.Bus
```

## Contracts

| Type | For |
| --- | --- |
| `IMessage` | root marker for anything on the bus |
| `ITracedMessage` | + `AggregateId` / `AggregateCorrelationId` / `AggregateOccurredAt` |
| `IFilteredMessage` | + `AggregateConsumers` (consumer-side filtering) |
| `IContext` | marker for the read-only envelope a handler receives around a delivered message |
| `ITransport` | marker for the transport a message arrived on (a Kafka/RabbitMQ transport object; one of the two real objects of a delivery, alongside the message) |
| context facets (each carries only what it needs) | `IMessageContext<T>` (the message, covariant) · `ITransportContext<TTransport>` (the transport, covariant) · `ITracedContext` (messaging trace: id/type/addresses) · `IAggregateTracedContext` (domain trace) · `IAggregateFilteredContext` (the consumers it targets) · `IConversationContext` · `IResilientContext` · `IHostContext` (the host that produced it; on a parked failure, the consumer that failed) · `IErrorContext<TError>` (the live failure that broke the delivery, never serialized) — a concrete context (command/event) composes the ones it exposes |
| `IBus` | marker for a concrete bus — the single entry point a service resolves; the sender/publisher contracts below define it, they are not resolvable ports |
| `ISenderBus<TMessage>` / `ISenderBatchBus<TMessage>` | `Send` point-to-point — one message, or a batch |
| `IPublisherBus<TMessage>` / `IPublisherBatchBus<TMessage>` | `Publish` pub/sub — one message, or a batch |
| `IHandler<TMessage, TContext>` | handle a delivered message (`TContext : IContext`) |
| `ErrorInfo` / `IErrorMessage` | the failure a transport parks with a failed delivery — the exception chain modeled (type, message, source, stack trace, attached data, inner; 32 inner errors, then the rest as text), so any parked failure reads the same and always serializes |

Ordering is a non-concern by design: transports partition freely, and each consumer decides how it resolves conflicts. `AggregateOccurredAt`, the instant the event occurred, can serve as the order (the newer occurrence wins); a consumer whose data carries a version of its own can compare that instead.

## Requirements

A project on **.NET 10** or **.NET 11**.

## About

`JorgeCostaMacia.Bus` is the whole of **[bus-dotnet](https://github.com/JorgeCostaMacia/bus-dotnet)** — the transport-agnostic contracts every `JorgeCostaMacia.Bus.*` transport implements, released on their own so a transport's patch never republishes them.

- **Repository:** [github.com/JorgeCostaMacia/bus-dotnet](https://github.com/JorgeCostaMacia/bus-dotnet)
- **Issues & requests:** [open an issue](https://github.com/JorgeCostaMacia/bus-dotnet/issues)
- **Contributing:** [CONTRIBUTING.md](https://github.com/JorgeCostaMacia/bus-dotnet/blob/main/CONTRIBUTING.md)
- **Security:** [report a vulnerability](https://github.com/JorgeCostaMacia/bus-dotnet/security/advisories/new)

**Author:** Jorge Costa Maciá

- [LinkedIn](https://www.linkedin.com/in/jorge-costa-macia-842817164/)
- [GitHub](https://github.com/JorgeCostaMacia/)
- [Bitbucket](https://bitbucket.org/jorgecostamacia/)
