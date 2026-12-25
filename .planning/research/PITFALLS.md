# Pitfalls Research

**Domain:** Multi-user resume and CV builder SaaS (one experience library, many derived resumes, releases, AI help,
paid plans; .NET 10, React SPA, PostgreSQL, Docker on any host)
**Researched:** 2026-12-25
**Confidence:** MEDIUM

## How to read this file

- Each pitfall names the **kind of work** that must prevent it, because phases are not numbered yet. The kinds
  used here: Platform, Sign-in, Library, Resumes, Rendering, Templates, Versioning, Quality checks, AI, Import,
  Languages, Plans (limits, paywall, payment emulation), Payments (real provider), Privacy, Operations.
- Confidence follows the research tool's tiers. **MEDIUM** means a web finding that was cross-checked against an
  official page or a second independent source. **LOW** means one source, or my own knowledge that was not
  checked in this session. Nothing here reached HIGH, because no curated documentation provider was available.
- Legal points (privacy, tax, consumer and AI law) are research notes, not legal advice. Dates of rules that are
  still moving are marked. Have a lawyer or an accountant confirm them before launch.
- The rendering engine, the AI provider and the payment provider are not chosen yet. Pitfalls are written so that
  they hold for any choice, with notes where one option changes the risk.
- The file is long. For an overview, read the "Pitfall-to-Phase Mapping" table near the end first: it lists all
  46 pitfalls with the phase that prevents each. Pitfalls by area: 1–4 applicant tracking systems; 5–10 PDF and
  DOCX generation; 11–16 the data model; 17–23 AI; 24–26 privacy and law; 27–32 payments; 33–34 sign-in;
  35 uploaded files; 36 multi-user isolation; 37–39 internationalization; 40–42 product and scope;
  43–46 operations.

## Critical Pitfalls

### Applicant tracking systems

### Pitfall 1: The PDF reads in a different order than it looks

**What goes wrong:**
A parser pulls the text of a two-column resume line by line across both columns. Job titles mix with skills.
Contact details in a header, a footer or a text box are skipped. The recruiter's form is filled with wrong data,
or the parse fails and the recruiter must type everything by hand.

**Why it happens:**
A PDF has no rows, columns or sections. It has glyphs at positions. Each ATS rebuilds the order its own way.
Greenhouse's support page (updated 2026-11-30) lists as causes of a failed parse: tables, headers and footers, a
columned layout, contact details in headers, footers or text boxes, graphics, photos and word art, letters
separated by spaces, and files over 2.5 MB. Workable says headers and footers "often get interspersed with the
main body" and that with tables and columns "the ordering of sentences may not be what you expect". Textkernel, a
large parsing vendor, moved from rules to a learned model for columns and still reports about 18% of column gaps
decided wrongly and about 10% of CVs not rendered well. Sources that sell resume tools disagree on columns, so
"columns are fine now" is not safe to assume.

**How to avoid:**
- The default template is one column. The DOCX is always one flow (already a project constraint).
- A two-column PDF is allowed only as a marked choice. Show "harder for some applicant tracking systems" at the
  setting, not in a help page.
- Emit content in reading order in the PDF content stream: name, contacts, then sections top to bottom. In a
  two-column template, emit the main column fully before the side column.
- Name, e-mail and phone are body text on page 1. Never in a page header, a footer, a text box or an image.
- No text inside images. Icons are decoration and carry no meaning that is missing from the text.
- Section headings use common words ("Experience", "Education", "Skills"), from translation files per resume
  language. Keep the built files small: a hard limit well under 2.5 MB.

**Warning signs:**
Extracted text of a built file shows a skill between two lines of one job. The first five extracted lines do not
contain the name and the e-mail. A template needs a table or a positioned box to work.

**Phase to address:**
Rendering (template rules), Templates (the two-column setting), Quality checks (the extraction test).

**Confidence:** MEDIUM. Vendor pages were read directly (Greenhouse, Workable, Textkernel). Lever's page could not
be read. Workday publishes little about its parser.

---

### Pitfall 2: Glyphs that do not come back as the text the user typed

**What goes wrong:**
"Office" is extracted as "O ce" or "Oﬃce". A phone icon becomes a strange character before the number. A
heading with wide letter spacing becomes "E X P E R I E N C E" and is not found as a section. Keyword search in
the ATS misses the word.

**Why it happens:**
Fonts replace "fi", "fl", "ffi" with one ligature glyph. Some PDF writers map that glyph to a ligature code point
(U+FB00–U+FB04) or to nothing, and extractors differ in how they undo it. Icon fonts live in the Private Use
Area, which has no meaning as text. Letter spacing done with real spaces changes the text itself. Greenhouse
names "letters separated by spaces" as a parse problem.

**How to avoid:**
- Switch off ligatures in resume templates, or prove by test that each ligature extracts as plain letters.
- Icons are vector shapes with no text, or are left out. No icon fonts. No Private Use Area code points in the
  output (PDF/A-3a forbids them too, which is a useful built-in check if the renderer can validate PDF/A).
- Letter spacing is a font feature (tracking), never inserted spaces. Small caps and all-caps are a style, and
  the stored text stays in normal case.
- Bullets are real list items with a plain bullet character or none.

**Warning signs:**
The extraction test finds U+FFFD, U+FB00–U+FB06 or U+E000–U+F8FF. Searching the built PDF for a word that is
visibly on the page finds nothing.

**Phase to address:**
Rendering (font and template rules), Quality checks (character checks in the extraction test).

**Confidence:** MEDIUM for ligatures (bug trackers of Firefox, LibreOffice, Ghostscript and PDFBox show the
failure). LOW for icon fonts (own knowledge, plus the PDF/A rule in the Typst docs).

---

### Pitfall 3: An ATS check that only proves "some text came out"

**What goes wrong:**
The product shows a green "ATS-friendly" mark. Real systems still misread the file. The mark was true only for
the extractor the product uses.

**Why it happens:**
One extractor is one opinion. Reading order, spacing and ligature handling differ between libraries and between
ATS products. Teams test that text exists, not that it equals the source in order.

**How to avoid:**
Build the extraction check as a comparison against the resolved resume, not as a smoke test:
- Extract with at least two independent extractors (for example a .NET library and a command-line tool in the
  render container). They must agree with each other and with the source.
- Assert order: the sequence of name, contacts, section headings, job titles, companies, dates and bullets equals
  the sequence in the resolved resume.
- Assert content: every bullet is found as one unbroken string; no forbidden characters (Pitfall 2); the e-mail
  and phone are found by pattern in the first lines; every date parses.
- For the DOCX, check the file itself: headings use built-in heading styles; no tables, text boxes, headers or
  footers with content; the text of `document.xml` is in reading order.
- Run it in CI on fixtures for every template × paper size × language, and at build time for the user's file.
- Before launch, upload sample files to several real ATS products by hand and record what each form shows. Repeat
  when a template changes. (Whether free trial accounts are available for each ATS was not verified.)

**Warning signs:**
The check has never failed. A new template passes without a new fixture. Support hears "the form was filled
wrong" while the check is green.

**Phase to address:**
Quality checks, with fixtures created in Rendering. The manual ATS pass belongs to Operations before launch.

**Confidence:** MEDIUM (follows from the vendor evidence in Pitfall 1; the test design is my recommendation).

---

### Pitfall 4: Selling an "ATS score" and inviting keyword stuffing

**What goes wrong:**
The match score becomes a number to push to 100. Users add every keyword of the posting, true or not. Some ask
for hidden white text. Recruiters see stuffed or generic resumes and reject them.

**Why it happens:**
A score rewards coverage, not truth. The market repeats that "75% of resumes are rejected by ATS", for which no
primary source was found. Hidden text is detected: ManpowerGroup reports flagging it in about 10% of scanned
resumes and Greenhouse in about 1%, and many ATS strip formatting, so the white text shows to the recruiter.

**How to avoid:**
- Name the score for what it is: coverage of the posting's keywords and requirements. Never "chance to pass".
- A keyword counts only when a library item backs it. A missing keyword is shown as "not in your library: add it
  only if it is true", and adding it goes through the library, where it is a claim the user owns.
- No hidden text, ever. The renderer has no way to produce invisible or background-coloured text (see the colour
  contrast rule in Pitfall 8).
- Marketing and UI texts make no promise about passing an ATS.

**Warning signs:**
Users paste the posting into a bullet. Skills lists grow after each tailoring run. A feature request for
"invisible keywords".

**Phase to address:**
AI (match score, tailoring), Templates (contrast rule), Plans (how the score is described on the pricing page).

**Confidence:** MEDIUM for hidden-text detection (trade press quoting the vendors, plus an academic measurement).
LOW for the rejection figures (vendor surveys).

---

### PDF and DOCX generation

### Pitfall 5: The preview and the download come from different engines

**What goes wrong:**
The preview shows one page. The downloaded PDF has a second page with two lines. A line breaks at a different
word. The user stops trusting the preview and downloads after every edit.

**Why it happens:**
The quick way to a live preview is HTML and CSS in the browser, while the file is built on the server by another
engine. Two layout engines never agree on line breaks, hyphenation, font metrics and page breaks.

**How to avoid:**
- One engine produces both. The preview is the real output: pages of the server-built PDF shown as images or in
  a PDF viewer, or the same engine compiled for the browser with the same engine version and the same font files.
- The preview and the download are built from the same resolved resume and the same settings, addressed by a
  content hash, so a cached preview is the file the user gets.
- Debounce edits and cancel outdated builds. Show a "building" state. Never show an approximation as final.
- The DOCX is a different format and will break pages differently. Say so, and show its page count separately.

**Warning signs:**
A second layout implementation appears in the frontend. A bug report with a screenshot of the preview beside a
different PDF. The page-limit check runs on a different build than the download.

**Phase to address:**
Rendering. Decide the preview path before any template work. This needs a spike: build time per edit must be low
enough for a live feel.

**Confidence:** MEDIUM (well-known failure of dual-engine designs; own knowledge, consistent across sources read).

---

### Pitfall 6: Fonts: no licence for the server, no glyphs for the language, no font on the reader's machine

**What goes wrong:**
Three different failures share one root:
1. The image ships Arial, Calibri or Times New Roman copied from Windows. Their licence does not allow copying
   them to a server.
2. A Polish, Greek, Ukrainian or Chinese name shows as boxes, or a silent fallback font changes the line breaks.
3. The DOCX names a font the recruiter's computer does not have. Word swaps it, and the resume grows to two
   pages.

**Why it happens:**
Fonts feel free because they are on every desktop. Microsoft's font FAQ says fonts supplied with Windows may not
be redistributed or copied to a server. A PDF embeds its fonts; a DOCX by default only names them. Template
authors test with English text.

**How to avoid:**
- Ship only fonts under an open licence (SIL OFL or Apache), with their licence files in the repository and in
  the image. Keep a font register: name, version, licence, scripts covered.
- Fonts are baked into the render image at build time. Nothing is downloaded at run time (also needed for
  reproducible output and for running with no outbound network).
- At build, check every code point of the resume against the chosen font. If one is missing, do not fall back
  silently: tell the user which characters the font lacks and offer a font that covers them.
- Each template declares the scripts it supports. Launch with full Latin (English, Spanish, and other European
  languages with accents), and state that other scripts come later.
- For DOCX, use font names that exist on Windows and macOS or that have metric-compatible open twins, and test
  the file in Word, LibreOffice and Google Docs. Naming a font in a DOCX ships no font file (my reading; not
  checked in this session).

**Warning signs:**
A `.ttf` in the repository with no licence file beside it. "Tofu" boxes in a screenshot. The same DOCX has a
different page count on two machines.

**Phase to address:**
Rendering (font register, coverage check), Templates (declared scripts), Languages (which scripts launch covers).

**Confidence:** MEDIUM for the licence point (Microsoft font FAQ, iText knowledge base, Adobe). LOW for DOCX
substitution details (own knowledge).

---

### Pitfall 7: A release that cannot be produced again

**What goes wrong:**
A user opens the release sent to an employer six months ago. The file is rebuilt and is not the same: a newer
template, a newer font, a newer renderer, "8 years of experience" now says "9". The promise "exactly as it was
sent" is broken, and nobody notices until an interview.

**Why it happens:**
Rebuilding from stored content looks cheaper than storing files. But the output depends on more than content:
template version, settings, renderer version, font files, locale data for dates, the current date for computed
values, and metadata such as creation time and document IDs.

**How to avoid:**
- A release stores the built files themselves (PDF and DOCX bytes) with a checksum. Download serves those bytes.
  This is the only way to keep "exactly".
- A release also stores what is needed to understand and compare it: the fully resolved content, the template ID
  and version, the settings, the paper size, the languages, the renderer and font versions, and every computed
  value as a fixed value.
- Computed values (years of experience) are resolved at release time and frozen. The working resume recomputes;
  the release does not.
- Built-in templates are versioned. A changed template is a new version, and old releases keep pointing at the
  old one.
- Make builds deterministic anyway (fixed document date, no random IDs, pinned fonts and renderer). Then a test
  can rebuild a fixture release and compare bytes, which catches accidental changes in the renderer.

**Warning signs:**
The release table has no file reference, only foreign keys to live rows. A template fix "improves" old releases.
The same input gives two different checksums on two builds.

**Phase to address:**
Versioning (release snapshot and stored files), Rendering (deterministic builds, template versions).

**Confidence:** MEDIUM (matches the lesson recorded from the CLI tool in PROJECT.md; the "store bytes" rule is my
recommendation).

---

### Pitfall 8: Template settings that produce a broken layout

**What goes wrong:**
A user picks a large font, wide spacing and two columns. A job title overlaps a date. A heading sits alone at the
bottom of a page. One line spills to page 2. Another user picks light grey text on white and cannot read the
print. Each setting worked alone; the combination did not.

**Why it happens:**
Settings multiply: fonts × sizes × spacing × colours × section order × columns × paper × language. Free values
(any number, any colour) make the space endless. Templates are tested with one tidy sample resume.

**How to avoid:**
- Settings are steps on a scale ("compact, normal, roomy"), not free numbers. Colours come from palettes that
  pass a contrast check against the background, with a custom colour allowed only if it passes too.
- Templates carry layout rules: a heading stays with the next line; a job header stays with its first bullet; no
  single line alone on a page; long words and URLs can break.
- The page limit is a check with a clear message ("3 lines over one page"), and help that removes content or
  tightens spacing within the scale. It never shrinks the font below a readable floor.
- Test with a matrix and hard fixtures: the longest and the shortest resume, very long names and titles, one job
  with 20 bullets, empty sections, A4 and US Letter, each language. Compare page images against approved ones.
- Keep the number of templates small (see Pitfall 40). Every template multiplies this matrix.

**Warning signs:**
A setting is a number input or a free colour picker. A template has no fixture with long content. Layout bugs
are fixed for one user's data.

**Phase to address:**
Templates (bounded settings), Rendering (layout rules, visual regression tests), Quality checks (page limit).

**Confidence:** MEDIUM (own knowledge; standard practice for template systems).

---

### Pitfall 9: The anonymized variant still names the person

**What goes wrong:**
The name on the page is a placeholder. The file name is "jane-doe-cv.pdf". The PDF title and author hold the
name. The DOCX properties hold the creator. A link still points to the personal profile. A bullet says "as the
only architect at ACME".

**Why it happens:**
Anonymizing is built as a text swap in the template. Identity also lives in metadata, file names, link targets,
photos and free text.

**How to avoid:**
- Anonymize the data before rendering (as the CLI tool does), so no code path sees the real values.
- The anonymized build has its own file name rule, empty or neutral document properties, no personal links and
  no photo.
- A test extracts everything from the built files (text, metadata, link targets, DOCX core properties) and
  searches for the name, e-mail, phone and profile URLs of the fixture user.
- Tell the user what is and is not replaced. Free text in bullets stays as written.

**Warning signs:**
Anonymizing is a flag read inside a template. No test opens the file's metadata.

**Phase to address:**
Resumes (the switch), Rendering (metadata and file names), Quality checks (the leak test).

**Confidence:** MEDIUM (own knowledge; metadata leaks are a well-known class).

---

### Pitfall 10: The renderer runs untrusted input with too much power

**What goes wrong:**
Resume text, a template setting or an uploaded file reaches the renderer and makes it read a local file, call an
internal address, or eat all memory. One user's build stalls everyone's preview.

**Why it happens:**
Rendering looks like a pure function. If the engine is a headless browser, user text placed in HTML can add an
`<iframe>` or a script: OWASP's cheat sheet on server-side document rendering lists this as a known route to
server-side request forgery and local file read, and warns against `--no-sandbox` for untrusted input. Markup
engines have their own include and import features. Any engine can be made slow by large input.

**How to avoid:**
- Rendering runs in its own container: no outbound network, a non-root user, a read-only file system with a
  small temporary folder, limits on memory, CPU, processes and time.
- User text is always data, never markup. Escape it for the engine in one place, with tests that try markup.
- No user value becomes a file path, a URL or an import.
- A queue with a per-user limit on concurrent builds. Limits on input size (bullets, characters, pages).
- If the engine is a browser: keep the sandbox on, block `file:` and all network requests, one fresh context per
  build.

**Warning signs:**
The render code runs inside the API process. A container needs `--no-sandbox` or extra privileges to start. The
compose file gives the renderer the same network as the database.

**Phase to address:**
Rendering (isolation is part of the first render work, not hardening later), Platform (compose networks, limits).

**Confidence:** MEDIUM (OWASP cheat sheet and vendor write-ups).

---

### The data model

### Pitfall 11: Resumes that copy library text instead of pointing at it

**What goes wrong:**
A typo is fixed in the library and stays in six resumes. The core promise, "no drift between copies", fails
quietly. It cannot be repaired later without a migration that guesses which copies are "the same".

**Why it happens:**
Copying is the easy model: a resume is a document with its own text. It also makes release freezing look free.

**How to avoid:**
- Every library item has a stable ID from the first migration. A resume stores selections (item IDs, order) and
  per-resume changes (rewordings, chosen alternatives). It stores no library text.
- What the user sees is always computed: resolve(library, resume chain) → resolved resume. This is one pure
  function with table-driven tests. Preview, checks, compare, AI and release all read its result.
- Text is copied in exactly one place: the release snapshot (Pitfall 15).
- Importing an uploaded resume writes to the library, never straight into a resume.

**Warning signs:**
A resume table with a text column for bullets. A "sync from library" button. Two code paths that build the
content of a resume.

**Phase to address:**
Library (IDs), Resumes (selection model and the resolve function). This is the first product work, before any
designer or AI.

**Confidence:** MEDIUM (this is the project's stated core value; the model is proven in the owner's CLI tool).

---

### Pitfall 12: Live inheritance without written merge rules

**What goes wrong:**
A job resume follows its "Tech Lead" parent. The user reorders bullets in the child, then adds a bullet in the
parent. Where does it appear in the child? The user removes a job in the parent that the child reworded. A
resume ends up as its own grandparent. Each case gets an ad hoc answer, and resumes change in ways the user did
not expect, including one that is about to be sent.

**Why it happens:**
"It follows the parent" sounds like one rule. It is a set of merge rules for selection, order, removal,
rewording, settings and languages. They are discovered case by case in UI code.

**How to avoid:**
- Write the merge rules as a short specification before building: for each kind of change in the parent and each
  state of the child, what the child shows. The CLI tool documents its rules; carry them over and adjust.
- Store a child as differences from its parent, not as a copy that is re-synchronised.
- Forbid cycles at write time. Decide what happens when a parent is deleted (the child keeps the resolved
  content as its own) and when a parent is released (nothing changes for the child).
- Define the release boundary exactly. A release is a frozen snapshot. Decide whether the working resume keeps
  following the parent after a release; the owner's answer was "until it is released", so state it in the UI.
- Show origin in the UI ("from Tech Lead"). Before saving a parent edit, show its reach ("this changes 4
  resumes").
- Test the resolve function with generated cases (random trees of edits), not only examples.

**Warning signs:**
Merge behaviour lives in a React component. A bug fix adds an `if` for one case. Nobody can say what a child
shows without running the app.

**Phase to address:**
Resumes. This needs deeper research and a spec at phase planning: it is the hardest part of the model.

**Confidence:** MEDIUM (own analysis of the stated requirements; no external source applies).

---

### Pitfall 13: Per-resume rewordings that go stale without a word

**What goes wrong:**
A bullet was reworded for one resume. Later the library bullet gains a new number. The resume keeps the old
rewording and the old number. Or the opposite: the rewording is dropped and the tailored text is lost.

**Why it happens:**
An override is stored as "new text for item X" with no record of the text it was written against.

**How to avoid:**
- Every rewording records the version (or hash) of the library text it was based on. This is how the CLI tool
  detects a stale override.
- When the base changes, the rewording is marked stale. The user sees the old base, the new base and their
  rewording, and chooses: keep, edit, or drop. Never decide for them.
- A stale rewording is a quality check finding, and can block a release if the owner wants strictness.
- The same rule covers translations of an item and AI rewordings: each records what it was derived from.
- A release freezes the resolved text, so a stale mark never touches a release.

**Warning signs:**
The override table has no base version column. Editing the library gives no notice anywhere.

**Phase to address:**
Resumes (the override record), Library (item versions), Quality checks (the finding).

**Confidence:** MEDIUM (requirement in PROJECT.md; mechanism proven in the CLI tool).

---

### Pitfall 14: Deleting a library item that resumes and releases still use

**What goes wrong:**
One of three things: the delete is blocked by a foreign key and the user cannot clean up; or the delete cascades
and bullets vanish from resumes and from history; or a release loses content.

**Why it happens:**
The database is asked to answer a product question.

**How to avoid:**
- Deleting a library item archives it. Working resumes that use it show "removed from the library" with restore
  or remove. Nothing changes silently.
- Before the delete, show where the item is used.
- Releases never reference library rows (Pitfall 15), so they are untouched.
- Real erasure happens at account deletion and on an explicit "delete permanently", and removes history too
  (Pitfall 25). Keep the two meanings of "delete" apart in code and in the UI.

**Warning signs:**
`ON DELETE CASCADE` from library items to resume selections. A release query that joins the library.

**Phase to address:**
Library (archive semantics), Resumes (the "removed" state), Privacy (permanent erasure).

**Confidence:** MEDIUM (own analysis).

---

### Pitfall 15: Releases that are not really frozen

**What goes wrong:**
A release changes after it was made: through a library edit, a template update, a data migration that rewrites
its content, or an "edit release" shortcut added for a typo.

**Why it happens:**
The release is modelled as a pointer to a resume at a point in time, and "point in time" is not enforced.

**How to avoid:**
- A release row and its files are written once. No update path exists in the code. Add a database guard (a
  trigger or revoked update rights) and an architecture test that fails on any write to release content.
- The snapshot is self-contained (Pitfall 7) and has a schema version. A later change to the snapshot format adds
  a reader for the old version; it does not rewrite old snapshots.
- Fixing a release means making a new release with the next number. A release can be withdrawn or deleted by the
  user, never edited.
- Compare works on snapshots, so two releases compare the same way forever.

**Warning signs:**
A migration touches the release table's content. A request to "just fix the typo in v3".

**Phase to address:**
Versioning.

**Confidence:** MEDIUM (requirement in PROJECT.md; enforcement design is my recommendation).

---

### Pitfall 16: Undo and history designed after the features

**What goes wrong:**
History is added last, as row copies. Undo of a library edit breaks resumes that changed since. Autosave writes a
history entry per keystroke, and the table grows without bound. Two browser tabs overwrite each other. Undo of
an accepted AI proposal brings back an unconfirmed claim with no mark.

**Why it happens:**
"Record every change, look at it, undo it" touches every write in the product. It cannot be bolted on.

**How to avoid:**
- Every change to the library and to a resume is a named command with a recorded inverse, in an append-only
  change log per user. State is stored normally; the log is the history. Decide this in the first Library work.
- Undo is a new change that reverses an old one. It never rewinds the database to a past state. If a later change
  depends on it, say so and refuse or ask.
- Group typing into one entry per editing pause. Give history a size or age policy and state it.
- Use optimistic concurrency on every aggregate (a row version) and show "changed in another window".
- History is personal data: it is exported and erased with the account (Pitfall 25).
- A release is not undoable. Accepting or rejecting an AI proposal is a command like any other, and the
  "unconfirmed" mark is part of the state that undo restores.

**Warning signs:**
A feature ships without a command and an inverse. History rows equal keystrokes. "Last write wins" on save.

**Phase to address:**
Library (the command log starts here), then Versioning (viewing and undo UI). Do not leave it to Versioning.

**Confidence:** MEDIUM (own analysis; the "undo as a new change" rule is standard practice).

---

### AI

### Pitfall 17: A claim the user never approved reaches an export

**What goes wrong:**
The AI rewrites "helped migrate" as "led the migration", or turns "about a third" into "35%". It is accepted as a
wording change. The resume is sent. Or an unconfirmed skill sits in a parent resume, and a child resume built on
it is released.

**Why it happens:**
The rule "unconfirmed content cannot be released or exported" is enforced in the UI, or relies on the model to
say what it invented. A model does not reliably report its own inventions. "Wording" changes can change facts.

**How to avoid:**
- AI output is a structured proposal: operations on item IDs (select, order, reword, add), validated against a
  schema and against the user's own IDs. Free text from the model is never written to the library or a resume.
- "Unconfirmed" is a field on content in the domain model. The release and export paths check it on the resolved
  resume in the domain layer. It follows content through inheritance, copies, translations and undo.
- A deterministic facts check, carried over from the CLI tool, compares each proposal with its source and lists
  every changed or new number, date, company, title and skill. Anything on that list is unconfirmed, whatever
  the model said. Add a list of verbs that raise responsibility ("led", "owned", "managed").
- Confirming is per claim. No "confirm all" button on new facts.
- Test with a fixed set of libraries and postings: assert no new number and no new entity without the mark.

**Warning signs:**
The export endpoint has no check of its own. A proposal is stored as a text blob. Evaluations measure "quality"
and not "invented facts".

**Phase to address:**
AI (proposals, facts check, evaluations), Versioning (the release gate), Resumes (the mark through inheritance).

**Confidence:** MEDIUM (project constraint; fabricated skills are a documented hiring problem per a Greenhouse
report; enforcement design is my recommendation).

---

### Pitfall 18: Generic AI wording

**What goes wrong:**
Every bullet starts with "Spearheaded" or "Leveraged". Resumes from the product sound alike. Hiring managers
notice and mark the candidate down.

**Why it happens:**
A model asked to "improve" text moves toward average polished text. Vendor surveys of hiring managers (TopResume,
CV Genius) report that a third say they spot an AI resume in under 20 seconds, and a fifth to a half say they
would count it against the candidate. The figures are self-reported, but the direction is consistent.

**How to avoid:**
- Wording review proposes the smallest change that fixes a named problem (too long, passive, no result). It
  shows the reason. It does not rewrite everything.
- Keep the user's own words and numbers. Give the model the user's other bullets as the style to match.
- A checked list of worn-out words lowers a proposal's rank; an evaluation counts them.
- Proposals are in the resume's language and regional spelling, not the interface language.

**Warning signs:**
The same opening verbs across test outputs. Accept rate falls. Users undo AI changes.

**Phase to address:**
AI (prompts and evaluations).

**Confidence:** LOW (vendor-commissioned surveys).

---

### Pitfall 19: Prompt injection through a job posting or an uploaded resume

**What goes wrong:**
A pasted or fetched posting holds a line written for the model, not for the reader: it tells the model to drop
its rules and add a skill the user does not have. An uploaded PDF has hidden text of the same kind. The model
follows it. In a worse design, it reveals another user's data or the system prompt.

**Why it happens:**
The posting and the upload are placed in the prompt as if they were trusted. OWASP's list for LLM applications
puts prompt injection first and separates direct from indirect injection. A line in the system prompt telling
the model to ignore injections is not a reliable defence.

**How to avoid:**
- Treat every posting and upload as untrusted data. Mark it as data in the prompt, and keep instructions apart.
- Limit what a wrong answer can do. The model has no tools with side effects. Its output is a schema-checked
  proposal that can only select the user's own items or suggest text, and the user reviews it. With Pitfall 17
  in place, an injected "fact" arrives marked unconfirmed.
- A call contains one user's data only. No shared context, no cross-user examples, no secrets in prompts.
- Never render model output as HTML. New links in a proposal are flagged.
- Show the user the text extracted from an upload before it is used, so hidden text becomes visible.
- Add injection cases to the evaluation set.

**Warning signs:**
The model can call an endpoint. Prompts are built by string concatenation with no data markers. Output is
inserted with `dangerouslySetInnerHTML`.

**Phase to address:**
AI, Import.

**Confidence:** MEDIUM (OWASP LLM Top 10 for 2025, read through several summaries; the primary page was not
fetched).

---

### Pitfall 20: Fetching the link the user gives

**What goes wrong:**
The "paste a job link" field is used to make the server call `http://localhost`, the database host, a cloud
metadata address or an internal admin page, and to read the answer. Separately: the feature fails for most real
links, because job sites need a login or scripts, or block automated requests.

**Why it happens:**
A URL fetch is a few lines of code. Checks on the URL string are bypassed by redirects, by DNS that changes
between check and connect, and by odd IP formats.

**How to avoid:**
- Pasted text is the main path. The link is a convenience that may fail with a clear "paste the text instead".
- The fetcher follows the OWASP guidance: allow only `http` and `https` on standard ports; resolve the host,
  reject private, loopback, link-local and reserved ranges (IPv4 and IPv6, after normalising), then connect to
  the address that was checked; turn off automatic redirects and re-check each one, with a small limit; cap time,
  size and decompressed size; accept only text and HTML; never show the raw response or error to the user.
- Run the fetcher where it cannot reach internal services: its own container on a network without the database.
- Send a clear, honest client name. Respect sites that refuse. Store the posting for that user's private use
  only (copyright and site terms were not researched).

**Warning signs:**
`HttpClient.GetAsync(userUrl)` in a handler. The fetch code shares a network with PostgreSQL. A blocklist of
host names.

**Phase to address:**
AI (posting intake), Platform (network layout).

**Confidence:** MEDIUM (OWASP SSRF cheat sheet through summaries; the site-blocking point is own knowledge).

---

### Pitfall 21: AI cost with no ceiling

**What goes wrong:**
One user, a script, or a retry loop spends a month of margin in a night. A big library is sent whole on every
call, so cost grows with the size of the library. The price was set before anyone knew the cost per action.

**Why it happens:**
Usage is not measured per user from the first call. Limits are checked in the UI. Parallel requests pass a limit
check together.

**How to avoid:**
- From the first AI feature, record every call: user, feature, model, tokens in and out, cost, duration, result.
  The operator view of usage and cost per user is built on this.
- Budgets at three levels: per request (input size, output size), per user per day and per month, and a global
  daily limit that switches AI off and alerts the operator.
- Reserve the allowance before the call in one database transaction, and settle after. A double click or a retry
  with the same key does not spend twice.
- Send only what the task needs (the relevant items, not the whole library). Use the provider's prompt caching
  where the prefix repeats. Use a cheaper model for simple tasks.
- Cap retries. Let the user cancel a running request.
- The free trial is a small fixed allowance, once per verified person (Pitfall 32).

**Warning signs:**
No per-user cost figure exists. Cost per action is unknown when plans are designed. A limit is checked after the
call returns.

**Phase to address:**
AI (metering and budgets in the first AI work), Plans (allowances), Operations (alerts).

**Confidence:** MEDIUM (Stripe and Castle material on AI free-tier abuse; own knowledge for the mechanics).

---

### Pitfall 22: Latency, provider outage and model changes

**What goes wrong:**
Tailoring takes 40 seconds behind a spinner and times out at the proxy. The provider is down and the composer
page fails to load. A model is retired or updated, and tailoring starts to invent numbers again or to answer in
the wrong format.

**Why it happens:**
The AI call is made inside a web request. The product assumes the provider is always there. The model name is a
default alias that moves.

**How to avoid:**
- AI work runs as background jobs with progress and streaming where it helps. Jobs survive a restart and can be
  retried safely.
- The product works fully without AI. AI is an add-on to every screen, never a dependency of it. On an outage:
  a clear message, no charge, no lost work.
- One internal interface to the provider, with the model set per feature in configuration. Pin exact model
  versions. Follow the provider's retirement notices (Anthropic states at least 60 days' notice for public
  models; parameters can be removed with new models too).
- Keep an evaluation set and run it before any model or prompt change: schema valid, IDs valid, no new numbers,
  right language, worn-out words low.
- Timeouts at each layer are set on purpose (proxy, server, client).

**Warning signs:**
An AI call in a request handler. A model name without a version. A prompt change shipped with no evaluation run.

**Phase to address:**
AI, Platform (background jobs).

**Confidence:** MEDIUM (Anthropic's deprecation page; own knowledge for the rest).

---

### Pitfall 23: Prompts with personal data stored where nobody looks

**What goes wrong:**
Whole resumes sit in application logs, traces and an error tracker. The provider keeps prompts for weeks. The
privacy notice says nothing about either. A deletion request cannot be met.

**Why it happens:**
Logging prompts is the natural way to debug AI features. Provider terms are read once, for price.

**How to avoid:**
- Log metadata, not content (Pitfall 21's record). If prompt bodies are kept for debugging, keep them in the
  database, tied to the user, with a short lifetime, included in export and erasure, and named in the privacy
  notice.
- Before choosing the provider, read and record: whether API data trains models (OpenAI and Anthropic both say
  no by default for API data); how long prompts are kept (OpenAI: abuse-monitoring logs up to 30 days by default;
  zero retention needs approval at both, and some features and models are excluded); the data processing
  agreement; where data is processed; the list of sub-processors.
- Send extracted text, not the uploaded file. File endpoints keep files until deleted.
- Name the AI provider as a recipient in the privacy notice. Tell users that AI features send their resume text
  to it, at the point of first use.
- EU AI Act: the transparency duties of Article 50 apply since 2 August 2026. A person must be told they are
  dealing with an AI (the interview feature). The date for marking AI-generated content was reported as
  2 December 2026, with an earlier report of 2 February 2027 for older systems; whether and how it applies to
  text a user edits and approves needs a legal check. Tools used by employers to screen candidates are
  high-risk; a tool a job seeker uses on their own resume appears to be outside that class (not confirmed).

**Warning signs:**
A resume text in a log line. No list of where prompts are stored. The provider was chosen before its data terms
were read.

**Phase to address:**
AI (logging rules, provider choice), Privacy (notice, erasure).

**Confidence:** MEDIUM for provider terms (their own docs via search). LOW for the AI Act details (law-firm notes
that disagree on one date).

---

### Privacy and law

### Pitfall 24: Privacy handled as launch paperwork

**What goes wrong:**
A week before launch, someone asks for the lawful basis, and finds that resumes hold health, religion and union
data, phone numbers of referees who never agreed, and accounts of 15-year-olds.

**Why it happens:**
A resume builder looks harmless. But a resume can reveal special categories of data (GDPR Article 9): a
disability or an illness behind a career gap, religious or political volunteering, union roles, ethnic origin
through a photo or nationality. The ICO has guidance on special category data that is inferred. Processing it
needs an Article 9 condition on top of a lawful basis.

**How to avoid:**
- Write a one-page data map during the first Library work: what is stored, why, on which basis, who receives it,
  how long it is kept. Likely bases: contract for the service; consent for marketing e-mail; legitimate interest
  for security logs. Which Article 9 condition fits user-entered special category data (most likely explicit
  consent) is a question for a lawyer.
- Do not ask for what a resume does not need: no fields for date of birth, marital status, religion or a photo
  by default. Where a market expects them, make them optional and say so.
- Do not analyse or infer from resume content beyond the feature the user asked for.
- Referees are third parties. Suggest "references on request" and do not build a referees feature in v1.
- Set a minimum age in the terms and at sign-up (16 fits most EU states; the GDPR age for consent ranges from 13
  to 16 by country, and US rules protect under-13s). No marketing to children.
- A short risk assessment (DPIA) for AI on resume data is cheap now and hard later.

**Warning signs:**
No document lists the personal data stored. A "date of birth" field appears because a template had a slot.

**Phase to address:**
Privacy, started together with Library and finished before launch. Sign-in (age and terms at sign-up).

**Confidence:** MEDIUM for Article 9 and the ICO guidance. LOW for the choice of condition and the age figure
(own knowledge, needs legal advice).

---

### Pitfall 25: Export and deletion that miss data

**What goes wrong:**
"Delete my account" removes the user row. Left behind: release files in storage, uploaded resumes, the change
log, saved postings, AI call records, e-mail provider logs, and last month's backup. Or the export is a JSON file
without the releases.

**Why it happens:**
Each feature adds a new place for personal data, and nobody adds it to the delete and export code.

**How to avoid:**
- One register of every store of personal data, kept as code (a list the tests can read): tables, file stores,
  logs, caches, processors.
- A test creates a user with every kind of data, deletes the account, and searches every table and every file
  store for the user's ID and marker strings. It fails when a new store is not covered. The same idea checks the
  export.
- Frozen releases are the user's data. They are deleted with the account. "Frozen" protects against change, not
  against the owner's erasure request.
- Backups: state the backup lifetime in the privacy notice; deleted data leaves when the backup expires. Keep a
  list of deleted account IDs (IDs only) to delete again after a restore.
- Records the law requires (invoices and tax records) are kept for their legal period, and mostly sit with the
  merchant of record. Say so in the notice.
- Export gives structured data (JSON) plus the built files. Answer within a month.
- Decide what happens to inactive free accounts (warn, then delete after a stated time).

**Warning signs:**
The delete code has not changed while five features were added. No test proves deletion.

**Phase to address:**
Privacy (export, deletion, the test), with every feature phase adding its stores to the register.

**Confidence:** MEDIUM (GDPR rights are settled; the test design is my recommendation).

---

### Pitfall 26: Processors, transfers, breach duties and cookies left open

**What goes wrong:**
There is no data processing agreement with the AI, e-mail or hosting provider. Data goes to the US on a framework
that a court may strike down. A breach is found and nobody knows the 72-hour duty. An analytics script is added
and the site now needs a consent banner it does not have.

**Why it happens:**
Each is small, and each belongs to no feature.

**How to avoid:**
- Agreements: a data processing agreement with every processor (AI, e-mail, hosting, error tracking). A merchant
  of record usually acts as its own controller for payment data; check its terms. List recipients in the privacy
  notice.
- Transfers: the EU–US Data Privacy Framework was upheld by the General Court in September 2025, and an appeal
  is pending at the Court of Justice (case C-703/25 P). Use providers that also offer standard contractual
  clauses. Hosting in the EU keeps things simpler.
- Representatives: an operator with no establishment in the EU or the UK may need a representative there
  (Article 27 in both laws; exemptions are narrow). This depends on where the operator is established.
- UK: since 19 June 2026 a controller must offer a way to complain and acknowledge a complaint within 30 days.
- Breach: write a one-page runbook. GDPR and UK GDPR: notify the authority within 72 hours where there is a
  risk, and the people affected where the risk is high. US states and Canada have their own notice laws, which
  apply regardless of company size.
- Cookies: with only strictly necessary cookies (session, security, language) no consent banner is needed in
  the EU or the UK. Keep it that way at launch: self-host fonts and scripts, no advertising tags, no third-party
  analytics. The UK now exempts some analytics cookies; the EU does not, and its reform of cookie rules was
  still in negotiation in late 2026.
- US state privacy laws: most apply above thresholds a new product will not meet. Texas and Nebraska have no
  volume threshold but exempt small businesses. Offering access and deletion to every user, everywhere, covers
  the common core.
- Canada: PIPEDA applies to commercial activity of any size, Quebec has its own law, and commercial e-mail needs
  consent (not researched in this session).
- Accessibility: the European Accessibility Act applies since 28 June 2025 to consumer e-commerce services. A
  microenterprise exemption exists for services (under 10 people and €2M). Do not plan around it: build to WCAG
  2.1 AA from the first screens.

**Warning signs:**
A third-party script tag in `index.html`. A provider with no signed agreement. Nobody can name who to notify
after a breach.

**Phase to address:**
Privacy, Operations (runbook), Platform (no third-party scripts as a frontend rule).

**Confidence:** MEDIUM for the framework appeal, the UK complaints duty and the Accessibility Act date. LOW for
the representative, US state and Canada details.

---

### Payments

### Pitfall 27: Handling tax yourself, and asking the provider late

**What goes wrong:**
The product sells to consumers in 30 countries and dozens of US states. Each sale may create a duty to register,
charge, file and keep evidence. Or: the chosen provider reviews the business at the end and refuses, or takes
weeks, and the launch date slips.

**Why it happens:**
"Add Stripe" hides the tax work. For digital services sold to consumers, a seller from outside the EU owes VAT
from the first sale (no threshold; a one-stop scheme exists). The UK has no threshold for overseas sellers.
Canada asks non-resident sellers to register above CAD 30,000. US states have their own rules on thresholds and
on whether software as a service is taxed. Provider approval is treated as a formality.

**How to avoid:**
- Use a merchant of record, which sells to the customer and handles tax, invoices and much of the chargeback
  work. Options seen in late 2026: Paddle; Stripe Managed Payments (about 3.5% on top of Stripe's fees; digital
  products only; business must be in a supported country; eligibility is reviewed; works with hosted checkout);
  Polar. Lemon Squeezy is being folded into Stripe. Check current fees on the vendors' pages.
- Know the costs of that choice: about 5% plus a fixed fee per sale; less control over checkout; the provider's
  name on the card statement (tell users, or they dispute the charge); the provider's own refund and risk rules;
  moving later is hard because cards stay with the provider.
- Choose the provider family before the payment emulation is designed (Pitfall 28). Apply for the account well
  before the Payments work: approval needs a live site with terms, a privacy notice, a refund policy and prices.
  Ask directly whether an AI resume product is accepted.
- Prices: decide tax-inclusive or tax-exclusive display per market (EU and UK consumers expect the price with
  VAT; US prices are shown without tax).

**Warning signs:**
The plan says "integrate Stripe" with no word on tax. The provider is contacted in the last phase. Prices are
stored as one number with no currency or tax mode.

**Phase to address:**
Plans (provider family chosen, price model), Payments (integration). The account application is an Operations
task that starts during Plans.

**Confidence:** MEDIUM for Stripe Managed Payments (its own docs) and the tax outline (several tax guides). LOW
for fee figures of the other providers.

---

### Pitfall 28: A payment emulation that models only the happy path

**What goes wrong:**
The emulation is "click pay, redirect, success". Plans and limits are built on it. Then the real provider
arrives with events that come late, twice and out of order; payments that fail three days later; refunds;
disputes; plan changes mid-period; a user who returns from checkout before the confirmation arrives. The
subscription model has no state for any of this. The "last phase" becomes a rewrite of the plans code.

**Why it happens:**
An emulation is built to unblock testing of the paywall, so it does the least. The real shape of payments is
asynchronous and owned by the provider.

**How to avoid:**
- Build the emulation as a fake provider behind the same internal interface the real one will use. It has the
  real shape: a hosted checkout page on a separate route, a redirect back, and signed events delivered later to
  the same webhook endpoint the real provider will call.
- The fake sends events with random delay, sometimes twice, sometimes out of order. A test mode makes this
  deterministic.
- Give it an operator page that can cause every case: payment failed, past due, recovered, cancelled at period
  end, cancelled now, refunded, disputed, trial ended, plan changed, card expired.
- Model the product's own subscription states from the target provider's lifecycle, not from the emulation.
  That is why the provider family is chosen first (Pitfall 27).
- Entitlements (what the user may do) are computed from the product's own subscription record, which only
  provider events change. Feature code asks "may this user do X", never "has this user paid".
- The emulation cannot run in production: a configuration guard, a startup check that fails, and a test.
- Keep in mind what an emulation cannot test: whether people pay. It tests mechanics, not the price.

**Warning signs:**
The emulation sets `IsPaid = true` in the same request. No webhook endpoint exists before the Payments work.
There is no "past due" state. Feature code reads the plan name.

**Phase to address:**
Plans (the emulation and the entitlement model). Payments then swaps the adapter. Flag for deeper research at
phase planning: the state model must be drawn from the chosen provider's documentation.

**Confidence:** MEDIUM (provider behaviour verified in Stripe's webhook documentation; the emulation design is my
recommendation).

---

### Pitfall 29: Webhooks and entitlement drift

**What goes wrong:**
A user pays and stays on the free plan. A user cancels and keeps paid features for months. A refund event is
processed before the payment event and is lost. The same event grants an allowance twice.

**Why it happens:**
Stripe's documentation states it plainly: events are not guaranteed to arrive in the order they were created;
the same event can arrive more than once; delivery is retried for up to three days; the endpoint should answer
with a 2xx quickly, before complex work; signatures carry a timestamp with a default tolerance of five minutes.
Other providers behave alike.

**How to avoid:**
- Verify the signature on the raw request body. In ASP.NET Core, read the raw body before any model binding.
- Store every event in an inbox table keyed by the provider's event ID, answer 2xx, and process from the table
  in a worker. A repeated ID is ignored.
- Never trust order. On each event, load the current object from the provider (or compare the provider's own
  version or timestamp) and write that state.
- A daily job compares every active subscription with the provider and fixes differences. A "refresh my plan"
  button does the same for one user.
- After checkout, the return page waits for the event with a visible "confirming your payment" state.
- Decide access rules per state on purpose: a grace period for past due; access until period end after
  cancelling; what a refund and a dispute remove. Keep the user's data in every case.
- Keep the server clock synchronised. Alert on failed deliveries.

**Warning signs:**
Business logic inside the webhook handler. No table of processed event IDs. Support tickets "I paid but…".

**Phase to address:**
Plans (inbox, states and reconciliation built against the fake provider), Payments (real signatures and the
daily job against the real API).

**Confidence:** MEDIUM (read in Stripe's webhook documentation).

---

### Pitfall 30: Cancellation and renewal rules differ by market and are moving

**What goes wrong:**
Cancelling needs an e-mail to support. The renewal price is in small print. There is no way to withdraw within 14
days in the EU. A regulator, a card network or a wave of disputes follows.

**Why it happens:**
The rules changed several times in 2025 and 2026, and they differ:
- **EU:** since 19 June 2026 an online trader must offer a withdrawal function (a clearly labelled button, a
  confirmation step, an acknowledgement on a durable medium such as e-mail), available through the withdrawal
  period, wherever the consumer has a right of withdrawal. Member states applied it unevenly.
- **UK:** the subscription rules of the Digital Markets, Competition and Consumers Act are reported to start in
  January 2027 (earlier reports said spring 2027); secondary rules were still pending in October 2026. They
  bring a 14-day cooling-off period at the start and at some renewals, reminder notices and easy exit.
- **US:** the FTC's "click-to-cancel" rule was struck down in July 2025 and withdrawn in February 2026. A new
  rulemaking opened in March 2026; its stage after April 2026 was not confirmed. The older federal law (ROSCA)
  and state laws still apply. California's renewal law, as amended from 1 July 2025, requires easy online
  cancellation and adds notice duties.

**How to avoid:**
- Build to the strictest common shape, once: cancel inside the account in two clicks, in the same place where
  the user signed up; no questions that block; a confirmation e-mail; the price, the period and the renewal date
  shown beside the pay button; a separate, clear consent to automatic renewal; a reminder e-mail before each
  renewal and before a trial ends; a visible way to withdraw within 14 days, with a refund rule.
- Check with the merchant of record which of these it provides and which stay with the product. How the EU
  withdrawal function is split between a merchant of record and the product's own site was not verified.
- Whether a subscription to this product is a "digital service" (the right to withdraw stays for 14 days) or
  "digital content" (it can be waived at purchase) decides the refund rule. Ask a lawyer.
- Consider plans that fit job seekers and lower the stakes: a pass for a fixed time that does not renew.

**Warning signs:**
"Contact us to cancel". A trial price without the following price beside it. No e-mail before renewal.

**Phase to address:**
Plans (flows and texts, tested on the emulation), Payments (provider settings), Privacy and legal texts.

**Confidence:** MEDIUM (Federal Register notices and several law-firm notes per rule). Dates for the UK regime
and the stage of the FTC rulemaking need a fresh check before launch.

---

### Pitfall 31: The paywall that surprises the user at download

**What goes wrong:**
A user spends 40 minutes on a resume and learns at the download button that it costs money. They feel tricked.
Reviews say "scam". Some pay, then dispute the charge.

**Why it happens:**
It converts in the short run, and it is the norm among resume builders. Public reviews of several of them repeat
the same complaints: "free" until download, a cheap trial that renews at a much higher price, hard cancelling. A
US law firm was collecting such cases in 2026; no enforcement order against a resume builder was found. Card
networks act on disputes: Visa's "excessive" threshold fell to 1.5% in April 2026 (with a minimum volume), and a
merchant of record can close an account long before that.

**How to avoid:**
- Say what is free and what is paid before the user invests time: on the landing page, at sign-up, and beside
  each paid control inside the editor (a small mark, not a wall at the end).
- The free plan gives a real result, including a download of the user's own resume. Pay for what costs money or
  adds clear value (AI, more resumes, releases and history, extra outputs). The exact split is the pricing
  research's subject; the rule here is "no first surprise at download".
- Never hold the user's data hostage: export of their own content stays available after a plan ends.
- No low-price trial that turns into a high recurring price without a plain statement and a reminder.
- This honesty is also a way to stand apart in this market.

**Warning signs:**
The first mention of price is in the download dialog. A test user cannot say what is free after five minutes.

**Phase to address:**
Plans (paywall placement and texts), tested with the emulation.

**Confidence:** MEDIUM for the complaint pattern (many public reviews; unverified individually). MEDIUM for the
Visa threshold (two payment-industry sources).

---

### Pitfall 32: Abuse of the free tier and the AI trial

**What goes wrong:**
A script creates hundreds of accounts with disposable addresses and uses the AI trial on each. Or one person
makes a new account for every tailored resume. AI cost rises with no income.

**Why it happens:**
An e-mail address costs nothing. For AI products, each trial has a direct cost in tokens.

**How to avoid:**
- No AI call before the e-mail address is verified.
- The trial is a small fixed allowance, once per person. For trial eligibility, compare normalised addresses
  (plus-tags, and dots at providers that ignore them) and block known disposable domains. Do not block free
  mail providers.
- Rate-limit sign-ups by IP address and network. Add a bot check at sign-up that needs no third-party cookie.
- The global daily AI budget (Pitfall 21) is the last line: abuse then costs a bounded amount.
- Add stronger steps only if abuse shows up: a payment method for the trial is the strongest and costs the most
  sign-ups.
- Watch for refund abuse too: subscribe, export everything, ask for a refund.

**Warning signs:**
Many sign-ups from one network. AI cost per free user climbs. Accounts that only ever call the AI.

**Phase to address:**
Sign-in (verification, rate limits, bot check), AI (budgets), Plans (trial rules).

**Confidence:** MEDIUM (Stripe and Castle guidance; both are vendors).

---

### Built-in sign-in

### Pitfall 33: Weak defaults and hand-made account flows

**What goes wrong:**
Password hashing is written by hand or left at an old default. The sign-up form says "this e-mail is already
registered". A reset link is used up by a mail scanner before the user clicks. A reset does not end other
sessions. A reset link points to an attacker's host.

**Why it happens:**
Built-in sign-in is taken as "simple CRUD". The framework's ready-made endpoints are used as they are.

**How to avoid:**
- Use ASP.NET Core Identity's managers for users, tokens and sign-in. It runs in the product and needs no cloud
  service. Write the HTTP endpoints yourself on top of it, to fit the contract and to control every answer. The
  ready-made endpoint group returns a "duplicate user name" error on sign-up, which reveals who has an account.
- Hashing: Identity's default is PBKDF2 with 100,000 iterations. OWASP's current figures are Argon2id (19 MiB,
  2 iterations) first, or PBKDF2 with 600,000 iterations (SHA-256) or 220,000 (SHA-512). Raise the setting or
  plug in Argon2id, and rehash at next sign-in.
- No enumeration: sign-up, sign-in, reset and "send again" answer the same way whether or not the account
  exists. An existing address gets an e-mail saying "you already have an account". Keep response times similar.
- Tokens are single-use and short-lived. Opening the link shows a page; only the form post uses the token, so a
  scanner cannot spend it. A password change ends all other sessions and cancels open tokens.
- Links are built from the configured public address, never from the request's Host header.
- Changing the e-mail address needs confirmation at the new address and a notice to the old one.
- Passwords: length over composition rules; allow long passphrases and paste; lock out after repeated failures
  with a delay, not forever.
- Decide early whether sign-in with Google or others is offered. Adding it later needs rules for linking
  accounts by e-mail, which is where takeovers happen. Passkeys exist in .NET 10 Identity and can come later.

**Warning signs:**
A different message for a known and an unknown e-mail. A token consumed by a GET request. `Request.Host` in a
mail template.

**Phase to address:**
Sign-in.

**Confidence:** MEDIUM (OWASP cheat sheet read directly; Microsoft Learn for the Identity default; the ASP.NET
Core test source for the duplicate-user answer). The mail-scanner point is own knowledge.

---

### Pitfall 34: SPA sessions, cross-site requests and lost keys

**What goes wrong:**
A token sits in `localStorage`, where any script injection can read it. Or a cookie is used with no defence
against cross-site requests. Or every deployment signs everyone out and breaks every open reset link. Or the
rate limiter sees one IP address for all users and blocks them all.

**Why it happens:**
Token examples for SPAs are everywhere. In a container, ASP.NET Core's Data Protection keys live in memory or in
the container's file system unless told otherwise, and those keys protect the sign-in cookie and the tokens.
Behind a reverse proxy the app sees the proxy's address.

**How to avoid:**
- The session is a cookie: HttpOnly, Secure, SameSite. Microsoft's guidance for securing an API backend for
  SPAs supports cookies and leaves token safety to the developer.
- Serve the SPA and the API from one site through the reverse proxy. Then no cross-origin setup is needed and
  the cookie is first-party.
- Against cross-site requests: SameSite, plus a check on every state-changing request (an anti-forgery token or
  a required custom header with an Origin check). API calls get 401, never a redirect to a login page.
- Persist the Data Protection keys in a volume or in the database, give the app a fixed application name, and
  back the keys up. With two instances, both must share them.
- Configure forwarded headers for the known proxy only, so the app sees the real scheme and client address.
- Rate limits: sign-in per account and per address; reset, sign-up and "send again" (otherwise the product is a
  tool for flooding someone's inbox); AI and build endpoints per user.
- Sessions can be ended: "sign out everywhere", and automatically on password change.

**Warning signs:**
`localStorage.setItem("token"…)`. Users signed out after each deploy. A log line saying keys are not persisted.
All requests logged with the proxy's address.

**Phase to address:**
Sign-in, Platform (key storage, proxy headers).

**Confidence:** MEDIUM (Microsoft Learn on Identity for SPAs, anti-forgery and Data Protection key storage).

---

### Uploaded files

### Pitfall 35: Parsing an untrusted PDF or DOCX inside the API process

**What goes wrong:**
A 40 KB DOCX expands to gigabytes and the API runs out of memory. An XML part pulls in an external entity. A PDF
hits a parser bug. A scanned PDF yields no text and the import "succeeds" with an empty library. The stored file
is later served from the app's own origin and runs as a page.

**Why it happens:**
A DOCX is a ZIP archive of XML parts, so it brings ZIP and XML attacks with it. PDF parsers are large and have a
history of flaws. Upload checks stop at the extension and the declared content type, which the sender controls.

**How to avoid:**
- Limits first: a size cap (a few megabytes), PDF and DOCX only, checked by extension, by file signature and by
  actually opening the file. Reject macro-enabled and encrypted files.
- For DOCX: caps on the number of entries, on each entry's uncompressed size, on the total and on the
  compression ratio; XML readers with DTD processing prohibited; never resolve external relationships.
- Parse in a separate worker container with limits on memory, CPU and time, and no network. A crash there is a
  failed import, not an outage.
- Detect "no text layer" and say so plainly, instead of importing nothing.
- Store uploads outside any web root, under a random name, in a per-user area. Serve them, if ever, as a
  download with `Content-Disposition: attachment` and `nosniff`. Never use the original file name in a path.
- Keep the original only as long as the import needs it, then delete it (less data to protect and to erase).
- The extracted text goes to the AI as untrusted data (Pitfall 19), and the user reviews it first.
- If photos are ever accepted: re-encode them and strip metadata such as location.

**Warning signs:**
`ZipArchive` opened on the request stream in a controller. No test with a ZIP bomb. Uploaded files in a folder
the web server can serve.

**Phase to address:**
Import, Platform (worker container and file storage).

**Confidence:** MEDIUM (OWASP File Upload and XXE cheat sheets; vendor notes on document parsers).

---

### Multi-user isolation

### Pitfall 36: Another user's resume through an ID in a URL

**What goes wrong:**
`GET /resumes/{id}` checks that the caller is signed in, not that the resume is theirs. Or the top-level check
is right, and a nested ID is not: a resume is derived from another user's resume, or selects another user's
library item, or a download link for a release file works for anyone who has it.

**Why it happens:**
Ownership is checked by hand in each handler, and one is forgotten. This product has many nested references,
which multiplies the places.

**How to avoid:**
- Every user-owned row carries the owner's ID. Access goes through one layer that always filters by the current
  user (a global query filter in the data layer), so a handler cannot forget. Consider PostgreSQL row-level
  security as a second layer; it adds per-transaction setup, so decide at phase planning.
- Every ID that arrives in a request is resolved through that layer: the resume, the parent, each item, the
  posting, the release, the job.
- A foreign ID answers 404, the same as a missing one.
- A test reads the API contract and, for every endpoint that takes an ID, calls it as user B with user A's ID and
  expects 404. A new endpoint is covered without anyone remembering. This fits the repository's rule that rules
  are enforced by tools.
- Files are served through the API with the same check, or by short-lived signed links. Responses with user data
  carry `Cache-Control: private, no-store`.
- Background jobs carry the user ID and re-check it. Results are fetched by job ID plus owner.
- The operator's view of usage and cost shows no resume content by default, and operator access is logged.
- Use non-guessable IDs, but never rely on them.

**Warning signs:**
A query by ID with no owner condition. A handler that loads a parent or an item by ID directly. A public file
URL.

**Phase to address:**
Platform or Sign-in (the access layer and the contract test exist before the first owned entity), then every
feature phase.

**Confidence:** MEDIUM (broken access control is the best-known web flaw; the test design is my recommendation).

---

### Internationalization

### Pitfall 37: Three locales treated as one

**What goes wrong:**
A user with a Spanish interface builds an English resume for a US employer. The section headings come out in
Spanish, the dates as "mar. 2021", the paper as A4. Or the reverse for a Spanish resume made in an English
interface.

**Why it happens:**
There is one "language" setting. In this product there are three separate things: the interface language, the
language of a resume's content, and the conventions of the market the resume is for (paper size, date format,
section names, whether a photo is usual).

**How to avoid:**
- A resume has its own content language and its own market. Template labels, date formats and paper size come
  from the resume, never from the interface.
- The library can hold an item in several languages. A resume in one language uses only that language. A missing
  translation is shown as missing and blocks or flags the build; it never falls back silently to another
  language.
- A translation records the text it was made from, and goes stale like a rewording (Pitfall 13).
- AI proposals, spell checking and lint messages about content use the resume's language.

**Warning signs:**
A single `locale` on the user. Template labels read from the interface's translation files.

**Phase to address:**
Library (items in several languages), Resumes (language and market per resume), Languages.

**Confidence:** MEDIUM (own analysis of the stated requirements).

---

### Pitfall 38: Text built in code

**What goes wrong:**
"You have " + n + " resumes" reads wrong in Spanish. A button overflows because Spanish is longer. Validation
errors, e-mails, lint findings and AI answers arrive in English for a Spanish user, because they are produced on
the server.

**Why it happens:**
The frontend is made translatable and the rest is forgotten. Concatenation works in English.

**How to avoid:**
- Every sentence is one message with placeholders, in a format that handles plurals and gender (ICU
  MessageFormat). No sentence is assembled from parts.
- The server returns codes and values. The client turns them into text. E-mails are templates per language, sent
  in the user's language.
- Enforce by tools: a lint rule against literal text in components; a test that the English and Spanish files
  have the same keys; a pseudo-locale with long, accented text in browser tests to catch overflow and missed
  strings.
- Decide the Spanish variant (neutral or regional) and the form of address once, and keep a short glossary.
  Product words such as "release" and "library" need agreed translations.
- Template labels live in translation files too, keyed by resume language.

**Warning signs:**
A `+` between a translated string and a variable. An English error from the API in a Spanish screen. Keys
present in one language file only.

**Phase to address:**
Languages, set up before the first real screen so no text is ever hard-coded; the rule then holds in every phase.

**Confidence:** MEDIUM (standard internationalization practice; own knowledge).

---

### Pitfall 39: Dates, names and spelling per language

**What goes wrong:**
"March 2021" is stored as a timestamp and shows as "February 2021" for a user west of Greenwich. "Present" stays
in English in a Spanish resume. A person with two surnames, or one name, does not fit "first name, last name".
The spell checker flags "Kubernetes", every company name and half of a Spanish resume that uses English terms.

**Why it happens:**
Resume dates are not moments in time. Names do not follow one pattern. Spell checking is treated as one switch.

**How to avoid:**
- Store resume dates as what they are: a year, or a year and a month, or "current". No time zone, no day.
  Format them by the resume's market. Computing years of experience must handle overlaps and open ends, and is
  frozen in a release (Pitfall 7).
- One display-name field, with optional parts. No rule that a name has two parts.
- Spell check uses a dictionary for the resume's language and variant (US or British English; Spanish), plus a
  personal word list per user, seeded with the companies, tools and skills from their own library. Check the
  licences of dictionaries before bundling them.
- For right-to-left languages later: use logical CSS properties (start and end, not left and right) in the
  interface from the start, and keep "left" and "right" out of template code.

**Warning signs:**
A `timestamp` column for a job's start. A month that shifts by one. A spell check with hundreds of findings on a
normal technical resume.

**Phase to address:**
Library (date and name types), Quality checks (spelling), Languages.

**Confidence:** MEDIUM for dates and names (own knowledge, common failures). LOW for dictionary licences (not
researched).

---

### Product and scope

### Pitfall 40: The designer and the templates before the content model

**What goes wrong:**
Months go into template settings, a colour picker and ten templates. The library, inheritance and releases, the
part no competitor has, are thin. Each template then has to be reworked when the content model changes.

**Why it happens:**
Design work is visible and pleasant to demo. The content model is invisible.

**How to avoid:**
- Order of work: library → resumes and inheritance → one plain template with PDF and DOCX → releases. Template
  settings come after that. The owner named "one library, many resumes" as the one thing that must work.
- Launch with two or three templates that pass every check. Each template multiplies the test matrix (Pitfall
  8), the outputs and the languages.
- A template is data plus rules in a fixed format, so adding one later is cheap.

**Warning signs:**
A roadmap where "templates" comes before "derive a resume". A fourth template with no fixtures.

**Phase to address:**
Roadmap ordering; Templates is a late phase by design.

**Confidence:** MEDIUM (own judgement, based on PROJECT.md).

---

### Pitfall 41: The expert model shows through the simple interface

**What goes wrong:**
A job seeker meets "composition", "override", "manifest", "tags", "pin" and a version like 1.2.0. Or the simple
mode hides so much that a derived resume changes "by itself" when the parent is edited, and the user thinks it
is a bug. Or users never press "release", so the promise of "an exact copy of every resume sent" quietly fails.

**Why it happens:**
The model comes from a command-line tool made by a developer for a developer. Its words and steps are natural to
its author.

**How to avoid:**
- Rename for people: resume, "based on", "changed for this resume", "saved version". Test the words with someone
  who is not a developer.
- Inheritance is core even in simple mode, so explain it where it acts: "Based on Tech Lead. Changes there
  appear here." Show what is inherited and what was changed here.
- Make releasing the natural act. Downloading or marking "sent" creates the saved version, with a name the user
  can add. Version numbers are simple (v1, v2).
- Advanced features (tags, rules, alternatives, fragments, computed values) are off until switched on, and are
  built after the simple path is complete. Check that a resume made with advanced features still reads sensibly
  when they are switched off.

**Warning signs:**
A word from the CLI tool's docs in a screen. A test user asks "why did this change?". Few releases per download
in usage data.

**Phase to address:**
Resumes (wording, the inheritance cues), Versioning (release on download), with a UI design pass per phase.

**Confidence:** MEDIUM (own judgement).

---

### Pitfall 42: Onboarding that asks for everything, and a first version that is too large

**What goes wrong:**
The product needs a filled library before the first resume. New users face a long form and leave. Separately:
v1 holds the library, inheritance, rules, releases, compare, undo, four AI features, a match score, checks, a
tracker, cover letters, plans, payments and two languages. It does not ship.

**Why it happens:**
"One library, many resumes" pays off at the second resume, but the cost is paid before the first. And every
item on the list was asked for.

**How to avoid:**
- Time to the first downloadable resume is a measured goal (minutes). Three ways in: import an existing resume;
  type one job and get a resume at once; start from sample content. The library fills as a side effect.
- Import uses AI, and AI is paid. Decide on purpose that the free trial covers the first import, or build a
  non-AI import that is good enough. This is a pricing and onboarding decision to settle together.
- Ask only for a name and one job before showing a preview. Ask for the rest when it is needed.
- Slice the build so that a complete, narrow product exists early (library → resume → PDF → sign-in), and widen
  from there. Decide a launch line inside the requirements: candidates to place after the first public version
  are cover letters, rule-based selection, fragments and computed values, the AI interview, and library content
  in several languages. The owner decides; the point is that the line is drawn before work starts.
- Job seekers come and go: many leave once hired. Plan for returning users (data kept, easy restart).

**Warning signs:**
A sign-up flow with more than one screen before any preview. No phase ends with something a stranger could use.

**Phase to address:**
Requirements and roadmap (the launch line), Library and Import (the first-run path), Plans (trial covers import).

**Confidence:** MEDIUM (own judgement; activation-before-setup is common product practice).

---

### Operations for a self-hosted Docker deployment

### Pitfall 43: Backups that were never restored

**What goes wrong:**
The disk fails. The "backup" was the database volume on the same disk. Or a dump exists, but the release files
and the Data Protection keys were not in it. Or a PostgreSQL image update starts with an empty database.

**Why it happens:**
A compose file with a named volume feels durable. Restoring is never practised. The official PostgreSQL image
changed its data path in version 18: the volume is now `/var/lib/postgresql`, and a mount at the old
`/var/lib/postgresql/data` path fails or does not persist.

**How to avoid:**
- Scheduled logical dumps of PostgreSQL, copied off the host, encrypted (they hold personal data), with a stated
  lifetime that matches the privacy notice.
- Back up, as one set: the database, the file store (release files, uploads) and the Data Protection keys. A
  release row without its file is a broken promise.
- Restore to a fresh machine on a schedule, and write the steps down. An alert fires when the newest backup is
  too old.
- Pin the PostgreSQL major version in the compose file. A major upgrade is a planned task with its own steps.
  Use the volume path that matches the pinned version.
- Decide where built files live: a volume or an S3-compatible store. Large files in database rows bloat dumps.

**Warning signs:**
`postgres:latest`. No restore has ever been run. Backups on the same host.

**Phase to address:**
Platform (compose layout, storage choice), Operations (backup, restore test, alerts) before launch.

**Confidence:** MEDIUM (Docker Hub image notes and the image's issue tracker for the path change; the rest is
standard practice).

---

### Pitfall 44: Migrations, secrets and open ports

**What goes wrong:**
The app migrates the database at startup; two instances race, or a long migration blocks sign-in. A real key is
committed to a public repository. The production database listens on the internet with the default password. The
payment emulation is switched on in production.

**Why it happens:**
One compose file serves development and production. Defaults that are fine on a laptop are dangerous on a
server.

**How to avoid:**
- Migrations run as a separate one-off step before the app starts, after a backup. Changes that remove or
  rename are split into steps so the old and new app versions both work during a deploy.
- The repository is public. No secret in it, ever: an ignored `.env` file or Docker secrets on the server, a
  committed example file with empty values, and secret scanning in CI.
- Separate development and production compose files. Production has no default passwords, publishes only the
  reverse proxy's ports, and keeps the database, the renderer and the workers on internal networks. Docker's
  published ports can bypass a host firewall (not checked in this session), so do not publish what must stay
  private.
- A startup check refuses to run production with development switches: the payment emulation, the fake mail
  sink, debug endpoints.
- Keys for the AI and payment providers and the webhook secret can be rotated without a rebuild.

**Warning signs:**
`ports: "5432:5432"` in the production file. A key in git history. `Database.Migrate()` in `Program.cs`.

**Phase to address:**
Platform (compose files, secret handling, startup checks), Operations.

**Confidence:** MEDIUM (standard practice; own knowledge).

---

### Pitfall 45: Account e-mail that lands in spam

**What goes wrong:**
The verification e-mail never arrives. The user cannot sign in, or cannot reset a password. With built-in
sign-in, e-mail is the only way back into an account.

**Why it happens:**
Mail is sent straight from the server's address, or from a new domain with no authentication records. Google and
Yahoo require SPF or DKIM from every sender, and both plus DMARC from bulk senders; Microsoft rejects mail from
large senders that fail them.

**How to avoid:**
- Send through a transactional e-mail service over a standard protocol (SMTP or an API behind an interface), so
  the product still runs on any host. Sign an agreement with it: it processes personal data.
- Set SPF, DKIM and DMARC on the sending domain, with the visible From address on that domain. Use a subdomain
  for account mail and keep any marketing mail on another.
- Handle bounces and complaints: stop sending to addresses that fail.
- Limit "send again" (Pitfall 34). Never put resume content in an e-mail.
- In development, a local mail catcher container in the compose file.
- Test delivery to the large mailbox providers before launch, and watch delivery after.

**Warning signs:**
"I did not get the e-mail" in support. Mail sent from the app container on port 25. No DMARC record.

**Phase to address:**
Sign-in (mail interface, templates), Operations (domain records, provider, delivery checks).

**Confidence:** MEDIUM (several e-mail industry sources agree on the provider requirements).

---

### Pitfall 46: Running blind on one host

**What goes wrong:**
The disk fills with container logs and the database stops. Webhooks fail for two days and nobody knows. A deploy
kills ten running AI jobs and builds. Logs hold resume text and e-mail addresses.

**Why it happens:**
A self-hosted compose stack has no monitoring unless someone adds it. A single host has no spare.

**How to avoid:**
- Health checks for every container, and one outside check of the public address.
- Structured logs with size limits and rotation set in the compose file. A rule, checked by tests where
  possible: no resume text, prompt, e-mail address or token in logs.
- Alerts on: disk space, backup age, failed webhooks, queue length, AI spend, error rate, certificate expiry.
- Background work (AI jobs, builds, webhook processing, mail) is stored in PostgreSQL and survives a restart.
  Jobs are safe to run twice. The app shuts down gracefully.
- Automatic TLS at the reverse proxy. Server time kept in sync.
- Limits on memory and CPU for each container, so the renderer or a parser cannot starve the database.
- An error tracker that is self-hosted, or covered by an agreement and scrubbed of personal data.

**Warning signs:**
No alert has ever fired. `docker logs` is the monitoring. A job queue held in memory.

**Phase to address:**
Platform (jobs in the database, log rules, limits), Operations (alerts, checks) before launch.

**Confidence:** MEDIUM (standard practice; own knowledge).

---

## Technical Debt Patterns

Shortcuts that seem reasonable but create long-term problems.

| Shortcut | Immediate Benefit | Long-term Cost | When Acceptable |
|----------|-------------------|----------------|-----------------|
| Copy library text into each resume | Simple tables, simple editor | Drift between copies; the core value is lost; no clean migration back | Never |
| HTML preview in the browser, separate server renderer | Instant preview | Preview and file differ for ever (Pitfall 5) | Never as the final preview; fine for a throwaway spike |
| Rebuild a release on demand, store no files | Less storage | Old releases change with every renderer, font or template update | Never |
| Ownership checked by hand in each handler | No shared layer to build | One missed check exposes a user's resume | Never |
| AI calls inside the web request | No job system | Timeouts, lost work on deploy, no retry, no cancel | Only in the first AI spike |
| No per-call AI usage record | Faster first feature | Cost per user unknown; pricing is a guess; no budget possible | Never |
| Payment emulation that flips a flag | Paywall testable in a day | Subscription model rewritten when the real provider arrives | Never; build the fake provider instead |
| Free numbers and colours in template settings | Flexible designer quickly | Endless broken layouts; no test can cover them | Never; use scales and checked palettes |
| History as copies of rows, added late | No command model up front | Undo breaks dependents; unbounded growth | Never; decide the change log in the first Library work |
| Hard-coded English text "for now" | Faster screens | Every screen reworked; missed strings in production | Never; the lint rule exists from the first screen |
| Many templates at launch | Looks rich | Test matrix and upkeep grow with each one | Two or three only, until checks are automated |
| Migrate the database at app startup | One less deploy step | Races and blocked startups with more than one instance | Development only |
| Store uploaded resumes for ever | Re-import later | More personal data to protect, export and erase | Only with a stated lifetime |
| One compose file for development and production | Less to maintain | Development defaults reach production | Never |
| Log full prompts for debugging | Easy debugging | Personal data in logs; erasure impossible | Only in a store that is tied to the user, short-lived and erasable |

## Integration Gotchas

Common mistakes when connecting to external services.

| Integration | Common Mistake | Correct Approach |
|-------------|----------------|------------------|
| AI provider | Model alias that moves; no version pin | Pin the exact model per feature in configuration; run the evaluation set before a change; watch retirement notices |
| AI provider | Uploading the user's file to a file endpoint | Extract text locally and send text; file endpoints keep files until deleted |
| AI provider | Trusting model output as text to store | Schema-checked proposals on the user's own IDs; the domain marks new facts unconfirmed |
| AI provider | Reading data terms after integration | Record retention, training use, agreement and region before choosing |
| Payment provider | Treating events as ordered and unique | Inbox table by event ID; load current state from the provider; daily reconciliation |
| Payment provider | Verifying the signature on a parsed body | Verify on the raw bytes before model binding |
| Payment provider | Granting access in the redirect-back handler | Access changes only on a verified event; the return page waits and shows a confirming state |
| Payment provider (merchant of record) | Applying for the account in the last phase | Apply during the Plans work; approval needs a live site with legal pages |
| Payment provider | Assuming it covers every consumer rule | Ask which duties it covers (tax, invoices, withdrawal, reminders) and build the rest |
| E-mail service | Sending from the app host, no authentication records | Transactional service; SPF, DKIM, DMARC; bounce handling; a subdomain for account mail |
| Job posting link | Fetching any URL from the API process | Isolated fetcher, address checks after DNS resolution, no automatic redirects, size and time caps; pasted text as the main path |
| Fonts | Copying desktop fonts into the image | Open-licence fonts with licence files, baked in at build time, listed in a register |
| Spelling dictionaries | One English dictionary for all | A dictionary per resume language and variant; a personal word list; check dictionary licences |
| Reverse proxy | App sees the proxy's address and `http` | Forwarded headers for the known proxy only; links built from the configured public address |
| PostgreSQL image | `latest` tag; old volume path | Pin the major version; mount the path that the version expects; planned major upgrades |
| Bot check at sign-up | A third-party widget that sets cookies | A self-hosted or cookie-free check, so no consent banner is needed |

## Performance Traps

Patterns that work at small scale but fail as usage grows.

| Trap | Symptoms | Prevention | When It Breaks |
|------|----------|------------|----------------|
| A build per keystroke | Preview lags; render queue grows | Debounce; cancel outdated builds; cache by content hash; per-user concurrency limit | A few dozen users editing at once |
| Resolving the whole inheritance chain on every read | Slow composer for deep chains | Resolve once per change and cache the resolved resume by version; limit depth | Chains of 4+ with large libraries |
| A parent edit recomputes every descendant at once | Saving a parent takes seconds | Mark descendants stale and resolve on demand | One parent with 20+ job resumes |
| The whole library in every AI prompt | Token cost and latency rise with library size | Send only the items the task needs; cache the stable prefix | Libraries of 100+ bullets |
| History entry per keystroke | Change log is the largest table; slow history view | Group edits per pause; retention policy; paging | Weeks of daily use |
| Built files stored in database rows | Dumps and restores take hours | Files in a volume or object store, hash and path in the row | Thousands of releases |
| Loading a library item by item | Many small queries per screen | Load a library as one aggregate, or few queries | Any real library |
| Render and parse work in the API container | API slows when someone imports or builds | Separate worker containers with limits | The first heavy import |
| One global rate limit keyed by proxy address | All users limited together, or nobody | Real client address via forwarded headers; limits per user where signed in | Day one behind a proxy |
| Unbounded container logs | Disk full; database stops | Log rotation in the compose file | Weeks after launch |

## Security Mistakes

Domain-specific security issues beyond general web security.

| Mistake | Risk | Prevention |
|---------|------|------------|
| Ownership not checked on nested IDs (parent resume, library item, posting, release file) | One user reads or builds on another's resume | Central owner filter; every incoming ID resolved through it; contract-driven cross-user test |
| Server fetches a user-given URL without address checks | Access to internal services and cloud metadata | Pitfall 20 controls; isolated network |
| User text reaches the renderer as markup | Local file read, internal requests, denial of service | Escape in one place; isolated renderer with no network |
| Untrusted DOCX or PDF parsed in the API | Memory exhaustion, parser exploits | Limits and an isolated worker (Pitfall 35) |
| Posting or upload text treated as instructions | Invented claims, data exposure through the model | Data markers, schema-checked output, no tools, human review |
| Unconfirmed-content gate only in the UI | A direct API call exports unapproved claims | Gate in the domain layer on the resolved resume |
| Anonymized file with the name in metadata | Identity revealed to the reader | Anonymize data before rendering; test metadata and links |
| Release files behind public or guessable links | Resumes readable by anyone with the link | Serve through the API with the owner check, or short-lived signed links; `no-store` |
| Sign-up or reset reveals whether an account exists | A list of people who are looking for a job | Same answer for known and unknown addresses; mail tells the real owner |
| Data Protection keys not persisted | Sign-outs on deploy; with leaked keys, forged cookies | Keys in a volume or the database, backed up, never in the image |
| Resume text, prompts or tokens in logs and error reports | Personal data spreads to places that are never erased | Log rules and scrubbing; metadata-only AI records |
| Operator view shows resume content | Staff access to sensitive personal data | Usage and cost only by default; content access is explicit and logged |
| Payment emulation reachable in production | Free paid plans for anyone | Configuration guard, startup failure, test |
| Hidden or invisible text possible in templates | The product becomes a tool for ATS tricks; users get flagged | No such option; colour contrast rule |

## UX Pitfalls

Common user experience mistakes in this domain.

| Pitfall | User Impact | Better Approach |
|---------|-------------|-----------------|
| Price first shown at download | Feels tricked; bad reviews; disputes | Free and paid shown before work starts, and beside each paid control |
| A full profile form before the first resume | Leaves before seeing value | One job in, a preview out; import or sample content; fill the library along the way |
| Developer words (composition, override, manifest, tags) | Confusion; advanced features feel required | Plain words; advanced features off by default |
| A derived resume changes with no explanation | "It changed by itself": lost trust | Show "based on", mark inherited and changed parts, show the reach of a parent edit |
| "Release" as a separate step nobody takes | No record of what was sent | Download or "mark as sent" creates the saved version |
| A stale rewording shown only as a small icon | Old numbers go out | A clear finding with old base, new base and the rewording; choose keep, edit or drop |
| AI suggestions applied in bulk | Unread changes; invented claims accepted | One proposal at a time with its reason; per-claim confirmation |
| Match score shown as a grade | Stuffing; anxiety | Coverage with the list of missing items and "only if true" |
| Spinner for a long AI task | User thinks it hung and retries (double cost) | Progress, streaming, cancel; the page stays usable |
| Page limit solved by shrinking the font | Unreadable resume | Suggest what to cut or tighten within the scale |
| Two-column template offered with no warning | Parsing trouble the user learns about too late | The warning at the setting; one column by default |
| Interface language decides the resume's language | Wrong headings and dates in the file | Language and market set per resume |
| Cancelling hidden or slow | Anger, disputes, legal risk | Two clicks in the account; confirmation e-mail |
| Errors in English for Spanish users | Product feels unfinished | Codes from the server, text from translation files |

## "Looks Done But Isn't" Checklist

Things that appear complete but are missing critical pieces.

- [ ] **PDF output:** often missing the reading-order test — verify two extractors give the source text in order,
      with no ligature or private-use characters
- [ ] **DOCX output:** often missing a check of the file itself — verify built-in heading styles, no tables, text
      boxes, or header and footer content, and the same page count in Word, LibreOffice and Google Docs
- [ ] **Live preview:** often a second engine — verify the preview and the download come from one build
- [ ] **Templates:** often tested with one sample — verify the matrix: long and short content, A4 and Letter, each
      language, each setting step
- [ ] **Fonts:** often missing licence files and a coverage check — verify the font register and the missing-glyph
      warning
- [ ] **Anonymized variant:** often leaks in metadata — verify file name, document properties and link targets
- [ ] **Release:** often a pointer to live data — verify a library edit, a template update and a renderer update
      leave the downloaded bytes identical
- [ ] **Derived resume:** often tested one level deep — verify three levels, reorder plus parent add, parent
      delete, and cycle refusal
- [ ] **Rewording:** often missing the stale check — verify a base edit raises the finding
- [ ] **Delete library item:** often cascades or blocks — verify resumes show "removed" and releases are unchanged
- [ ] **Undo:** often works only for the last edit — verify undo with later dependent changes, two tabs, and an
      accepted AI proposal
- [ ] **AI tailoring:** often missing the facts check — verify a changed number or a stronger verb is marked
      unconfirmed and blocks export through the API, not only the UI
- [ ] **AI:** often missing budgets — verify per-user and global limits stop calls, and a double click spends once
- [ ] **AI:** often breaks the page when the provider is down — verify every screen works with AI switched off
- [ ] **Job link:** often fetches anything — verify loopback, private ranges, redirects to them and huge bodies
      are refused
- [ ] **Upload import:** often trusts the file — verify a ZIP bomb, an XML entity file, an encrypted PDF and a
      scanned PDF each fail cleanly
- [ ] **Isolation:** often checked on the main ID only — verify the cross-user test covers every endpoint and
      nested ID
- [ ] **Sign-up and reset:** often reveal accounts — verify identical answers for known and unknown addresses
- [ ] **Reset link:** often spent by a mail scanner — verify a GET does not consume the token
- [ ] **Session:** often lost on deploy — verify a restart of the app container keeps users signed in
- [ ] **Account deletion:** often leaves files, history and logs — verify the deletion test finds nothing
- [ ] **Data export:** often omits releases and history — verify against the personal-data register
- [ ] **Paywall:** often only a UI check — verify limits on the server for every paid action
- [ ] **Payment emulation:** often happy path only — verify failed, past due, cancelled, refunded, disputed,
      duplicate and out-of-order events
- [ ] **Subscriptions:** often no reconciliation — verify a missed event is healed by the daily job
- [ ] **Cancellation:** often needs support — verify cancel in the account, the confirmation e-mail and the
      renewal reminder
- [ ] **Spanish:** often only the screens — verify e-mails, errors, lint messages, template labels and AI output
- [ ] **Dates:** often shift by a month — verify in a time zone west of Greenwich
- [ ] **Backups:** often never restored — verify a restore of database, files and keys on a fresh host
- [ ] **E-mail:** often unauthenticated — verify SPF, DKIM, DMARC and delivery to the large mailbox providers
- [ ] **Production compose:** often development defaults — verify no published database port, no default password,
      emulation refused

## Recovery Strategies

When pitfalls occur despite prevention, how to recover.

| Pitfall | Recovery Cost | Recovery Steps |
|---------|---------------|----------------|
| Resumes hold copied text (11) | HIGH | Add item IDs; match copies to library items by text; ask users to confirm unmatched ones; rewrite the editor on the resolve function |
| Preview and download differ (5) | HIGH | Drop the second engine; serve the preview from the server build; accept a slower preview until optimised |
| Releases changed after the fact (7, 15) | HIGH | Cannot be recovered for past releases unless files were stored; store files from now on; tell affected users |
| Inheritance rules inconsistent (12) | HIGH | Write the rules; build the pure resolve function; migrate stored resumes; show users a one-time review of changed resumes |
| History added late (16) | MEDIUM | Introduce commands for new changes; history starts at the cut-over date |
| Unapproved AI claim exported (17) | MEDIUM | Move the gate to the domain; run the facts check over existing resumes and mark findings; notify users |
| AI cost spike (21, 32) | LOW | Global switch off; add budgets; block abusing accounts; review trial rules |
| Prompt bodies in logs (23) | MEDIUM | Purge logs; change logging; record the incident; update the notice |
| Another user's data exposed (36) | HIGH | Fix; audit access logs for use; assess breach duties (72 hours); notify where required |
| Emulation-shaped subscription model (28) | HIGH | Introduce the inbox and the state model; migrate plan records; retest every paywall rule |
| Entitlement drift (29) | LOW | Run reconciliation; add the daily job; refund or extend affected users |
| Surprise paywall backlash (31) | MEDIUM | Change placement and texts; refund on request; answer public reviews |
| Provider refuses the account (27) | MEDIUM | Apply to a second merchant of record; the internal interface limits the rework |
| Sessions lost on deploy (34) | LOW | Persist and back up keys; users sign in once more |
| Account e-mail in spam (45) | LOW | Add authentication records; move to a transactional service; resend |
| No usable backup at a failure (43) | HIGH | Data loss; breach assessment if personal data is lost; rebuild from whatever exists |
| Font licence problem found (6) | MEDIUM | Replace with an open twin; rebuild images; old releases keep their stored files |
| Hard-coded text found late (38) | MEDIUM | Turn on the lint rule; fix screen by screen; add the key-parity test |

## Pitfall-to-Phase Mapping

How roadmap phases should address these pitfalls. Phases are named by kind of work.

| Pitfall | Prevention Phase | Verification |
|---------|------------------|--------------|
| 1 Reading order | Rendering, Templates | Extraction test: order equals the resolved resume |
| 2 Glyph extraction | Rendering | No ligature, replacement or private-use characters in extracted text |
| 3 Weak ATS check | Quality checks | Two extractors agree with the source; a manual ATS pass is recorded before launch |
| 4 Score and stuffing | AI, Templates | Score counts only library-backed keywords; no invisible text possible |
| 5 Preview vs download | Rendering | Preview and download share one content hash |
| 6 Fonts | Rendering, Templates, Languages | Font register with licences; missing-glyph warning test |
| 7 Reproducible release | Versioning, Rendering | Stored bytes served; fixture rebuild is byte-identical |
| 8 Broken layouts | Templates, Rendering | Visual regression matrix passes; settings are steps |
| 9 Anonymized leaks | Resumes, Rendering, Quality checks | Leak test over text, metadata and links |
| 10 Renderer power | Rendering, Platform | Renderer has no network; markup injection tests fail safely |
| 11 Copies not references | Library, Resumes | No library text in resume tables; one resolve function |
| 12 Inheritance rules | Resumes | Written rules; generated-case tests; cycle refusal |
| 13 Stale rewordings | Resumes, Library, Quality checks | Base edit raises a finding |
| 14 Delete in use | Library, Resumes, Privacy | Archive keeps releases intact; permanent erase removes all |
| 15 Frozen releases | Versioning | No update path; architecture test; database guard |
| 16 Undo and history | Library, Versioning | Every change has a command and an inverse; concurrency test |
| 17 Unapproved claims | AI, Versioning, Resumes | API export of unconfirmed content is refused; facts check tests |
| 18 Generic wording | AI | Evaluation counts worn-out words; minimal-change proposals |
| 19 Prompt injection | AI, Import | Injection cases in the evaluation set; schema validation |
| 20 Link fetch | AI, Platform | Refusal tests for internal addresses and redirects |
| 21 AI cost | AI, Plans, Operations | Usage record per call; budget tests; operator cost view |
| 22 Latency, outage, model change | AI, Platform | AI-off test of every screen; evaluation run before changes |
| 23 Prompts and personal data | AI, Privacy | No content in logs; provider terms recorded; notice updated |
| 24 Privacy late | Privacy, Library, Sign-in | Data map exists; no needless fields; age rule at sign-up |
| 25 Export and deletion | Privacy, every feature phase | Deletion and export tests over the personal-data register |
| 26 Processors, transfers, breach, cookies | Privacy, Operations, Platform | Agreements signed; runbook; no third-party scripts |
| 27 Tax and provider approval | Plans, Payments, Operations | Provider family chosen before the emulation; account applied for early |
| 28 Emulation happy path | Plans | Fake provider sends delayed, duplicate and unordered events; operator page covers every state |
| 29 Webhooks and drift | Plans, Payments | Inbox by event ID; reconciliation heals a missed event |
| 30 Cancellation rules | Plans, Payments, Privacy | Two-click cancel; withdrawal path; reminders; a legal check before launch |
| 31 Paywall surprise | Plans | A new user can state what is free within minutes; the first download is not a surprise |
| 32 Free-tier abuse | Sign-in, AI, Plans | No AI before verification; trial once per normalised address; global budget |
| 33 Account flows | Sign-in | Enumeration tests; token tests; hashing parameters set |
| 34 Sessions and keys | Sign-in, Platform | Cookie session; cross-site request test; restart keeps sessions |
| 35 Uploads | Import, Platform | Hostile-file tests; isolated worker; originals deleted |
| 36 Isolation | Platform or Sign-in, then all | Contract-driven cross-user test covers every endpoint |
| 37 Three locales | Library, Resumes, Languages | Spanish interface builds a correct English US resume |
| 38 Text in code | Languages, then all | Lint rule; key-parity test; pseudo-locale browser test |
| 39 Dates, names, spelling | Library, Quality checks, Languages | Partial-date type; time-zone test; personal word list |
| 40 Designer first | Roadmap ordering | Templates phase comes after Resumes and Versioning |
| 41 Expert model shows | Resumes, Versioning | Wording review with a non-developer; release on download |
| 42 Onboarding and size | Requirements, Library, Import, Plans | Time to first resume measured; launch line drawn |
| 43 Backups | Platform, Operations | Restore drill on a fresh host; backup-age alert |
| 44 Migrations, secrets, ports | Platform, Operations | Separate migration step; secret scan; production startup checks |
| 45 E-mail delivery | Sign-in, Operations | Authentication records; delivery test |
| 46 Running blind | Platform, Operations | Alerts fire in a drill; jobs survive a restart; log rule test |

**Phases that need deeper research when they are planned:**

- **Resumes:** the merge rules of live inheritance (Pitfall 12). The hardest design in the product.
- **Rendering:** the engine and the preview path (Pitfalls 5, 6, 7, 10). Needs a spike on build time and on
  deterministic output.
- **Plans:** the subscription state model must be drawn from the chosen provider's documentation before the
  emulation is built (Pitfalls 27 to 29).
- **AI:** provider data terms, evaluation design, and the EU AI Act duties (Pitfalls 17, 21, 23).
- **Privacy:** lawful basis for special category data, representatives, and the withdrawal and cancellation
  rules (Pitfalls 24, 26, 30). Needs a lawyer, not only research.

**Phases with standard patterns (less research needed):** Sign-in (well documented), Languages (standard
practice), Operations (standard practice), isolation (a known pattern plus one generated test).

## Sources

Confidence tiers come from the research tool: MEDIUM = checked against an official page or a second source;
LOW = one source or not checked in this session.

**Applicant tracking systems**
- Greenhouse support, "Unsuccessful resume parse" (updated 2026-11-30), read directly — MEDIUM:
  https://support.greenhouse.io/hc/en-us/articles/200989175-Unsuccessful-resume-parse
- Greenhouse support, supported file types — MEDIUM:
  https://support.greenhouse.io/hc/en-us/articles/360052218132-Supported-file-types-for-resumes-and-cover-letters
- Workable, "How an ATS reads a resume" (modified 2023-09-26), read directly — MEDIUM:
  https://resources.workable.com/blog/how-ATS-reads-resumes/
- Textkernel, "Improving extraction from column resumes", read directly — MEDIUM:
  https://textkernel.com/learn-support/blog/improving-extraction-from-column-resumes
- Bullhorn, resume parsing (parser upgraded October 2026), read directly — MEDIUM:
  https://kb.bullhorn.com/ats/Content/BHATS/Topics/resumeParsingBHATS.htm
- Jobscan on tables and columns — LOW: https://www.jobscan.co/blog/resume-tables-columns-ats/
- Adobe on resume formatting — LOW: https://www.adobe.com/acrobat/resources/resume-formatting-mistakes.html
- Lever, "Understanding resume parsing" (could not be read) — not verified:
  https://help.lever.co/hc/en-us/articles/20087345054749
- Hidden text and prompt injection in resumes — MEDIUM: https://builtin.com/articles/hidden-ai-prompts-in-resume
  and https://arxiv.org/html/2605.28999v1
- Ligatures in PDF text extraction — MEDIUM: https://bugzilla.mozilla.org/show_bug.cgi?id=1810914 and
  https://bugzilla.mozilla.org/show_bug.cgi?id=1874852
- Typst PDF reference (tagged PDF, PDF/A rules) — LOW: https://typst.app/docs/reference/pdf/

**Rendering and fonts**
- OWASP Server Side Document and Media Rendering Cheat Sheet — MEDIUM:
  https://cheatsheetseries.owasp.org/cheatsheets/Server_Side_Document_and_Media_Rendering_Cheat_Sheet.html
- Intigriti on PDF generators — LOW:
  https://www.intigriti.com/researchers/blog/hacking-tools/exploiting-pdf-generators-a-complete-guide-to-finding-ssrf-vulnerabilities-in-pdf-generators
- Microsoft font redistribution FAQ — MEDIUM: https://learn.microsoft.com/typography/fonts/font-faq
- iText on Windows fonts on a server — LOW:
  https://kb.itextpdf.com/itext/do-i-need-a-license-for-windows-fonts-when-using-i

**AI**
- OWASP Top 10 for LLM Applications (primary site, not fetched): https://genai.owasp.org/llm-top-10/ ; summary
  read — MEDIUM: https://www.hackerone.com/blog/owasp-top-10-llms-2025-how-genai-risks-are-evolving
- OWASP SSRF Prevention Cheat Sheet — MEDIUM:
  https://cheatsheetseries.owasp.org/cheatsheets/Server_Side_Request_Forgery_Prevention_Cheat_Sheet.html
- Anthropic, zero data retention and model deprecations — MEDIUM:
  https://platform.claude.com/docs/en/build-with-claude/zero-data-retention and
  https://platform.claude.com/docs/en/about-claude/model-deprecations
- OpenAI, "Your data" — MEDIUM: https://developers.openai.com/api/docs/guides/your-data
- Free-tier abuse in AI products — MEDIUM: https://stripe.com/resources/more/free-trial-abuse and
  https://blog.castle.io/how-bots-and-fraudsters-exploit-free-tiers-in-ai-saas/
- Hiring-manager surveys on AI resumes — LOW: https://topresume.com/career-advice/ai-in-hiring-survey and
  https://www.hrdive.com/news/job-candidates-ai-usage-is-obscuring-their-viability-report-finds/875232/
- EU AI Act transparency duties — LOW:
  https://www.goodwinlaw.com/en/insights/publications/2026/08/alerts-technology-dpc-eu-ai-act-transparency-obligations-now-in-force
  and
  https://cms.law/en/esp/legal-updates/eu-ai-act-developments-key-political-agreement-on-the-digital-omnibus-on-ai-implementation-timeline-and-transparency-consultation
- EU AI Act Service Desk (recruitment tools as high-risk) — LOW: https://ai-act-service-desk.ec.europa.eu/

**Privacy and law**
- ICO, special category data — MEDIUM:
  https://ico.org.uk/for-organisations/uk-gdpr-guidance-and-resources/lawful-basis/special-category-data/what-is-special-category-data
- ICO, children and lawful bases — MEDIUM:
  https://ico.org.uk/for-organisations/uk-gdpr-guidance-and-resources/childrens-information/children-and-the-uk-gdpr/how-do-the-lawful-bases-apply-to-children-s-personal-information/
- EU–US Data Privacy Framework appeal — MEDIUM:
  https://www.wilmerhale.com/en/insights/blogs/wilmerhale-privacy-and-cybersecurity-law-blog/20251201-european-court-of-justice-to-review-challenge-to-eu-us-data-privacy-framework
  and https://iapp.org/news/a/french-mep-appeals-denial-of-annulment-petition-for-eu-us-dpf
- UK Data (Use and Access) Act 2025, complaints duty — MEDIUM:
  https://ico.org.uk/about-the-ico/media-centre/news-and-blogs/2026/06/new-data-protection-complaints-law-now-in-force/
  and https://www.gov.uk/guidance/data-use-and-access-act-2025-plans-for-commencement
- ICO on representatives (guidance under review) — LOW:
  https://ico.org.uk/for-organisations/data-protection-and-the-eu/data-protection-and-the-eu-in-detail/the-uk-gdpr/european-representatives
- US state privacy laws — LOW: https://www.iapp.org/resources/article/us-state-privacy-laws-overview and
  https://www.dwt.com/blogs/privacy--security-law-blog/2024/06/nebraska-data-privacy-act-signed-into-law
- EU Digital Omnibus (cookie rules still in negotiation) — LOW:
  https://www.europarl.europa.eu/legislative-train/theme-a-new-plan-for-europe-s-sustainable-prosperity-and-competitiveness/file-digital-package
- European Accessibility Act — MEDIUM:
  https://www.taylorwessing.com/en/interface/2025/accessibility/key-eu-accessibility-act-exemptions-and-the-challenges-they-pose
  and https://www.deque.com/blog/european-accessibility-act-eaa-top-20-key-questions-answered/

**Payments**
- Stripe, webhooks (order, duplicates, retries, signatures), read directly — MEDIUM:
  https://docs.stripe.com/webhooks
- Stripe Managed Payments and eligibility — MEDIUM: https://docs.stripe.com/payments/managed-payments and
  https://docs.stripe.com/payments/managed-payments/eligibility
- Merchant of record comparisons (fees unverified) — LOW: https://freemius.com/blog/paddle-vs-stripe/ and
  https://dev.to/shayy/merchant-of-record-the-complete-guide-for-saas-founders-1djk
- VAT and GST on digital services — MEDIUM: https://www.avalara.com/us/en/vatlive/global-vat-gst-on-e-services.html
  and https://quaderno.io/guides/canada/gst/
- FTC negative option rule: withdrawal and new rulemaking — MEDIUM:
  https://www.govinfo.gov/content/pkg/FR-2026-02-12/html/2026-02866.htm ,
  https://www.govinfo.gov/content/pkg/FR-2026-03-13/html/2026-04952.htm and
  https://www.cooley.com/news/insight/2026/2026-03-19-ftc-issues-new-advance-notice-of-proposed-rulemaking-on-negative-option-marketing
- California automatic renewal law (AB 2863) — MEDIUM:
  https://dwt.com/insights/2024/10/ab-2863-updates-california-automatic-renewal-law
- EU withdrawal function (Directive (EU) 2023/2673) — MEDIUM:
  https://chambers.com/articles/three-months-into-the-eu-withdrawal-button-regime-operational-impacts-for-online-traders
  and
  https://www.hoganlovells.com/en/publications/eu-consumer-protection-law-update-new-mandatory-withdrawal-button-what-online-traders-need-to-know
- UK subscription contracts regime — MEDIUM for content, LOW for the start date:
  https://www.ashurst.com/en/insights/click-subscribe-comply-preparing-for-the-uks-new-subscription-contract-regime/ ,
  https://cms.law/en/gbr/legal-updates/cancel-culture-uk-subscription-contracts-regime-takes-shape and
  https://dwfgroup.com/es-es/news-and-insights/insights/2026/10/dmcca-subscription-contracts-regime-preparing-for-the-new-restrictions
- Visa dispute thresholds — MEDIUM:
  https://merchantriskcouncil.org/learning/resource-center/member-news/blog/2026/stricter-vamp-ratio-thresholds-are-now-in-effect-heres-how-to-stay-compliant
  and https://support.checkout.com/hc/en-us/articles/26990138066450-Update-to-the-Visa-Acquirer-Monitoring-Program-VAMP
- Paywall complaints about resume builders (user reviews, unverified individually) — LOW:
  https://www.trustpilot.com/review/resume.io and https://classlawdc.com/?p=116785

**Sign-in**
- OWASP Password Storage Cheat Sheet, read directly — MEDIUM:
  https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html
- Microsoft Learn, `PasswordHasherOptions` (default 100,000 iterations) — MEDIUM:
  https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.identity.passwordhasheroptions
- Microsoft Learn, Identity for a Web API backend for SPAs — MEDIUM:
  https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-api-authorization
- Microsoft Learn, anti-request-forgery — MEDIUM:
  https://learn.microsoft.com/en-gb/aspnet/core/security/anti-request-forgery
- Microsoft Learn, Data Protection configuration and key storage — MEDIUM:
  https://learn.microsoft.com/aspnet/core/security/data-protection/configuration/overview and
  https://learn.microsoft.com/aspnet/core/security/data-protection/implementation/key-storage-providers
- ASP.NET Core test source for the Identity endpoints (duplicate user answer) — MEDIUM:
  https://source.dot.net/Microsoft.AspNetCore.Identity.FunctionalTests/MapIdentityApiTests.cs.html
- OWASP testing guide, account enumeration — MEDIUM:
  https://owasp.org/www-project-web-security-testing-guide/latest/4-Web_Application_Security_Testing/03-Identity_Management_Testing/04-Testing_for_Account_Enumeration_and_Guessable_User_Account.html
- Passkeys in ASP.NET Core Identity — LOW: https://learn.microsoft.com/en-us/aspnet/core/security/authentication/passkeys

**Uploads**
- OWASP File Upload Cheat Sheet — MEDIUM: https://cheatsheetseries.owasp.org/cheatsheets/File_Upload_Cheat_Sheet.html
- OWASP XML External Entity Prevention Cheat Sheet — MEDIUM:
  https://cheatsheetseries.owasp.org/cheatsheets/XML_External_Entity_Prevention_Cheat_Sheet.html
- DevExpress, "Documents are untrusted input" (2026-05-29) — LOW:
  https://community.devexpress.com/Blogs/news/archive/2026/05/29/application-security-documents-are-untrusted-input.aspx

**Operations**
- Official PostgreSQL image, data path change in version 18 — MEDIUM: https://hub.docker.com/_/postgres and
  https://github.com/docker-library/postgres/pull/1259
- E-mail sender requirements of Google, Yahoo and Microsoft — MEDIUM:
  https://easydmarc.com/blog/google-yahoo-microsoft-icloud/ and
  https://www.twilio.com/en-us/blog/insights/gmail-yahoo-sender-requirements

**Not checked in this session (own knowledge, treat as LOW):** DOCX font substitution details; mail scanners that
open links; Docker published ports and host firewalls; Canada's privacy and anti-spam rules; licences of
spelling dictionaries; copyright and site terms for stored job postings; the split of EU withdrawal duties
between a merchant of record and the product; which GDPR Article 9 condition fits; the exact text of EU AI Act
Article 50(2) as amended.

---
*Pitfalls research for: multi-user resume and CV builder SaaS (Resume Constructor)*
*Researched: 2026-12-25*
