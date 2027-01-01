# ResumeConstructor.Core.Domain

## Responsibility

The domain of the product: the rules of the values it stores, each written once. Every layer that checks, stores or
reads such a value uses the type of this project, so the server has one answer to "may this be stored".

| Folder | What it holds |
|--------|---------------|
| `Text/` | The rules of a text: `EmailAddress`, the one rule for an e-mail address; `SingleLineText`, a text on one line; `FormattedText` with its `TextRun` and the enum `TextProblem`, a text with bold parts and links; `LinkAddress`, the one rule for a link address |
| `Dates/` | `PartialDate`, a year with an optional month, such as the start of a role |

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

- `IsWebAddress`, for a contact: an absolute address with the scheme `https` or `http` and with a host.
- `IsTextLink`, for a formatted text: the same, or `mailto:` with exactly one e-mail address, after which a part that
  starts with `?` may follow.
- Both refuse white space, control characters, a user name, a backslash, which a browser reads as a slash, and more
  than 1000 characters. The scheme is compared in any letter case.

### Dates

A `PartialDate` is no moment: it has no day, no time and no time zone. Its one written form is `YYYY-MM`, or `YYYY`
without a month, with a year from 1900 to 2100. `IsBefore` compares the months only when both dates have one.

## Allowed dependencies

None. The project references no other project and no package: it uses the base class library only.

## Rules

- It uses only the base class library: no type of EF Core, of ASP.NET Core or of another package.
- It reads no clock, no setting and no file, and it writes no log line. What a rule needs, its caller gives.
- Its types are public, because the layers that use them are other projects. The HTTP layer and the two contract
  projects, `API.Abstractions` and `Application.Abstractions`, never name them: a domain type does not leave the
  backend.
- Every rule in [code style](../../../docs/code-style.md) and
  [code architecture](../../../docs/code-architecture.md) applies.
