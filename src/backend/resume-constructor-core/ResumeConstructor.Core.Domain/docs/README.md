# ResumeConstructor.Core.Domain

## Responsibility

The domain of the product: what a library holds, what may change in it, and the rules of the values it stores, each
written once. Every layer that checks, stores or reads such a value uses the type of this project, so the server has
one answer to "may this be stored".

| Folder | What it holds |
|--------|---------------|
| `Text/` | The rules of a text: `EmailAddress`, the one rule for an e-mail address; `SingleLineText`, a text on one line; `FormattedText` with its `TextRun` and the enum `TextProblem`, a text with bold parts and links; `LinkAddress`, the one rule for a link address |
| `Dates/` | `PartialDate`, a year with an optional month, such as the start of a role |
| `Ownership/` | `IOwnedEntity`, the interface by which a stored row names the account that owns it |
| `Library/` | `UserLibrary`, the library of one account with every change it allows, and its answer `LibraryChangeResult`; the items `Contact`, `Job`, `Role`, `Bullet`, `Summary`, `SkillGroup`, `Skill`, `Education`, `SpokenLanguage`, `Project`, `Certification`, `CustomSection` and `CustomItem` with their shared class `LibraryItem`; the `Profile`; the check of each, named after it, such as `ProfileValues` and `ContactValues`, where those of an item derive from `RootValues`, `ChildValues` or `ItemValues`; the enums `ContactType` and `LanguageLevel`; `TextRules`, which tells the problem of a formatted text as a broken rule; the bounds `LibraryLimits`; and `ChangeAction`, the names of the changes |

### Texts

- White space is what `char.IsWhiteSpace` says: a line break, a tab and a no-break space are white space.
  `SingleLineText.Clean` turns each stretch of it into one space and removes it at both ends.
- No text holds a control character that is no white space, U+0000 or half of a surrogate pair:
  `SingleLineText.HoldsRefusedCharacter` finds them. PostgreSQL cannot store the last two. Every other character
  stays as it was typed. There is no Unicode normalization, so two texts that differ only in composed accents are two
  texts.
- A formatted text is a list of runs. A run has a text, a mark for bold and an optional link address. Nothing in the
  text is markup, so `<b>` and `**x**` are plain signs, and no method reads or escapes anything.
- `FormattedText.Check` makes the one canonical form of a list of runs, so two texts with the same signs and marks
  are stored the same and are equal:
  - each stretch of white space is one space, also over the edge of two runs, where the first blank gives the space
    its marks; there is none at both ends;
  - a space beside a sign that is not bold is not bold, because nobody can see a bold space;
  - neighbours with the same marks are one run, and no run is empty.
- The web app makes the same form in `shared/formatted-text`, and its tests use the cases of `FormattedTextTests`. A
  change of the form is made on both sides.
- The limits are counted on the canonical form, in UTF-16 characters: 2000 for the text, 80 runs, and 4000 for the
  text together with its link addresses. `Check` answers the first problem it finds as a `TextProblem`.
- `FormattedText` has no public constructor. `FormattedText.FromStored` gives back a stored text and checks
  nothing. It is internal, and the project file opens the internals of this project to DAL for it.

### Link addresses

`LinkAddress` names what is allowed and refuses everything else. An address is stored exactly as it was checked.

- `IsWebAddress`, for a contact, a project and a certification: an absolute address with the scheme `https` or `http` and
  with a host.
- `IsTextLink`, for a formatted text: the same, or `mailto:` with exactly one e-mail address. A mail link reaches one
  person: a `%` in the e-mail address is refused, because a mail program decodes it and may find a second address
  there, and so is a comma or a semicolon, because a mail program reads it as the end of one address. After a `?` only
  `subject` and `body` may follow, in any letter case, because `to`, `cc` and `bcc` add people. A `?` with nothing
  after it is refused. The web app has the same rule in `shared/formatted-text`, and the tests of both sides have the
  same rows for it. A change of the rule is made on both sides.
- Both refuse white space, control characters, a user name, a backslash, which a browser reads as a slash, and more
  than 1000 characters. The scheme is compared in any letter case.

### Dates

A `PartialDate` is no moment: it has no day, no time and no time zone. Its one written form is `YYYY-MM`, or `YYYY`
without a month, with a year from 1900 to 2100. `IsBefore` compares the months only when both dates have one.

### The library

- **Changes.** `UserLibrary` is the one place that decides what may change. It is made from the profile, if there is
  one, and the items of one account that are not deleted. A change does what it was asked for or answers why not, and
  a refusal leaves everything as it was. `HasChanged` is false when the library already was as the change asked. The
  constructors and the changing methods of an item are internal, so a use case cannot go past this class.
- **Adding and editing.** Every kind is added and edited in one way, by the type of its checked values, so
  `UserLibrary` gets no method for a new kind. Values that derive from `RootValues` add an item directly to the library.
  Values that derive from `ChildValues` add one under a parent, whose kind is part of their type. Both, and values that
  derive from `ItemValues` only, edit an item. `JobValues` are the one case of the last: no general method takes them
  for an add, so a job without its first role does not compile, and `AddJob` adds both. The parent is looked up
  before the room of the list and of the library is counted.
- **Identity.** An item has an id, which the caller makes and gives in an `ItemSeed`. The id, the owner, the kind and
  the parent of an item never change, and an id is never given to another item. A resume can therefore refer to an
  item by its id. The profile has no id: an account has one profile, and its owner is its key.
- **Parents.** Four kinds have a parent: a role stands under a job, a bullet under a role, a skill under a skill group
  and a custom item under a custom section. Every other parent is answered as not found, and a skill or a custom item
  never stands alone. The other nine kinds stand directly in the library. A job always has a role: it is made with its
  first one, and its last role is not deleted alone. A skill group and a custom section may be empty: each is added
  without a child, and its last child can be deleted.
- **Nothing is unique.** The same skill, language or title twice makes two items with two ids, and nothing is merged.
- **Positions.** A list is the items of one kind under one parent, read by `Position` and then by the id. A new item
  gets the highest position of its list plus one. A new order names exactly the items of the list and hands the
  positions of the list to them, so only the items that moved change. The numbers of a list need not follow each other.
- **Versions.** An item and the profile start at version 1. The number is raised by one when an own field changes, and
  not by a move, a deletion or a save of the same values. An edit and a deletion name the version the user saw, which
  is compared before anything is set. The first save of a profile names none; a profile that exists already refuses it.
- **Deletion.** A deletion marks the item and everything under it with one moment in `DeletedAt`. Nothing is removed.
  A marked item is left out of the library: it is not found, not counted and not part of a list.
- **The language slot.** `Language` of an item and of the profile is always empty. It is kept for texts in more than
  one language, and no method sets it.
- **Bounds.** A list holds at most 200 items and a library 2,000, deleted ones not counted. `LibraryLimits` has these
  numbers and the lengths of the values. A job with its first role needs room for two.

The checks put each value into its stored form and answer `Checked<T>`: the values, or a `RuleViolation` for every
broken field, with the rule and, for a value that is too long, the limit. A text on one line is cleaned first, and an
empty optional one is stored as none. Of an e-mail address and a link address only the blanks around it go away. The
label of a contact belongs to the type `Other` only, which needs one. Values that were not checked cannot reach an
item.

These are the fields of the kinds that came after the first four. A text on one line has at most 200 characters, and a
text with marks is a `FormattedText`.

| Kind | Required | May be left out |
|------|----------|-----------------|
| `Summary` | text | label, which is for the user only and is printed by no resume |
| `SkillGroup` | name | |
| `Skill` | name | |
| `Education` | qualification, institution | location, start, end, text |
| `SpokenLanguage` | name, as it was typed and no code; level | |
| `Project` | name | link, start, end, text |
| `Certification` | name | issuer, date of issue, expiry, link |
| `CustomSection` | title | |
| `CustomItem` | title | subtitle, start, end, text |

- **A missing date.** For an education entry, a project and a custom item, an end alone means "finished then", and a
  start alone means "still going on", as for a role. Without both no date is known. No flag is stored beside the dates,
  so every reader of them goes by this rule.
- **A level.** A spoken language has one of the seven levels of `LanguageLevel`. A missing level and a number that is no
  level are both refused as invalid on the level. A skill has no level and no rating.

Three values have one rule each in `ValueReader`, for every kind of item. A kind names its fields and writes no rule of
its own for them.

- **Two dates.** An end before its start is refused on the end, as `PartialDate.IsBefore` says. While one of the two is
  missing nothing is compared, and the missing one is not made up: a start without an end is stored as it was given. A
  kind that needs its start asks for it itself, as a role does.
- **A web address.** The blanks around it go away, and the rest is at most 1000 characters long and is what
  `LinkAddress.IsWebAddress` accepts. An optional address that is blank is none.
- **A formatted text.** `TextRules` names the broken rule on the text or on the address of a link in it. An optional
  text is none when its runs are left out, are an empty list or hold white space only, so it is never stored as an empty
  list. A list with a missing run is refused, and a text that is refused is not shortened or cleaned.

These numbers are stored. A number is only added, and never changed or used again.
[User data](../../../docs/user-data.md#adding-a-kind-of-library-item) says what else a new kind of item needs.

| Enum | Numbers |
|------|---------|
| `LibraryItemKind` | Contact 1, Job 2, Role 3, Bullet 4, Summary 5, SkillGroup 6, Skill 7, Education 8, SpokenLanguage 9, Project 10, Certification 11, CustomSection 12, CustomItem 13 |
| `ContactType` | Unknown 0, which is never stored; Email 1, Phone 2, LinkedIn 3, GitHub 4, Website 5, Other 6 |
| `LanguageLevel` | A1 1, A2 2, B1 3, B2 4, C1 5, C2 6, Native 7; no number stands for a missing level |
| `ChangeAction` | ProfileSaved 1; for each kind of item ten times its number, plus 0 for added, 1 for edited, 2 for deleted and 3 for reordered: 10 to 13 for a contact, and so on to 130 to 133 for a custom item |

## Allowed dependencies

None. The project references no other project and no package: it uses the base class library only.

## Rules

- It uses only the base class library: no type of EF Core, of ASP.NET Core or of another package.
- It reads no clock, no setting and no file, and it writes no log line. What a rule needs, its caller gives.
- A method that changes an item or a profile is internal. Every other project changes them through
  `UserLibrary`, also DAL, which could reach the internal ones.
- Its types are public, because the layers that use them are other projects. The HTTP layer and the two contract
  projects, `API.Abstractions` and `Application.Abstractions`, never name them: a domain type does not leave the
  backend.
- Every rule in [code style](../../../docs/code-style.md) and
  [code architecture](../../../docs/code-architecture.md) applies.
