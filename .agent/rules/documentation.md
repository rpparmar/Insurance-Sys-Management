---
trigger: glob
globs: "**/*.cs"
description: XML summaries and comment rules for C#
---

# Documentation and comments

- Add a brief `<summary>` on every class and public member — one or two sentences on *what* and *why*, not *how*.
- Inline comments for non-obvious logic only — never restate what the code already says.
- Delete commented-out dead code; source control has history.
- No AI-style watermarks, emoji, or templated boilerplate in any comment.
