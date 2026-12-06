<p align="center">
  <img src="https://raw.githubusercontent.com/JorgeCostaMacia/bus-dotnet/main/assets/social-preview.png" width="100%" alt="bus-dotnet" />
</p>

# bus-dotnet

> Transport-agnostic messaging contracts for .NET — messages, read-only message contexts and point-to-point / pub-sub buses — shipped as `JorgeCostaMacia.Bus`, the root every `JorgeCostaMacia.Bus.*` transport implements.

[![License](https://img.shields.io/github/license/JorgeCostaMacia/bus-dotnet.svg)](LICENSE.txt)
[![Release](https://github.com/JorgeCostaMacia/bus-dotnet/actions/workflows/release.yml/badge.svg?branch=main)](https://github.com/JorgeCostaMacia/bus-dotnet/actions/workflows/release.yml)

The transports live in their own repositories and release on their own: [bus-kafka-dotnet](https://github.com/JorgeCostaMacia/bus-kafka-dotnet) (Confluent.Kafka) and [bus-rabbitmq-dotnet](https://github.com/JorgeCostaMacia/bus-rabbitmq-dotnet) (RabbitMQ.Client) — a MassTransit-free bus, one package per concern. Part of the `JorgeCostaMacia.*` family, alongside [ddd-dotnet](https://github.com/JorgeCostaMacia/ddd-dotnet) (DDD building blocks), [quartz-dotnet](https://github.com/JorgeCostaMacia/quartz-dotnet) (Quartz.NET extensions), [serilog-dotnet](https://github.com/JorgeCostaMacia/serilog-dotnet) (the Serilog baseline) and [http-dotnet](https://github.com/JorgeCostaMacia/http-dotnet) (ASP.NET Core).

## Requirements

A project on **.NET 10** or **.NET 11**.

## Packages

| Package | What it does |
| --- | --- |
| [JorgeCostaMacia.Bus](https://www.nuget.org/packages/JorgeCostaMacia.Bus/) | Core message, context and bus contracts — no transport, no request/response. |

## Upgrading

What each version asks of you, when it asks anything, and what it changes are in [CHANGELOG.md](CHANGELOG.md). Every run on `main` that makes no release also publishes a prerelease, `X.Y.Z-dev.<run>`, to try a change before its release; depend only on the stable versions.

## Contact

- [LinkedIn](https://www.linkedin.com/in/jorge-costa-macia-842817164/)
- [GitHub](https://github.com/JorgeCostaMacia/)
- [Bitbucket](https://bitbucket.org/jorgecostamacia/)
