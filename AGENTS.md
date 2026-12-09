# bus-dotnet — working in this repo

Transport-agnostic messaging contracts for .NET — messages, read-only message contexts and send/publish buses — shipped on NuGet as `JorgeCostaMacia.Bus`, the root every `JorgeCostaMacia.Bus.*` transport implements. The transports live in their own repositories, [bus-kafka-dotnet](https://github.com/JorgeCostaMacia/bus-kafka-dotnet) and [bus-rabbitmq-dotnet](https://github.com/JorgeCostaMacia/bus-rabbitmq-dotnet), so a patch to one transport republishes neither the other nor these contracts.

## Features start with a plan

Every `feat` and every breaking change starts with an OpenSpec change (`/create-plan` or `/openspec-propose`): specs and a `plan.md`, which a person approves before any code. Each run of `/implement-plan-phase` or `/openspec-apply-change` implements one phase in its own pull request, and the last phase archives the change. Fixes, chores and dependency updates do not need a plan. OpenSpec's skills live on each machine, not in the repository: on a new machine, run `openspec init --tools claude --scope global` once, and `openspec update` after each CLI update.

## Layout

- `src/JorgeCostaMacia.Bus/` — the package: everything under `Domain/` (`Buses/`, `Contexts/`, `Messages/`). `test/JorgeCostaMacia.Bus.Tests/` — its tests, mirroring those folders. `assets/` — icons + social preview.
- **3-tier `Directory.Build.props`**: **root** (repo identity — Authors / Company / Copyright / Repository — + the single `VersionPrefix`; TFMs `net10.0;net11.0`; ImplicitUsings, Nullable, AnalysisLevel, EnforceCodeStyleInBuild, TreatWarningsAsErrors, the NuGet audit; `IsPackable` false by default) → **`src/`** (`IsPackable` true, package-output: icon / readme / license, SourceLink, symbols, `GenerateDocumentationFile`, pack of LICENSE/COPYRIGHT/icon/README) → **`test/`** (test settings). The `src` csproj declares **only** `Description` / `PackageTags`; everything else is inherited from the props (don't restate it).

## Architecture — concrete-first transports over agnostic contracts (locked)

```
JorgeCostaMacia.Bus            this repo: transport- AND pattern-agnostic vocabulary — IMessage / ITracedMessage /
│                              IFilteredMessage, IErrorMessage + ErrorInfo, ITransport, IContext + envelope facets,
│                              ISenderBus<T> / IPublisherBus<T>, IHandler (NO requester / request-response, NO
│                              ICommand/IEvent)
├─ Bus.Kafka                  bus-kafka-dotnet: own implementation on Confluent.Kafka
└─ Bus.RabbitMQ               bus-rabbitmq-dotnet: own implementation on the official RabbitMQ.Client (NOT MassTransit)
```

- **Concrete-first**: the command/event distinction is defined BY EACH TRANSPORT, not here — a transport ships its own `Command` / `Event` records, handler and subscriber bases and `IBus : ISenderBus<Command>, IPublisherBus<Event>`. Code shared across transports types against these contracts (`ITracedMessage`, the facets, `IHandler`), which every transport implements. Don't add `ICommand` / `IEvent` here.
- **No requester** — request/response is not part of the bus. **No query bus.**
- **Ordering is a non-concern by design**: transports partition freely and each consumer decides how it resolves conflicts — typically by a version its data carries, applied only when newer. **`ITracedMessage.AggregateOccurredAt`** is when the event occurred and can serve as that order; a consumer whose data carries a version of its own compares that instead (see the `messaging` skill). `AggregateId` is domain/tracing metadata, **not** a partition key.

## Targets & stack

- TFMs: **`net10.0;net11.0`**, the .NET versions that Microsoft supports, built from the same source. A transport references this package from either target. **No per-TFM conditional** (`#if NET11_0_OR_GREATER`): add one only when an API of the newer runtime is worth it, and say why.
- No dependency at all: the contracts are plain interfaces and records, so a transport never inherits a third-party version from here.
- Tests: **xUnit v4 (the `xunit.v3` package, 4.x) on Microsoft.Testing.Platform v2 (MTP)** — test projects are `OutputType=Exe`, `dotnet test` runs MTP because the root **`global.json`** opts in, and `xunit.runner.visualstudio` is referenced for IDE discovery, as `testing-dotnet` sets up. Running them needs the **.NET 11 SDK**, which builds both targets, and the **.NET 10 runtime** for the `net10.0` run.
- Source is **UTF-8 without BOM** (`.editorconfig` `charset = utf-8`). camelCase locals, PascalCase types, I-prefixed interfaces. Copyright year stays **2023** (deliberate — don't bump).
- **Explicit types everywhere — spell the type out.** Never `var`, never target-typed `new()`, never collection expressions `[]`: write `new Foo(...)`, `new byte[] { ... }`, `new List<T> { ... }`, `Array.Empty<T>()`. The `.editorconfig` sets all three to explicit, but only `var` is analyzer-enforced — the analyzer never reports the implicit forms. The build (`dotnet-build-nuget` from github-workflows) guards target-typed `new(` and implicit `new[]` with a **grep step** that fails the build, and collection expressions `[…]` with a second one (`code-style-dotnet`'s pattern: attributes, indexers, array types and list patterns never match it). Do not introduce any of them.

## Who depends on this

The transports, through the **published** package (`PackageReference`, never `ProjectReference` across repos). A change here therefore releases in two steps: this repo first; then, once nuget.org has indexed it, each transport that needs it bumps its `JorgeCostaMacia.Bus` reference and releases. A transport that does not need the change stays on the version it has. A breaking change here is a major here and in every transport that takes it.

## Dependencies — Central Package Management

Third-party package versions are centralized in **`Directory.Packages.props`** (repo root, `ManagePackageVersionsCentrally=true`): add or bump them **there** as `<PackageVersion>`, and reference packages in csproj **without** a `Version`.

**The strict gates are on**: `TreatWarningsAsErrors` and the NuGet vulnerability audit on every restore (direct and transitive, every severity), so any warning — an advisory included — fails the build. The fix is a version bump or a transitive override in CPM, never `NoWarn`. The root `nuget.config` clears every inherited source and keeps nuget.org alone: this package consumes nothing else, and an inherited second source would raise `NU1507`. It is **deny-read** for agents — hand changes to it to the user.

## CI / publishing

The workflows call the reusable ones of [github-workflows](https://github.com/JorgeCostaMacia/github-workflows) (`@v4`). `pull-request.yml` checks the title and the description of every pull request to `main` and to `release/<major>.x` with `github-pull-request` (a Conventional Commit title, and a breaking change marked in both), again on every edit. `pull-request-code.yml` runs `dotnet-build-nuget` (the explicit-types and collection-expression greps, build, the `dotnet format` check, test, pack — no publish) only when the code changes. `release.yml` runs on each push to `main` and to `release/<major>.x`: `github-release-please` keeps the release pull request up to date with the token of the App `jorgecostamacia-release` (environment `release`), so the release pull request runs its checks; then `dotnet-build-nuget` builds again, from the commit of the release when the run created one, and the `publish` job pushes the `nuget` artifact to nuget.org with Trusted Publishing (`NuGet/login`, OIDC). A merge that makes no release publishes the prerelease `X.Y.Z-dev.<run>`; the merge of the release pull request creates the tag `vX.Y.Z` and its GitHub Release, and publishes `X.Y.Z`. The publish job stays here because the nuget.org policy names this repo's `release.yml`. It runs in the **`nuget` environment**: it accepts only `main` and `release/*.x`, each publish shows under Deployments, and the nuget.org Trusted Publishing policy names it, so a token minted outside it cannot publish. Merging is the approval to publish: the environment asks for no second one.

The actions that `release.yml` uses directly (`actions/download-artifact`, `NuGet/login`) are pinned by commit SHA, with the version as a comment, and the repository setting requires it. `.github/dependabot.yml` proposes the updates of the actions (`ci(deps)`) and of `Directory.Packages.props` (`build(deps)`, which makes no release: the package depends on nothing, and the file holds only the test packages) to `main`, with a 3-day wait, like the package age of `build-dotnet`.

## Branching & releases — git-workflow

This repository follows the **`git-workflow` skill** of [agent-harness](https://github.com/JorgeCostaMacia/agent-harness) for every branch, pull request, release and tag — never improvise. Every change enters `main` through a pull request, squashed; nothing is committed to it directly, and the ruleset of `main` enforces it.

- A change → a branch from `main` with a flat name (`<name>-<YYYYMMDDHHmm>`) → a pull request to `main` whose title is a Conventional Commit, because the squash turns it into the commit on `main`. The title sets the version: a breaking change is a major, a `feat` a minor, a `fix`, `perf` or `revert` a patch, and the other types make no release.
- Release → release-please keeps the pull request `chore(main): release X.Y.Z`, with the bump of the **single** `VersionPrefix` in the root `Directory.Build.props` and the `CHANGELOG.md` entry. The person merges it when they want a release; the run creates the tag and the Release and publishes the package. Nobody bumps the version by hand.
- A fix for an old major → `release/<major>.x`, as `git-workflow` says.
- The agent never pushes to `main`, never merges a pull request unless the person asks for that merge, never creates a tag, and gives the person the push command when a push is denied.

## Git etiquette

- Commit under **your own identity** — don't hardcode anyone's name/email.
- Keep history clean — **no** `Co-Authored-By` / AI-assistant trailers in commits or messages.
- Commit messages and pull request titles follow the `git-commit` skill (Conventional Commits).
- Permissions: `.claude/settings.json` is a copy of [agent-settings](https://github.com/JorgeCostaMacia/agent-settings). It asks before a push, so the agent does every local step and gives the person the push command.

## Relevant skills

Skills that apply to this repo — let them trigger, or invoke explicitly. The first group is from `jorgecostamacia-code-skills` ([code-harness](https://github.com/JorgeCostaMacia/code-harness): each `-dotnet` skill brings the generic one it realizes) and `jorgecostamacia-agent-skills` ([agent-harness](https://github.com/JorgeCostaMacia/agent-harness): git, planning and writing); the rest from `dotnet-agent-skills` (the `dotnet/skills` marketplace).

A skill listed here but missing on this machine is one command away: `claude plugin marketplace add JorgeCostaMacia/code-harness` (or `JorgeCostaMacia/agent-harness`, `dotnet/skills`) once, then `claude plugin install <plugin>@<marketplace>` (for example `bus@jorgecostamacia-code-skills`, `git@jorgecostamacia-agent-skills`).

- **`bus-dotnet`** (with **`messaging`**) — how services use the bus these contracts define: the message records and their two constructors, thin handlers and subscribers, `Send`/`Publish` with the incoming transport, the retry ladder. `messaging` is the why — duplicates and disorder, the version travelling with the data. A change here is a change in what those skills describe: keep them in step.
- **`code-style-dotnet`** — how the C# is written: explicit types, the 120-column width with declarations and constructions vertical, comments wrapped too, the gates.
- **`build-dotnet`** — the three-tier `Directory.Build.props`, the single `VersionPrefix`, CPM, the three-day package age, the NuGet audit as a build gate, the library's packing metadata, and the `nuget.config` base.
- **`testing-dotnet`** (with **`testing`**) — xUnit v4 (the `xunit.v3` package) on Microsoft.Testing.Platform, the test project layout.
- **`clean-architecture`** / **`solid`** — the bus as the messaging seam (consumers are driving adapters), and design review of the public surface.
- **`git-workflow`** — all branch, pull request, release and tag work.
- **`git-commit`** / **`create-pull-request`** — commit messages and pull request bodies.
- **`markdown`** — how every `.md` here is written, the package READMEs included: one paragraph per line, never wrapped by hand.
- **`dotnet`** — C# language server + general .NET development.
- **`dotnet-msbuild`** — `Directory.Build.props`, project-file quality, CPM.
- **`dotnet-nuget`** — dependency management.
- **`dotnet-test`** / **`dotnet-test-migration`** — tests; the xUnit v4 / MTP v2 setup.
- **`dotnet-upgrade`** — target-framework migrations.

Not relevant to this repo (skip): `bus-kafka-dotnet` / `bus-rabbitmq-dotnet` (the decisions of each transport are its repository's), `ddd` / `ddd-dotnet`, `validation-dotnet`, `clean-architecture-dotnet`, `efcore-dotnet` / `efcore-postgres-dotnet`, `logging-dotnet`, `dotnet-aspnetcore` (that's http-dotnet), `dotnet-data`, `dotnet-ai`, `dotnet-maui`, `dotnet-blazor`, `dotnet-template-engine`, `dotnet11`, `dotnet-diag`, `dotnet-advanced`.

## Build & test

```bash
dotnet format bus-dotnet.slnx                  # apply .editorconfig (using order, whitespace) — run before committing
dotnet build  bus-dotnet.slnx -c Release
dotnet test   bus-dotnet.slnx -c Release       # MTP v2 via global.json (needs the .NET 11 SDK, the .NET 10 runtime); --logger is VSTest-only (MTP0001)
dotnet pack   bus-dotnet.slnx -c Release        # packs the package; the tests are IsPackable=false
```

The tests need nothing external.

Run **`dotnet format` before committing** — it applies the `.editorconfig` (using ordering, whitespace, line endings), the CLI equivalent of Visual Studio's *Code Cleanup*, and it is the normalizer for a `.cs` a shell tool wrote with LF. The build checks it with `dotnet format --verify-no-changes --no-restore`: the solution is clean, so the check only ever fails on what the push itself brought. `.gitattributes` checks `*.cs` out as CRLF (`eol=crlf`), so the Linux runner sees what the `.editorconfig` requires.
