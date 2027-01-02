---
trigger: glob
globs: "**/*.cs"
description: Exception, logging-context, and control-flow rules
---

# Error handling

- Never swallow exceptions silently. Catch only the most specific type applicable.
- Throw domain-specific exceptions — never raw `new Exception("message")`.
- Log with structured context (relevant IDs and non-sensitive inputs) — not bare `ex.Message` alone. Do not log secrets or PII.
- Do not use exceptions for normal control flow.
