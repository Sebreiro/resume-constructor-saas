---
schema_version: 1
open_count: 1
waived_count: 0
fixed_count: 0
total_count: 1
last_updated: 2026-12-30T17:38:55.692Z
---

# Broken Windows Ledger

> Cross-phase defect register. With `workflow.windows_enforce` enabled, `/gsd-ship` blocks while `open_count > 0`.
> Waive with `gsd-tools windows waive <id> "<reason>"` (reason required).
> Mark fixed with `gsd-tools windows fixed <id>`.

| id | phase | kind | file | line | description | status | reason | recorded_at | resolved_at |
|----|-------|------|------|------|-------------|--------|--------|-------------|-------------|
| 1 | 01 | deviation | src/frontend/user-app/src/api/mock-worker.test.ts |  | Plan 01-11: the mock scenario loading (answers never) has no test; a test of it hangs the stop of the MSW worker | open |  | 2026-12-30T17:38:55.692Z |  |

````json
[
  {
    "id": 1,
    "kind": "deviation",
    "phase": "01",
    "file": "src/frontend/user-app/src/api/mock-worker.test.ts",
    "line": null,
    "description": "Plan 01-11: the mock scenario loading (answers never) has no test; a test of it hangs the stop of the MSW worker",
    "status": "open",
    "reason": "",
    "recorded_at": "2026-12-30T17:38:55.692Z",
    "resolved_at": null,
    "milestone": null
  }
]
````
