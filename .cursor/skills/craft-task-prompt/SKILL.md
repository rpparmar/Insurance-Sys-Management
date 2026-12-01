---
name: craft-task-prompt
description: Turns one spreadsheet task into an implementation prompt for this repository. Reads Architecture.md and /prompts first. Use when writing or rewriting a task prompt. Does not edit code.
---

# Craft a task prompt

Write one implementation prompt for one task. The prompt must be specific enough that an implementer can follow it without seeing the spreadsheet.

## Read before writing

1. Read `Architecture.md` at the repository root. If it is not there, read the single file named `Architecture.md`.
2. Read the existing prompts in `/prompts`.
   - If the folder has 8 or fewer prompts, read all of them.
   - If it has more, read the prompts closest to this task's area, plus two others that show the usual section order.
3. Use the task title, description, repository, and target branch as the only requirements.

Stop if `Architecture.md` or `/prompts` cannot be read. Return only:

```text
BLOCKED: <what is missing>. No implementation prompt was written.
```

## How to write the prompt

Match the section order, headings, and wording of the prompts in `/prompts`. Use the module, layer, and feature names from `Architecture.md`.

Name files or areas only when `Architecture.md` or an existing prompt already identifies them. Otherwise tell the implementer to locate the existing area described in `Architecture.md`.

Keep the prompt short enough for a spreadsheet cell. Refer to `Architecture.md` and the closest existing prompt by path. Do not paste those documents into the prompt.

Stay inside the current architecture:

- Use the layers, folders, and patterns `Architecture.md` already describes.
- Leave unrelated code unchanged.
- Keep one task on one pull request against the task's target branch.
- State how to verify the change using the checks this repository already uses.

If the task cannot be done inside the current architecture, do not invent a new layer, project, framework, or folder. Return only:

```text
BLOCKED: <the conflict with Architecture.md>. Decision needed before an implementation prompt can be written.
```

If a detail is missing and `Architecture.md` does not decide it, name that assumption in the prompt. Do not fill the gap with a new design.

Do not copy secrets, connection strings, keys, or credentials into the prompt.

## Output

Return only the finished prompt, or only a `BLOCKED:` message.

Use the section order from `/prompts` when those prompts share one. Otherwise use:

```text
Task: <id> — <title>
Repository: <repo>
Target branch: <branch>

Outcome
<what will be true when the task is done>

Architecture
Follow Architecture.md. Stay within <the relevant existing area>.
Closest existing prompt: /prompts/<file>

Change
<what to add or update, in the current structure>

Leave unchanged
<neighboring behavior this task must not alter>

Verify
<the existing check that shows the task is done>

Pull request
Open one pull request against <target branch>.
If the change cannot be completed inside the current architecture, stop and do not open a pull request.
```

Do not edit files. Do not update `Architecture.md` or `/prompts`. Do not open a pull request.