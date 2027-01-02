---
trigger: always_on
description: Do not break existing behaviour, do not auto-test, and do not add packages without approval
---

# Change discipline

- Any change must not silently break existing behaviour — call out side effects before applying.
- Prefer the simpler of two approaches. Prefer composition over inheritance.
- Do not auto-run, or auto-test — leave verification to the developer.
- Do not introduce new NuGet packages or abstractions without explicit approval. Transitive security pins (via `Directory.Packages.props` with `CentralPackageTransitivePinningEnabled`, or `PrivateAssets="all"` overrides) are allowed without prior approval only when required to eliminate `NU1901`–`NU1904` advisories on an already-present transitive dependency, and must be listed in the summary.
