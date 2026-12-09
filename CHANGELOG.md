# Changelog

Every released version, newest first. Each entry starts with what a consumer of this package has to do, when there is something, then lists every change that reaches them. Changes to the docs, CI, tests or build alone are not listed. Up to 4.5.2, an entry listed only what to act on, and versions with nothing to act on were not listed.

## [5.1.2](https://github.com/JorgeCostaMacia/bus-dotnet/compare/v5.1.1...v5.1.2) (2026-12-09)


### Maintenance

* release 5.1.2 after the test package update ([#18](https://github.com/JorgeCostaMacia/bus-dotnet/issues/18)) ([f135d88](https://github.com/JorgeCostaMacia/bus-dotnet/commit/f135d889b12c1a7dfc33ea4083b9b416eaaa1da4))

## [5.1.1](https://github.com/JorgeCostaMacia/bus-dotnet/compare/v5.1.0...v5.1.1) (2026-12-09)


### Fixed

* a failure whose attached data nests too deep, or whose cause chain is longer than 32, now parks; the deep value and the rest of the chain travel as text ([1eb5677](https://github.com/JorgeCostaMacia/bus-dotnet/commit/1eb5677969c2a23a2c8310509494a1f47101a09f))

## [5.1.0](https://github.com/JorgeCostaMacia/bus-dotnet/compare/v5.0.0...v5.1.0) (2026-12-06)


### Added

* make the message and transport contexts covariant ([#8](https://github.com/JorgeCostaMacia/bus-dotnet/issues/8)) ([77bf189](https://github.com/JorgeCostaMacia/bus-dotnet/commit/77bf189192f81a3bbbc0f264f8f77de3c8f172a7))

## [5.0.0](https://github.com/JorgeCostaMacia/bus-dotnet/compare/v4.6.1...v5.0.0) (2026-12-06)


### ⚠ BREAKING CHANGES

* `ErrorInfo.Type` of a generic exception no longer carries assembly details; each `ErrorInfo.Data` value is a `JsonElement` written with the Web options (or its text) in place of the original object. Check queries on the `type` of parked errors and code that reads `Data` in memory.

### Fixed

* ErrorInfo data, keys and type names found in the 4.6.1 review ([#6](https://github.com/JorgeCostaMacia/bus-dotnet/issues/6)) ([957540a](https://github.com/JorgeCostaMacia/bus-dotnet/commit/957540acde9a7075b4850af9b6d576331f758616))

## [4.6.1](https://github.com/JorgeCostaMacia/bus-dotnet/compare/v4.6.0...v4.6.1) (2026-12-04)


### Fixed

* name the attached data of ErrorInfo and the batch buses of IBus in the API docs ([0cd0893](https://github.com/JorgeCostaMacia/bus-dotnet/commit/0cd08937fdde4592e497bb1cfd037c0b529fe2a8))

## [4.6.0](https://github.com/JorgeCostaMacia/bus-dotnet/compare/v4.5.2...v4.6.0) (2026-12-04)


### Added

* target .NET 11 as well as .NET 10 ([#2](https://github.com/JorgeCostaMacia/bus-dotnet/issues/2)) ([3edcb23](https://github.com/JorgeCostaMacia/bus-dotnet/commit/3edcb23db7b8e165c430c8d424006e1335ea035c))

## 4.5.0

`JorgeCostaMacia.Bus` continues here from bus-net, with the same id and namespaces and the code of 4.4.0: bump the version, nothing else changes. The transports left with it, each to a repository of its own that releases on its own: bus-kafka-dotnet and bus-rabbitmq-dotnet.
