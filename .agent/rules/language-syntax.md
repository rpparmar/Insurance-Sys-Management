---
trigger: glob
globs: "**/*.cs"
description: C# language version and syntax standards
---

# Language and syntax

- Use C# features appropriate to the project's `<LangVersion>` or inferred `<TargetFramework>`. Default to C# 8 baseline if unknown; flag any version-specific feature used.
- Universal rules (apply wherever supported):
  - `var` when the type is obvious; explicit type when it adds clarity.
  - Expression-bodied members for simple one-liners.
  - `string.IsNullOrWhiteSpace`, null-conditional `?.`, and null-coalescing `??` / `??=` over verbose guards.
  - Pattern matching over `if`/`else if` type chains.
  - `IReadOnlyList<T>` or `IEnumerable<T>` for read-only return types.
- Version-gated features — use only when confirmed supported:
  - C# 9+: `record`, `init`, top-level statements (entry point only).
  - C# 10+: File-scoped namespaces, `global using`, `record struct`.
  - C# 11+: `required` members, raw string literals, generic attributes.
  - C# 12+: Primary constructors (judiciously — not a DI substitute), collection expressions.
  - C# 13+: `params` collections, `Lock` type.
- Never `async void` (except event handlers). Always propagate `CancellationToken` through all I/O calls.
- Do not suppress nullable warnings with `!` without an explanatory comment.
