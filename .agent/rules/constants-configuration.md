---
trigger: glob
globs: "**/*.cs"
description: Constants placement and IOptions configuration rules
---

# Constants and configuration

- No magic strings, magic numbers, or hardcoded environment values in code.
- All static messages (validation, log, error) and all numeric/string constants go in dedicated `XyzMessages.cs` or `XyzConstants.cs` files — never inline in the class that uses them.
- **Centralised location — do not scatter constants and message files across the solution.** Place them in a single `Constants/` folder at the layer that owns the concept:
  - `Application/Constants/` — application-level messages (including `SampleItemMessages.cs`), operation names, policy names.
  - `Domain/Constants/` — domain rules, limits, and invariant values.
  - `Infrastructure/Constants/` — infrastructure-specific strings (SQL table/column names, SQL statements, cache keys, header names).
  - `WebApi/Constants/` — route segments, claim type names, cookie names, Swagger tags, security headers.
  - Cross-cutting constants that are needed by more than one layer belong in the innermost layer that all consuming layers already reference (usually `Domain` or `Application`).
- Do not create a `Constants/` folder inside a feature sub-folder or alongside an individual class. One `Constants/` folder per project, no exceptions.
- All configuration values come from `IOptions<T>` or `IConfiguration` — never hardcoded.
- Prefer enums over boolean flags when more than two states are foreseeable.
