---
trigger: glob
globs: "**/*.cs"
description: Async and concurrency rules for C#
---

# Async and concurrency

- All I/O, database, file, and network methods must be `async Task` / `async Task<T>`.
- Never block with `.Result`, `.Wait()`, or `.GetAwaiter().GetResult()` — always `await`.
- Use `ConfigureAwait(false)` in infrastructure/library code; omit in presentation-layer code.
- Use `Task.Delay` with `CancellationToken` instead of `Thread.Sleep`.
