# What a resume shows

The module `src/shared/resume/` turns a library and a stored resume into what the resume shows, with one function,
`resolveResume`. It is the only place that holds a rule about it: every page, every file and every comparison reads
its result.

Each rule has an id and a row here, and the name of its test in `src/shared/resume/` starts with the same id.
`tooling/resume-cases.test.ts` compares the ids, so a rule cannot stand in one place only.

## Rules

| ID   | Rule                                                                        | Example                                            | Result                               |
| ---- | --------------------------------------------------------------------------- | -------------------------------------------------- | ------------------------------------ |
| R-01 | A resume that says nothing shows the name and the location only             | A full library, a resume without a row             | The head, no contact and no section  |
| R-02 | An item is shown when it is ticked and every item it stands under is ticked | The job, its role and its bullet are ticked        | The job with the role and the bullet |
| R-03 | A ticked item under an item that is not ticked is not shown                 | The role and its bullet are ticked, the job is not | No section                           |
| R-04 | A job is a heading over its roles: without a shown role it is left out      | The job is ticked, its role is not                 | No section                           |
| R-05 | A role without a shown bullet is shown                                      | The job and its role are ticked, no bullet is      | The job with the role, no bullet     |
