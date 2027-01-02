# 0010 Library kinds, parents, levels and dates

Status: Accepted, 2027-01-02

## Context

[Record 0009](0009-library-items-and-the-change-log.md) says how an item of the library is stored, ordered, deleted and
recorded. It names four kinds: a contact, a job, a role and a bullet. A resume needs more than these: summaries, skills,
education, spoken languages, projects, certifications, and something for everything else, such as voluntary work or a
publication.

Each of these kinds raises questions that the code answers and does not explain, and that are hard to answer in another
way once people have typed their data:

- What is one item? A resume can only show or leave out a whole item.
- What does a level of a language mean, when one market says "fluent" and another says "C1"?
- What does it mean when a date is missing?

Several readers need the same answers: a resume that takes from the library, a file that is built from it, a check of
its dates, and an import that fills it.

## Decision

The library has nine more kinds, which follow every rule of record 0009 without an exception. Each is a row of the table
`library_item` with columns of its own.

| Kind | Number | Stands under |
|------|--------|--------------|
| Summary | 5 | The library |
| SkillGroup | 6 | The library |
| Skill | 7 | A skill group |
| Education | 8 | The library |
| SpokenLanguage | 9 | The library |
| Project | 10 | The library |
| Certification | 11 | The library |
| CustomSection | 12 | The library |
| CustomItem | 13 | A custom section |

The fields of each kind stand in the
[docs of the domain](../../resume-constructor-core/ResumeConstructor.Core.Domain/docs/README.md#the-library).

- **The smallest thing a resume can show is an item.** So each skill is an item and not a word in a text of its group. A
  text could not be split into items later without guessing.
- **A parent is fixed.** A skill always stands in a skill group, and an item of an own section always in its custom
  section. The parent is set when the item is made and never changes. To move an item, a user deletes it and adds it
  again under the other parent.
- **A parent may be empty.** A skill group and a custom section are made without a child, and the last child can be
  deleted. Only a job needs one: it always has a role. The deletion of a parent takes everything under it along, in one
  change.
- **The custom section serves what has no kind of its own.** Its items have a title, a subtitle, two dates and a text. A
  library can hold several such sections, and the id of a section is its identity, not its title.
- **A level is one of seven steps:** A1, A2, B1, B2, C1, C2 and Native, in the enum `LanguageLevel`. Every spoken
  language has one. A step can be shown as a word of any market, but a word such as "fluent" cannot be turned back
  into a step. The numbers of the enum name the steps and give no order: a step that is added later gets the next free
  number, wherever it belongs between the others. A list that shows the steps in order writes the order down itself.
- **The name of a language is free text** and no language code. It is kept as it was typed.
- **A missing date has one meaning.** An education entry, a project and an item of an own section have a start and an
  end, and both may be missing. An end alone means "finished then". A start alone means "still going on", as for a
  role. Without both, no date is known. No flag is stored beside the dates, because a flag and a date could contradict
  each other. The two dates of a certification, its issue and its expiry, may be missing too. They say when something
  was given and until when it holds, so a missing expiry says only that none is known.
- **A missing text has one form.** The formatted text of an education entry, a project and an item of an own section
  may be missing. It is then stored as nothing, never as an empty list. The text of a summary is required.
- **A label is for the user alone.** The label of a summary tells several summaries apart in the library. No resume
  prints it.
- **Nothing has to be unique.** Two equal skills, languages or titles are two items, because a person may keep two forms
  of one thing for two resumes.
- **A request body has at most 24,576 bytes.** The bound follows from the greatest item. That is a project with a name
  of 200 signs, a link of 1,000, and a text of 80 runs with 2,000 signs and 2,000 more in the addresses of its links.
  In signs that take three bytes it is a body of about 17,600 bytes. The earlier bound of 16,384 bytes would refuse
  it, although every rule of the library allows it.

Alternatives that were not chosen: one text for the skills of a group; a level as free text; a stored mark for "still
going on"; kinds of their own for voluntary work, awards, publications and courses, which a custom section holds for
now; and bullets under a project, whose text is enough for now.

## Consequences

- A resume refers to an item by its id, whatever its kind, a single skill and a custom section too. It has to hold when
  the item was deleted, and when a group or a section has no item left.
- Whatever shows or checks dates reads a missing one by the rule above. Nothing else in the data says that something is
  still going on.
- Whatever prints a level picks the words itself. The stored step stays the same.
- An import makes the parent before its children and every skill an item of its own. When its source names no step for a
  language, it has to ask, because a spoken language without a level is refused. It keeps the bounds of a list and of
  the library, 200 and 2,000 items.
- A new step changes the domain, the use cases, the published contract and the web app. The web app comes first, because
  one that does not know the step cannot read a library that holds it.
- A new field that makes the greatest item greater has to fit into the bound of a body. The tests that send the
  greatest project, the greatest education entry and the greatest item of a section compare their sizes with it.
- A kind of its own for voluntary work or another use of a custom section can come later. The entries typed until then
  stay where they are, because nothing says what they are about.
- A build from before these kinds starts on a database that holds them, and answers an error for each account with such
  an item. A build that knows them says that it is not ready when the database holds a migration it does not know.
  [Local data](../../../../README.md#local-data) says what to do when going back.
