---
trigger: glob
globs: "**/*.cs"
description: Namespace style, unused usings, and GlobalUsings
---

# Namespace and usings

- Remove all unused `using` directives before submitting any change.
- Use file-scoped namespaces (`namespace MyApp.Feature;`) on C# 10+ / .NET 6+ projects; block-scoped on earlier targets.
- Never mix both styles in the same project.
- Place project-wide usings in a single `GlobalUsings.cs` per project.