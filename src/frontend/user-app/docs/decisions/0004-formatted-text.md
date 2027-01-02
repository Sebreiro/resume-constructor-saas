# 0004 Formatted text

Status: Accepted, 2027-01-01

## Context

A bullet of a resume may have bold words and links. The same text is shown on a page, edited in a form, compared with
other texts, and later printed into a PDF and a DOCX file. Summaries and rewordings will have the same marks.

The user writes the text and must not see signs of markup. The text is typed or pasted by a user, so it is untrusted:
a page that turned it into HTML could run a script from it, and a link could carry a harmful address. The form in
which the text is stored is hard to change once users have texts, so it is fixed before the first bullet is saved.

## Decision

- **Runs, not HTML and not Markdown.** A formatted text is a list of runs. A run has a text, a flag for bold and an
  optional link address. The contract carries the list as typed objects. No reader needs a parser, no sign needs an
  escape, and every output reads one form. A new mark is a new member of a run.
- **One canonical form.** White space is single spaces with none at the ends, no run is empty, neighbours have
  different marks, and a space beside a sign that is not bold is not bold. Two texts that look the same have equal
  runs. The server makes this form before it stores a text and has the last word. The app has the same rule: it
  compares two texts, checks a text and sends it in this form.
- **One module.** `src/shared/formatted-text/` holds the display, the field, the editor and the change between a
  document of the editor and runs. It is the only module that imports the packages of the editor, which a lint rule
  checks:
  [the import rule](../rules.md#only-the-formatted-text-module-imports-the-editor-packages). Its `index.ts` gives
  runs out and takes runs in, and never a document of the editor.
- **The editor.** The field is built on Tiptap with a closed schema: one paragraph, text, bold, a link, and the undo
  of the editor. What the schema does not name, such as an image, a script or a heading, cannot be in the document. A
  paste keeps text, bold and allowed links, as one line. Every Tiptap package is pinned to the same exact version,
  `3.35.1`.
- **No raw HTML.** The app shows runs as React elements: text, `strong` and a link. No code of the app writes HTML
  into the page, which a lint rule checks: [the raw HTML rule](../rules.md#no-raw-html).
- **Links.** A link is allowed for `https` and `http` addresses with a host, and for a `mailto` address of one
  mailbox. The app checks the address when it is typed, when it is pasted, and again when it is shown; a stored
  address that fails is shown as text. The server has the same rule and the last word. A link opens in a new tab with
  `noopener noreferrer`.
- **A file of its own.** The code of the editor is loaded with an `import()` call and is no part of the first load.
  A page that can open the field calls `loadFormattedTextEditor` before, so the field is there at once.

Three facts about the package were proved before the field was built, and the choice rests on them:

- Its type files pass the type check with `skipLibCheck` off.
- It writes no inline style element, because its own style injection is switched off (`injectCSS: false`). So a page
  security policy that forbids inline styles does not break it.
- It works in Chromium, Firefox and WebKit: the browser tests in CI run it on all three. The component tests in CI run
  it on Chromium only.

## Consequences

- The stored form does not depend on the package. If Tiptap fails later, the ProseMirror packages under it are used
  directly. If they fail too, the field becomes a plain text field with the two buttons. Both are changes inside the
  module, and no stored text changes.
- Every output has to read runs, and every new mark touches the contract, the server, the display and the editor.
- The eight packages are updated together, to one version, and the three facts are checked again at each update.
- The canonical form and the link rule exist twice, in the app and on the server. A change of one is a change of both;
  where they differ, the server refuses or corrects what the app sent.
- A text is one paragraph. A line break, a list inside a bullet or another mark needs a new decision.
- A field that is opened before its file is loaded keeps the place of the editor empty until the file is there.
