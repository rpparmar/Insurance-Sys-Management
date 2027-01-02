---
trigger: glob
globs: "**/appsettings*.json, **/Program.cs, **/*Serilog*.cs"
description: Serilog sink configuration and database logging precedence
---

# Serilog sink — Database logging & fallback sinks

- During initial scaffolding (Step 1), `Serilog.Sinks.Console` and `Serilog.Sinks.File` may be configured in `appsettings.json` as baseline sinks.
- Once the database logging sink (`LoggingDb`) is added (Step 2), persistent application logs must route through the configured `LoggingDb` database writer (`SqlApplicationLogWriter` / `PostgreSqlApplicationLogWriter`), while Console and File sinks remain allowed as fallback/local diagnostics unless explicitly disabled for the target environment.
- Do not add third-party SQL Serilog sink packages (such as `Serilog.Sinks.MSSqlServer`); use the solution's `LoggingDb` channel/hosted-service pipeline.
- Database connection strings and `LoggingDb` settings must come from `IConfiguration` / `IOptions<T>` — never hardcoded.
