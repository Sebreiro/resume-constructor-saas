# What a resume shows

The module `src/shared/resume/` turns a library and a stored resume into what the resume shows, with one function,
`resolveResume`. It is the only place that holds a rule about it: every page, every file and every comparison reads
its result. The module [stands by itself](rules.md#the-resume-module-stands-by-itself): it reads its two inputs and
nothing else, so it can run anywhere.

Each rule has an id and a row here, and the name of its test in `src/shared/resume/` starts with the same id.
`tooling/resume-cases.test.ts` compares the ids, so a rule cannot stand in one place only.

## Words

- A resume holds **rows**. A row names an item of the library and says whether it is **ticked**, which **place** it has,
  or both. An item can have no row.
- A **list** is the items of one kind under the same item, such as the bullets of one role.
- An **own section** is a section that the user made. It is an item of the library too, so it has a tick, and its place
  is the one among all sections.

## Rules

| ID   | Rule                                                                                                                                 | Example                                                               | Result                                                                                           |
| ---- | ------------------------------------------------------------------------------------------------------------------------------------ | --------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------ |
| R-01 | A resume that says nothing shows the name and the location only                                                                      | A full library, a resume without a row                                | The head, no contact and no section                                                              |
| R-02 | An item is shown when it is ticked and every item it stands under is ticked; nothing else decides it                                 | The job, its role and its bullet are ticked                           | The job with the role and the bullet                                                             |
| R-03 | A ticked item under an item that is not ticked is not shown                                                                          | The role and its bullet are ticked, the job is not                    | No section                                                                                       |
| R-04 | A job is a heading over its roles: without a shown role it is left out                                                               | The job is ticked, its role is not                                    | No section                                                                                       |
| R-05 | A role without a shown bullet is shown                                                                                               | The job and its role are ticked, no bullet is                         | The job with the role and no bullet                                                              |
| R-06 | A group of skills is a heading over its skills: without a shown skill it is left out                                                 | The group is ticked, no skill is                                      | No section                                                                                       |
| R-07 | An own section is a heading over its items: without a shown item it is left out; its title is the text of the user                   | The own section is ticked, its item is not                            | No section                                                                                       |
| R-08 | An item without a word on its tick is not shown, whenever it was made; a place alone is no word                                      | A summary added after the resume, one with a place only, one left out | No section                                                                                       |
| R-09 | Every ticked summary is shown, in any number                                                                                         | The first and the third of three summaries are ticked                 | Both                                                                                             |
| R-10 | The head holds the name, the location and the ticked contacts; contacts are ordered like any list                                    | The second contact has place 1, the first place 2                     | The second contact, then the first                                                               |
| R-11 | A list without a place follows the order of the library, also when that changes later                                                | No row has a place, then the library turns its list around            | The order of the library, each time                                                              |
| R-12 | In a list with a place of its own the items with one stand first, by their place; the others follow in the order of the library      | The third of three summaries has place 1                              | The third, the first, the second                                                                 |
| R-13 | An order holds for its list only                                                                                                     | The roles of a job have places, nothing else has                      | The roles in their new order, everything else as in the library                                  |
| R-14 | Sections without an order stand in the order of the library page, then the own sections in the order of the library                  | Everything is ticked, no section has a place                          | Summaries, work experience, education, skills, languages, projects, certifications, own sections |
| R-15 | An order of the sections holds fixed and own sections side by side                                                                   | An own section has place 1, certifications place 2                    | The own section, then certifications                                                             |
| R-16 | A fixed or an own section without a place stands at the end of an order of the sections                                              | Languages, one own section and projects have places 1 to 3            | These three, then the others as in R-14                                                          |
| R-17 | A section without a shown item is left out, also when it has a place                                                                 | Skills has place 1 and nothing of it is ticked                        | No skills                                                                                        |
| R-18 | An id or a section that the library does not know changes nothing                                                                    | A row names a deleted item, another one an unknown section            | The same as without these rows                                                                   |
| R-19 | An item that comes back to the library has its tick and its place again                                                              | The summary in first place is deleted and brought back                | Without it, then as before                                                                       |
| R-20 | An item that was edited in the library is shown with its new text                                                                    | The name of a ticked project is changed                               | The new name                                                                                     |
| R-21 | An item that was deleted takes everything under it with it                                                                           | The role of a ticked bullet is deleted                                | The job without the role and the bullet                                                          |
| R-22 | Each item has the id it has in the library and every field of its kind that a page can print; runs keep their marks                  | `fullResume` over `resumeLibrary`                                     | `fullResolvedResume`                                                                             |
| R-23 | A missing value is a missing member and never null                                                                                   | The profile has no location                                           | A head without the member `location`                                                             |
| R-24 | The private label of a summary and everything that is not ticked stay out                                                            | A ticked summary with the label "For platform teams"                  | Its text, and the label nowhere                                                                  |
| R-25 | What depends on the language, the market or the template stays out: a title of a fixed section, a word for a level, a formatted date | A ticked language of the level B2, a role from 2020-01                | `"level": "B2"`, `"start": "2020-01"`                                                            |
| R-26 | The order of the rows means nothing                                                                                                  | The rows of `fullResume`, turned around                               | `fullResolvedResume`                                                                             |
| R-27 | The result is plain JSON with the number 1 for its format, and a second call gives the same text                                     | The result is written and read back                                   | An equal value                                                                                   |
| R-28 | Neither the library nor the resume is changed                                                                                        | Both are frozen in every depth                                        | `fullResolvedResume`                                                                             |

`resumeLibrary`, `fullResume` and `fullResolvedResume` stand in `src/shared/testing/resume-fixture.ts`. The result there
is written out by hand, and later parts of the app are tested with it, so a change of it is a change of their tests.

## The form of the result

`ResolvedResume` in `src/shared/resume/resume-types.ts` is the form. A release stores it as it is, so a stored one must
stay readable: a change that an older reader does not understand gets the next number in `format`.
