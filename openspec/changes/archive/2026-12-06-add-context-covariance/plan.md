---
name: "add-context-covariance"
description: "Makes IMessageContext and ITransportContext covariant, as IErrorContext already is, so a context of a specific message or transport flows as a more general one."
created_at: "2026-12-06T11:04:00Z"
story: "none"

created_by:
  tool: "Claude Code"
  model:
    name: "Claude Opus"
    version: "5.5"
    reasoning_effort: "low"

implemented_by:
  tool: "Claude Code"
  model:
    name: "Claude Opus"
    version: "5.5"
    reasoning_effort: "low"
last_implementation_at: "2026-12-06T11:04:00Z"
---

# Make the message and transport contexts covariant

## Goal

A context closed over `OrderCreated` cannot be passed where an `IMessageContext<ITracedMessage>` is required, and a context closed over the Kafka `Transport` cannot be passed where an `ITransportContext<ITransport>` is required. Code that the transports or the services share across messages has to be generic to read them. With `out` on both type parameters, as `IErrorContext<out TError>` already has, a context flows as its more general shape. The owner chose to add it now, while bus-kafka-dotnet and bus-rabbitmq-dotnet are under review.

## Decisions

- `out` on `TMessage` of `IMessageContext` and on `TTransport` of `ITransportContext`: both are read only, so the compiler accepts it. The other generic facets need no change: `IErrorContext` is already covariant.
- A minor release (`feat`): code that compiles today compiles the same. Variance can change which overload the compiler picks, or make a call ambiguous, only for a type that implements the same interface twice with related type arguments; no transport or service does.
- Variance works for reference types only. Every message, the raw text of a fault (`string`) and every transport are reference types.
- `IHandler` keeps its type parameters invariant: its `TMessage` only names the handled message for registration.
- Out of scope, in the same pull request: the Dependabot prefix for `Directory.Packages.props` (`build`, because it holds only test packages), the facets in the package README, the prerelease sentence of the root README and the contracts in `AGENTS.md`. They change no public behavior.

## Phases

### Phase 1: The two covariant facets, in one pull request

**Contracts**

```csharp
// JorgeCostaMacia.Bus.Domain.Contexts
public interface IMessageContext<out TMessage> : IContext;
public interface ITransportContext<out TTransport> : IContext where TTransport : ITransport;
```

**Tests**

- `IMessageContextTests`: a context of a specific message assigned to a traced message and to `IMessage`, and raw text assigned to `object`.
- `ITransportContextTests`: a context of a concrete transport assigned to `ITransport`.

- [x] Add `out` to `IMessageContext` and `ITransportContext`, with their docs.
- [x] Add the tests.
- [x] Run the build, the format check and the tests, and fix what fails.

## Next step

Nothing: the change is implemented and archived.
