---
name: "fix-error-info-review"
description: "Specifies the fixes of the 4.6.1 review of ErrorInfo: the attached data captured as JSON with the transports' Web options, a key with no text, and the type name without assembly details."
created_at: "2026-12-06T18:00:00Z"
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
last_implementation_at: "2026-12-06T18:00:00Z"
---

# Fix ErrorInfo as found in the 4.6.1 review

## Goal

`ErrorInfo` is what Kafka and RabbitMQ park when a delivery fails. The 4.6.1 review found a data value that passes its check and then fails when the transport serializes the parked error, a data key that makes `Create` throw, and a type name that changes with the runtime version. This change fixes them, so a failure always parks and tooling can query it by type. The type name changes for generic exceptions, so the release is a major.

## Decisions

- The fixes were implemented before this change was written, on the branch `review-fixes-202612061800`, after the owner decided each point. This change specifies them after the fact, as the rule "Features start with a plan" of `AGENTS.md` asks of every breaking change.
- `Data` stays: Npgsql fills it with the fields of a PostgreSQL error (`TableName`, `ConstraintName`, `Detail`…), which tooling can query apart from the message. The discarded alternative was to remove it.
- Each value is captured as a `JsonElement` written with the Web options, the options of both transports, in place of a check with the default options. The JSON that is parked does not change; only a reader of `Data` in memory, before serialization, gets a `JsonElement`.
- `Type` uses `Type.ToString()`: it keeps the namespace, the declaring type and the generic arguments, without the assembly details that change with each runtime.
- An `AggregateException` keeps only its first cause, as `InnerException` gives it: async code rarely throws one, and its message already lists every cause. The discarded alternative was a list of inner errors in the contract.
- Out of scope: the repository files aligned with the other libraries (`PackageProjectUrl`, no explicit SourceLink package, the release concurrency comment, `.editorconfig`, `SECURITY.md`, `CONTRIBUTING.md`, the OpenSpec context and the READMEs' requirement line), which change no public behavior.

## Phases

### Phase 1: The ErrorInfo fixes, in one pull request

The three fixes with their tests. They ship together in one major.

**Contracts**

```csharp
// JorgeCostaMacia.Bus.Domain.Messages
public string Type { get; init; }                                    // Type.ToString(): no assembly details
public ImmutableDictionary<string, object?> Data { get; init; }      // each value a JsonElement (Web options) or its text
public static ErrorInfo Create(Exception exception);                 // a key with no text is the empty key
```

**Tests**

- `ErrorInfoTests`: an object written with the Web options, a value that only the default options write, a value changed after `Create`, a key with no text, a generic and a nested exception type, and a JSON round trip with data.

- [x] Capture each `Data` value as a `JsonElement` with the Web options, or as its text.
- [x] Use the empty key for a key with no text.
- [x] Name the type with `Type.ToString()`.
- [x] Run the build, the format check and the tests, and fix what fails.

## Next step

Nothing: the change is implemented and archived.
