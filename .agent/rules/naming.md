---
trigger: glob
globs: "**/*.cs"
description: C# naming conventions
---

# Naming conventions

- Use meaningful, self-explanatory names — names should read like documentation.
- `PascalCase` → classes, methods, properties, enums, constants, events.
- `camelCase` → local variables and parameters.
- `_camelCase` → private instance fields.
- Prefix interfaces with `I`; suffix async methods with `Async`.
- Booleans read as predicates: `isActive`, `hasPermission`. Collections use plural nouns: `orders`, `userIds`.
- Avoid abbreviations except universally understood ones: `id`, `dto`, `url`, `db`, `ctx`.