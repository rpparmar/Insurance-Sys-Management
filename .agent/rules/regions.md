---
trigger: glob
globs: "**/*.cs"
description: "Required #region layout for C# files"
---

# Code organisation — regions

- Group all code in `#region` blocks using these standard names:

  | File Type | Region Names |
  |---|---|
  | General class | `Fields & Constants`, `Constructor`, `Properties`, `Public Methods`, `Private Helpers` |
  | Controller | `Public API Endpoints`, `Private Helpers` |
  | Repository / Service | `Public Methods`, `Private Helpers` |
  | Interface | `Contract` |
  | Constants / Utility | `Fields & Constants`, `Public Methods`, `Private Helpers` |

- Omit a region if it would hold only one trivial member (or zero members). When a Controller, Repository, or Service has only injected `private readonly` field(s) and a single DI constructor, place them cleanly at the top of the class above `#region Public API Endpoints` / `#region Public Methods`.
- Never nest regions.
- In existing files, insert new code into the appropriate existing region — never append at the end.
