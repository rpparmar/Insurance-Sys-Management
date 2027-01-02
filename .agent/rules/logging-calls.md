---
trigger: glob
globs: "**/*.cs"
description: Which log levels may be added in C# code
---

# Log-level discipline

- Do not automatically emit `LogInformation` calls in new or modified code. `Information`-level placement is a developer decision made when the developer understands the operational volume and cost of each call.
- When adding logging to new code, emit only `LogWarning` (recoverable unexpected condition) or `LogError` / `LogCritical` (fault or unhandled exception) calls where they are unambiguously warranted.
- Do not add `LogDebug` or `LogTrace` calls unless the developer has explicitly requested them for a specific path.
- Existing `LogInformation` calls in unmodified code must be left as-is.