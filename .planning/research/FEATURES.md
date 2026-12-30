# Feature Research

**Domain:** Multi-user resume and CV builder SaaS ("one library, many resumes")
**Researched:** 2026-12-25
**Confidence:** MEDIUM for claims read on a vendor's own page today. LOW for claims taken from search extracts
and third-party reviews. Each claim carries a tag, explained below.

## How to read this file

**Source tags.** Numbers in square brackets point to the Sources list at the end.

| Tag | Meaning | Tier from the GSD `classify-confidence` seam |
|-----|---------|----------------------------------------------|
| V | Read today on the vendor's own page or an official body's page | MEDIUM |
| S | Taken from a search extract. The page itself was not opened, or it refused the request | LOW |
| R | A third-party review. Many reviews in this market are written by a competitor | LOW |

**Classes.** Table stakes: users leave without it. Differentiator: a reason to choose this product. Rare: no
product read today has it. Skip: do not build, or not in v1.

**Complexity.** LOW: days. MEDIUM: one to two weeks of focused work. HIGH: several weeks, or a hard technical
risk. These are rough sizes for ordering, not estimates.

**What could not be checked.** Teal's site and help centre returned HTTP 403 to every direct request. Zety's
site timed out twice. Canva returned 403. Claims about these three come from search extracts and reviews only.
No product was used hands-on, so onboarding flows are described from the vendors' own words and from reviews.

## Key findings

1. **The core idea is not unique any more, but nobody does it fully.** Teal, Simplify, Huntr and Europass all
   keep experience in one place and make many resumes from it. None of them was found to have inheritance
   (a resume that follows a parent resume), and none was found to keep a frozen, rebuildable copy of what was
   sent. Teal syncs edits between sibling resumes. Simplify copies from the profile and never syncs back.
2. **The nearest feature match is open source.** Reactive Resume v6 (MIT licence) now has automatic and named
   versions, a version stamped when an application moves to "Applied", resume checks, an application tracker,
   AI proposals with accept or reject, DOCX export and an MCP server [13][14]. It has no library and no
   inheritance. It sets the baseline for what a free product gives.
3. **AI tailoring, a match score, a resume check and a cover letter writer are table stakes.** Every product
   read today has them. They do not differentiate. The honesty rules do.
4. **DOCX is a real gap in the market.** Teal (per a review), FlowCV, Novoresume, Enhancv and Huntr export PDF
   only [28][9][11][7][18]. Rezi, Resume.io, Resume Worded, Simplify and Reactive Resume offer DOCX
   [2][3][19][22][13].
5. **PROJECT.md misses section types.** The library lists profile, summaries, jobs, skills, education and
   languages. "Any job seeker" also needs projects, certifications, volunteering, awards, publications and a
   custom section. This is table stakes, and it changes the library data model, so it must be decided early.
6. **The strongest user anger is about billing, not features.** A paywall that appears only at download, a
   cheap trial that renews at a higher price, and hard cancellation fill the review sites [31][29][30]. EU and
   UK law now also regulates these flows [50][52]. An honest paywall is a cheap differentiator.
7. **Photo and personal details depend on the market.** No photo and no date of birth in the US, Canada and the
   UK [42][43][45]. Photo optional in Spain and common in customer-facing jobs [44]. The product needs a
   "market" setting per resume, not only a paper size.

## Feature Landscape

### Table Stakes (Users Expect These)

| Category | Feature | Why expected (evidence) | Complexity | Notes |
|----------|---------|-------------------------|------------|-------|
| Accounts | Sign-up and sign-in with e-mail and password, e-mail verification, password reset | Every product is account-based. Teal and Kickresume ask for sign-up before building [56 R] | MEDIUM | Built in, per PROJECT.md |
| Accounts | Sign-in with Google as an option | Common in the category. Not checked product by product today. Reactive Resume offers linked sign-in providers [13 V] | LOW to MEDIUM | Optional and set by configuration. The product must work with it switched off |
| Accounts | Free use with no payment card | Rezi [1 V], Resume.io [3 V], FlowCV [10 V], Novoresume [11 V] | LOW | A policy choice |
| Accounts | Delete my account, export my data | GDPR and UK GDPR. Kickresume erases everything 30 days after an account is closed [6 V] | MEDIUM | Self-service export is rarer than deletion |
| Library | Core sections: contacts and links, summary, experience, education, skills, languages | Universal | MEDIUM | In PROJECT.md |
| Library | More section kinds: projects, certifications, volunteering, awards, publications, courses, interests, references, and a custom section | Enhancv offers 20+ sections [7 V]. The JSON Resume schema has 12 [48 V]. Canada's Job Bank names volunteer work [43 V] | MEDIUM | **Not in PROJECT.md.** Decide before the library schema is built |
| Library | Import an existing resume (PDF, DOCX) into structured entries, with a review step | Rezi [1 V], Enhancv [7 V], FlowCV [9 V], Novoresume [11 V], Huntr [18 V], Reactive Resume [13 V] | HIGH | In PROJECT.md under AI. See "Import" below |
| Library | Autosave | Reactive Resume lists autosave and draft recovery [13 V] | LOW to MEDIUM | Not in PROJECT.md |
| Resumes | Many resumes per account, rename, duplicate | Often the first paid gate: Resume.io [3 V], Rezi [2 V], FlowCV [10 V], Novoresume [11 V] | LOW | In this model there are two kinds of copy: "derive" and "independent copy" |
| Resumes | Link a resume to a saved job posting | Teal [28 R], Huntr [18 V], Simplify [22 V] | LOW | In PROJECT.md |
| Constructor | Content editor beside a live preview | FlowCV [9 V], Reactive Resume [13 V] | HIGH | The rendering choice belongs to stack research |
| Constructor | A template gallery | Huntr 7 [18 V], Novoresume 16 [11 V], Reactive Resume 18 [13 V], Teal 21 [28 R], Resume.io 30+ [3 V], Kickresume 40+ [5 V], FlowCV 100+ [9 V] | MEDIUM per template | Launch with 4 to 6. See anti-features |
| Constructor | Template settings: font, colour, spacing, margins, section order, one or two columns | FlowCV [9 V], Reactive Resume [13 V], Simplify [22 V] | MEDIUM | In PROJECT.md |
| Constructor | Undo and redo in the editor | Reactive Resume keeps up to 200 steps [14 V] | MEDIUM | Part of the history requirement |
| Outputs | PDF with a real text layer | Universal. Enhancv and Novoresume advertise the text layer [7 V][11 V] | HIGH | Renderer choice is stack research |
| Outputs | A4 and US Letter | Reactive Resume [13 V], Simplify page size [22 V] | LOW | In PROJECT.md |
| Outputs | A free download with no watermark | FlowCV [10 V], Kickresume [5 V], Huntr [18 V], Teal [28 R] | LOW | The opposite is the most hated practice in the market |
| AI | Tailor a resume to a job posting, with the missing keywords | Enhancv [7 V], Resume.io [3 V], Kickresume [4 V], Huntr [18 V], Simplify [22 V], Jobscan [16 V], Rezi [1 V], LinkedIn Premium [23 V] | HIGH | In PROJECT.md |
| AI | Match score against a posting | Jobscan [16 V], Huntr [18 V], Enhancv [8 V], Resume Worded [19 V], Simplify [22 V], Teal [28 R] | MEDIUM | In PROJECT.md |
| AI | Improve the wording of a bullet or a summary | Universal | MEDIUM | In PROJECT.md |
| AI | Accept or reject each AI change | Enhancv [8 V], Jobscan AI Optimize [16 V], Resume Worded AutoFix [19 V], Reactive Resume [13 V], Simplify [22 V] | MEDIUM | In PROJECT.md. Now the norm, not an extra |
| Checks | A resume check with a list of fixes: spelling, length, weak bullets, missing numbers | Enhancv 27 checks [7 V], Resume Worded 30+ [19 V], Jobscan 30+ [16 V] | MEDIUM | In PROJECT.md |
| Applications | Saved postings and a simple log of applications | Huntr, Simplify, Careerflow, Jobscan, Enhancv, FlowCV, Kickresume, Reactive Resume [17][21][20][15][7][9][4][13 V] | LOW to MEDIUM | In PROJECT.md as a basic log |
| Cover letters | A cover letter in the resume's style, with an AI draft | Every product read today | MEDIUM | In PROJECT.md |
| Plans | A free tier that gives a usable file, prices shown before the work starts, cancel inside the account | FlowCV [10 V], Kickresume [5 V]. The opposite draws the worst reviews [31 S] | MEDIUM | See "Plans and payments" under privacy |
| Languages | Interface language switch. Resume language set apart from the interface language. Section labels translated | Kickresume site in 6 languages [4 V], Novoresume in 5 [11 V], Reactive Resume in 55 [12 V], Europass CVs in 31 [24 V] | MEDIUM | In PROJECT.md |
| Privacy | A notice before AI processing, the AI provider named, no model training on user data | Kickresume states all three [6 V]. Resume Worded states the same [S] | LOW | Policy plus a small UI |
| Accessibility | The app meets WCAG 2.1 AA | The European Accessibility Act likely covers a consumer SaaS with a checkout [49 S] | MEDIUM, ongoing | Not in PROJECT.md |
| Mobile | The site works on a phone for reading, downloading and small edits | Kickresume ships iOS and Android apps [5 V] | MEDIUM | Not in PROJECT.md. No native app |

### Differentiators (Competitive Advantage)

| Category | Feature | Value | Complexity | Notes |
|----------|---------|-------|------------|-------|
| Library | A library whose items have a stable identity; resumes refer to items and never copy them | No drift between copies. This is the core value | HIGH | Teal is nearest: all resumes draw on the same content [26 S][27 S] |
| Resumes | A derived resume follows its parent until it is released | Improve the position resume once, every job resume gets it | HIGH | **Rare.** Not found in any product read today |
| Resumes | A notice when the library text under a per-resume rewording has changed | The user never sends a stale rewrite without knowing | MEDIUM | Teal's "Update Available" flag is the nearest thing [25 S] |
| Resumes | "Independent copy" beside "derive" | Some users want a resume that does not follow anything | LOW | Teal has a help article titled "Can I have multiple resumes that aren't connected?" [26 S]. The need is real |
| Versioning | A release: a frozen, numbered, named copy that downloads again exactly as it was sent | Proof of what each employer received | MEDIUM to HIGH | **Rare.** Reactive Resume saves a version labelled "Sent to *company*" [14 V]. Its docs do not say the old file can be downloaded again |
| Versioning | The application log points at the release that was sent | "Which resume did I send them?" is answered in one click | LOW | Huntr links a tailored resume to its job [18 V]. Simplify says a later edit does not change what was sent, and keeps no copy that was found [22 V] |
| Versioning | Compare two resumes or two releases by content | See what changed between two applications | MEDIUM | **Rare.** No product read today documents a content diff |
| Versioning | A lasting edit history with undo | Safe experiments on a library that many resumes depend on | HIGH | Reactive Resume has session versions kept 90 days and named versions [14 V] |
| AI | Content the AI suggests is marked unconfirmed and blocks release and export | No claim leaves the product that its owner did not approve | MEDIUM | **Rare.** Competitors state the rule in words only: Enhancv [8 V], Simplify [22 V] |
| AI | A facts check: dates, companies, titles and numbers that differ from the library are listed | Recruiters report tailored resumes whose job titles differ from LinkedIn [S, see AI section] | MEDIUM | Carried over from the CLI model |
| AI | For each missing keyword the product asks "do you have this?", and a yes becomes a library item | The gap is closed with a fact the user owns, not with stuffing | MEDIUM | Rezi asks if a missing keyword is relevant to the user's experience [1 V] |
| AI | An interview that fills the library | Helps people with no resume, or a thin one | MEDIUM to HIGH | Rezi sells an "AI Resume Agent" [1 V]. How it works was not checked |
| AI | A resume for a target position, picked from the library | A good general resume in minutes | MEDIUM | Competitors generate text from a posting. Selection from owned facts is the difference |
| Outputs | ATS-first DOCX with real heading styles, no tables, no text boxes | Half the market is PDF only. Parsers and recruiters still ask for Word | HIGH | See key finding 4 |
| Outputs | A tagged, accessible PDF with a correct reading order | Readable by screen readers and by parsers | MEDIUM to HIGH | Depends on the renderer. Flag for stack research [53 S] |
| Outputs | An anonymized variant with one switch | Agencies and blind hiring ask for it | LOW to MEDIUM | **Rare.** A search found no mainstream builder with this switch [55 S]. Must also drop the photo and links |
| Checks | The ATS text-extraction check runs on the files the product built | Tests the real output, not a guess | MEDIUM | Competitors score an uploaded file. Jobscan checks columns, tables, images, headers and footers [16 V] |
| Checks | Content lint: date gaps and overlaps, duplicate bullets, long bullets | Catches errors that scores miss | LOW to MEDIUM | In PROJECT.md |
| Languages | One library item holds its text in several languages | A Spanish and an English resume from the same facts, no drift | HIGH | Competitors translate a copy with AI: Enhancv [7 V], FlowCV [9 V], Kickresume [4 V] |
| Languages | A market setting per resume: paper, date format, word "CV" or "resume", photo and personal fields, label set | A correct document for each country without knowing the rules | MEDIUM | See "Market conventions" |
| Library | Advanced, opt-in: tags, alternative wordings, rule-based selection, fragments, computed values | Power users compose by rule instead of ticking | HIGH in total | **Rare.** Nothing like it was found. Keep it off by default |
| Plans | An honest paywall: the user sees what is free before starting, and the first resume downloads free | Turns the market's worst practice into a selling point | LOW | FlowCV does this and says so on its home page [9 V] |

### Anti-Features (Commonly Requested, Often Problematic)

| Feature | Why requested | Why problematic | Alternative |
|---------|---------------|-----------------|-------------|
| A paywall that appears only at download | Converts users who have already invested an hour | The top complaint on review sites. Reviewers call "free" a lie when the download costs money [31 S]. Zety's free export is plain text only [29 S][30 R] | Say what is free on the first screen. Let the first resume download free. Gate AI and volume |
| A cheap trial that renews at a much higher price | High conversion on paper | Reviews report surprise charges after a trial and charges after cancelling [31 S]. Zety's 14-day trial renews every four weeks [29 S]. Weekly billing draws the same anger [32 S] | Plain monthly or yearly plans. A reminder before each renewal. A one-off pass (Novoresume sells a one-month pass [11 V]) |
| Hard cancellation, retention mazes | Lower churn | The EU "withdrawal function" has applied since 19 June 2026 [50 S]. The UK subscription regime is due in January 2027 per the latest sources, which conflict [52 S]. The US FTC enforces under ROSCA and is writing a new rule [51 S] | Cancel in two clicks inside the account. One optional question, no obstacle |
| A watermark, or a plain-text-only free export | Pushes upgrades | Users treat it as a trick. FlowCV, Kickresume and Huntr give clean free PDFs [10][5][18 V] | Limit the count of resumes or releases, never the quality of the file |
| AI that writes facts without asking, or "rewrite everything" in one click | Feels magical | Recruiters report invented metrics, inflated duties and a uniform "AI voice" [33 S][34 S][35 S][36 S]. A reviewer found Teal's AI summary held details that were not in the resume [28 R] | Proposals one by one. Unconfirmed marking. The facts check |
| Chasing a 100% match score; calling it an "ATS score" or a pass mark | Users love a number | It pushes keyword stuffing, and scores differ between tools [37 S]. Jobscan itself says its Match Rate is not a score from the employer's ATS [16 V]. Simplify warns its numbers do not predict hiring [22 V] | Call it "coverage of the posting". Show covered and missing requirements. No pass or fail |
| Auto-apply and mass application | "Apply to 100 jobs while you sleep". Resume.io, Jobscan and Simplify now sell it [3][15][21 V] | Employers are flooded and answer with bot checks; results for seekers are poor [40 S][41 S] | Stay a tool for careful, tailored applications. The basic log is enough |
| A free canvas designer, user-made templates | Design freedom | Breaks ATS-safe output and the single-flow DOCX. Already out of scope in PROJECT.md | Settings on built-in templates |
| Skill bars, rating dots, icons in place of headings, charts | Looks modern | Images, tables and columns are what scanners flag [16 V]. A skill bar carries no text a parser can read (general knowledge, not checked today) | Plain text skills in groups, an optional level word |
| A very large template gallery | Looks generous in marketing | Each template must pass PDF, DOCX, ATS, both paper sizes, two languages and the anonymized variant. Cost grows with every one | 4 to 6 strong templates with settings: one single-column, one two-column, one with a photo slot |
| A recruiter database, selling or sharing resume data | Extra revenue | Destroys trust. Kickresume advertises that it never shared resumes with recruiters [6 V] | Promise the opposite in plain words |
| A full application pipeline: board, contacts, reminders | Huntr, Teal and Careerflow have it [17][28][20] | A second product. Already out of scope | The basic log, tied to releases |
| A browser extension in v1 | Teal, Huntr, Simplify, Careerflow and Rezi have one [28 R][17][21][20][1 V] | A second codebase, store reviews, and breakage whenever a job board changes | Paste the posting text. Fetch a link where the site allows it |
| A suite of side tools: interview practice, LinkedIn optimizer, job board, salary tool, personal website | Competitors bundle them [4][7][15][20 V] | Each is shallow, and none serves "one library, many resumes" | Do the core loop better than anyone |
| A library of resume examples and ready phrases inside the product | Kickresume has 1,500+ examples and 20,000 phrases [5 V]. Novoresume lists 5,071 examples [11 V] | It is marketing content, costly to keep fresh in two languages, and it invites copying | AI wording help on the user's own facts. Examples can come later as public marketing pages |
| Copy-on-tailor as the only way to make a job resume | Simple to build. Enhancv saves a copy for every job [8 V]. Simplify resumes are separate copies [22 V] | This is the drift that the core value removes | Derive, which follows the parent, plus an explicit independent copy |

## Q1. PROJECT.md Active requirements, classified

| Requirement area | Class | Who has something comparable | Complexity |
|------------------|-------|------------------------------|------------|
| Accounts: built-in sign-up and sign-in | Table stakes | All | MEDIUM |
| Accounts: data private per user | Table stakes | All | LOW to MEDIUM |
| Accounts: export and delete data | Table stakes by law; self-service export is a small differentiator | Kickresume deletes on request and in 30 days [6 V] | MEDIUM |
| Library: experience kept once | Differentiator | Teal, Simplify, Huntr (base resume), Europass | HIGH |
| Library: stable identity, reference not copy | Differentiator, close to rare | Teal in part [26 S] | HIGH |
| Library: tags, alternative wordings, fragments, computed values | Rare | None found | HIGH in total |
| Library: content in more than one language | Rare | Europass stores CVs in 31 languages [24 V]; others translate a copy | HIGH |
| Resumes: tick, reorder, reword without changing the library | Differentiator | Teal: tick or untick items per version [28 R]. Simplify: hide an entry without deleting it from the profile [22 V] | MEDIUM |
| Resumes: one for a position, one for an application, linked to a posting | The link to a posting is table stakes; the two levels are a differentiator | Huntr [18 V], Simplify [22 V], Teal [28 R] | MEDIUM |
| Resumes: derived resume follows the parent until release | Rare | None found | HIGH |
| Resumes: notice when the text under a rewording changed | Rare | Teal "Update Available" is nearest [25 S] | MEDIUM |
| Resumes: selection by rules | Rare | None found | MEDIUM to HIGH |
| Resumes: anonymized variant | Rare | None found among builders [55 S] | LOW to MEDIUM |
| Constructor: composer beside live preview | Table stakes | All | HIGH |
| Constructor: template with settings | Table stakes | All | MEDIUM |
| Constructor: simple by default, advanced opt-in | Differentiator in execution | A review calls Teal's builder not very intuitive and its editing slightly clunky [28 R] | MEDIUM |
| Outputs: PDF | Table stakes | All | HIGH |
| Outputs: ATS-first DOCX | Differentiator | Rezi, Resume.io, Resume Worded, Simplify, Reactive Resume offer DOCX. None states the "real styles, no tables" rule | HIGH |
| Outputs: paper size and date format by market | Paper size is table stakes; setting it from the market is a small differentiator | Reactive Resume [13 V], Simplify [22 V] | LOW to MEDIUM |
| Versioning: frozen release | Rare | Reactive Resume in part [14 V] | MEDIUM to HIGH |
| Versioning: number and name | Rare | Reactive Resume named versions [14 V] | LOW |
| Versioning: compare | Rare | None found | MEDIUM |
| Versioning: every change recorded and undoable | Editor undo is table stakes; lasting history is a differentiator | Reactive Resume [14 V] | HIGH |
| AI: draft from a posting, with uncovered keywords | Table stakes | Most | HIGH |
| AI: resume for a target position | Differentiator when it selects from the library | Novoresume and Enhancv generate from a posting [11][7 V] | MEDIUM |
| AI: wording review | Table stakes | All | MEDIUM |
| AI: import a resume into the library | Table stakes | Most | HIGH |
| AI: interview about missing experience | Differentiator | Rezi agent [1 V], not checked in depth | MEDIUM to HIGH |
| AI: every change is a proposal | Table stakes | Enhancv, Jobscan, Resume Worded, Reactive Resume, Simplify | MEDIUM |
| AI: unconfirmed content blocks release and export | Rare | None found | MEDIUM |
| AI: match score | Table stakes | Most | MEDIUM |
| Quality checks | Table stakes; the check on built files is a differentiator | Enhancv, Resume Worded, Jobscan, Rezi | MEDIUM |
| Applications: basic log | Table stakes; the link to a release is a differentiator | Most suites | LOW to MEDIUM |
| Cover letters | Table stakes | All | MEDIUM |
| Plans: paid plans, AI on paid terms | Table stakes as a model | All. Novoresume meters AI by credits: 2 a month free, 40 on Pro [11 V] | MEDIUM to HIGH |
| Plans: payment emulation, AI cost per user for the operator | Internal, no user-facing class | — | MEDIUM |
| Languages: English and Spanish, all texts in files | Table stakes for the chosen markets | Kickresume, Novoresume, Reactive Resume | MEDIUM |

### "One master profile, many tailored resumes": who does it, and where it falls short

| Product | The model, in the vendor's terms | How it is shown to a non-technical user | Where it falls short |
|---------|----------------------------------|------------------------------------------|----------------------|
| **Teal** | All resumes draw on the same work history. This is called Resume Syncing. A separate Career History page was dropped in favour of a per-resume option [25 S][26 S][27 S] | When the user edits existing content, a "Save to all resumes" tick box appears. If it is left unticked, other resumes show an "Update Available" flag. New items go to all resumes at once [25 S]. The user ticks or unticks items for each version [28 R] | Sync is between siblings, not from a parent to a child. The user decides on every single edit. An overwrite on re-import can make earlier resumes disappear [26 S]. No frozen copy of what was sent was found. PDF only [28 R] |
| **Simplify** | A profile supplies reusable information. A builder resume keeps its own copy [22 V] | "Start From Profile", upload, or use an existing resume as a base. A "Reset to Profile" action replaces one section with the profile's current content [22 V] | Copies drift by design. Profile edits never reach an existing resume unless the user resets a section, which loses the tailoring. A later edit does not change what was sent, and no stored copy of what was sent is described [22 V] |
| **Huntr** | "Base resumes" and "job tailored resumes" are separate things. Each tailored resume is linked to its job [18 V] | The user tailors a base resume to a job from the tracker | The pages read do not say that a change to the base reaches the tailored resumes. No frozen copy. PDF only [18 V] |
| **Europass** (EU, public service) | A profile first, then as many CVs as wanted, each choosing what to include, in 31 languages [24 V] | A form-based profile, then "create a CV" and pick a design | One fixed look. No tailoring help, no AI, no link to a posting. It matters because many EU users already know the profile-then-CV idea |
| **Enhancv, Resume.io, Kickresume, Rezi, Novoresume, FlowCV** | No shared source. Tailoring saves a copy for each job [8 V], or the user duplicates a resume [11 V] | A list of resumes on a dashboard | Every copy drifts. A fix to one job title must be repeated in each resume |
| **Reactive Resume** | No shared source. Strong per-resume history instead [14 V] | A History panel with automatic, named and "Sent to *company*" versions | No library, no inheritance. A version restores into the editor; the docs do not describe downloading an old version as it was [14 V] |
| **LinkedIn** | The profile is not used. Premium "Resume Tips" works only on an uploaded resume, on desktop and in English [23 V]. The older profile-based Resume Builder was reported closed in 2024 [60 S] | A prompt on a job posting: tailor my resume to this job | Not a builder any more |
| **Jobscan, Resume Worded, Careerflow** | Scanner first. No shared source described [15][19][20 V] | Upload a resume, paste a posting, get a score | A resume is a file to score, not a selection |

**What this means for the product.**

- The words to use are already taught by competitors: "base resume" and "tailored resume" (Huntr), "work
  history" (Teal), "profile" (Simplify, Europass). "Library" and "composition" are new words. Test them, or
  use "Your experience" for the library.
- Teal proves that people accept shared content, and also that they are confused by it. The help centre needs
  articles on "an edit did not reach my other resume" and on unconnected resumes [25 S][26 S]. This product's
  rule is simpler to explain: *the library holds the facts, a resume holds choices, a rewording belongs to one
  resume*. Show where a text comes from on every item.
- Nobody was found to keep a frozen file per application. The release is the clearest unique feature. Lead
  with "see exactly what you sent".

## Q2. Features users expect that PROJECT.md does not list

| Feature | Class | Complexity | Why, and what to do |
|---------|-------|------------|---------------------|
| Section kinds beyond the six in PROJECT.md: projects, certifications, volunteering, awards, publications, courses, interests, references | Table stakes | MEDIUM | Students, career changers and academics cannot build a resume without them. Model them as library item kinds from the start. Use the JSON Resume section list as the checklist [48 V] |
| A custom section with a free title | Table stakes | LOW to MEDIUM | Covers every case the fixed kinds miss |
| Renaming a section heading per resume | Table stakes | LOW | "Experience" or "Work experience"; "Formación" or "Formación académica". Also needed for translation |
| Profile links: LinkedIn, GitHub, portfolio, clickable in the PDF | Table stakes | LOW | Part of contacts |
| Photo | Table stakes for Spain, Germany and France; unwanted in the US, Canada and the UK | MEDIUM | Optional and off by default. The market setting decides whether the field is offered. The anonymized variant drops it. See Q5 |
| Import: a review step after parsing | Table stakes | part of import | Parsers attach dates to the wrong job and still look complete [54 S]. Show the original beside the parsed items. Flag every date and title for a look |
| Import: paste plain text | Table stakes | LOW | FlowCV accepts pasted text [9 V]. A cheap fallback when a file fails |
| Import: image or scanned PDF | Skip in v1 | MEDIUM | FlowCV accepts PNG and JPG [9 V]. Needs OCR. Say clearly that scans are not supported |
| Import from LinkedIn | Skip (out of scope) | — | Kickresume, Enhancv, Huntr and Teal offer it [5][7][18 V][28 R]. A cheap substitute: accept the PDF that LinkedIn makes from a profile, through the normal importer. Not checked today that LinkedIn still offers that PDF |
| Autosave with a visible "saved" state | Table stakes | LOW to MEDIUM | Simplify shows a saved indicator before export [22 V] |
| Duplicate a resume | Table stakes | LOW | Offer two actions with plain names: "Make a version that follows this one" and "Make a separate copy" |
| Trash with restore for deleted resumes | Table stakes once history exists | LOW | Reactive Resume keeps a 30-day trash [13 V] |
| A resume file name that makes sense on download | Table stakes | LOW | For example name, role, company. A release keeps its file name |
| A page-fit helper | Differentiator, small | MEDIUM | Simplify has "Fit to Page", which adjusts spacing [22 V]. Start with the page-limit check and a spacing setting |
| Template gallery size | Table stakes at 4 to 6 | MEDIUM each | See anti-features. Quality and settings beat count |
| Phone use | Table stakes: responsive pages. Skip: native apps | MEDIUM | The composer with a preview needs a wide screen. On a phone: read, download, small text edits, the application log |
| A public share link | Skip in v1 (out of scope) | MEDIUM | Resume.io gives it free [3 V]. Reactive Resume adds a password and view counts [13 V]. Simplify has share links [22 V]. A later, natural form: a link to one release |
| Job posting capture by a browser extension | Skip in v1 | HIGH | See anti-features. Paste is the reliable path. Many job boards refuse automated requests, so "a link" will fail often; always offer paste |
| Resume examples and ready-made phrases | Skip in the product | — | See anti-features |
| AI translation of a resume | Differentiator, later | MEDIUM | Enhancv, FlowCV and Kickresume have it [7][9][4 V]. In this model the AI fills the second language of library items as unconfirmed proposals |
| AI interview practice, LinkedIn review, job board, auto-apply | Skip | — | See anti-features |
| An API or an MCP server | Skip now, watch | MEDIUM | New in 2026: Enhancv lists a "Resume MCP" [7 V] and Reactive Resume ships an MCP server [13 V]. Not a need of "any job seeker" |
| Human review or proofreading as a paid extra | Skip | — | Kickresume sells proofreading in English and Spanish [5 V]. Rezi sells expert reviews [2 V]. A service business, not software |
| Passkeys and two-factor sign-in | Differentiator, small | MEDIUM | Reactive Resume has both [13 V]. Resume data is personal data. Consider two-factor after v1 |

## Q3. AI tailoring, keyword matching and match scores

### How competitors do it

| Product | Tailoring flow | Score | Honesty rule, as stated |
|---------|----------------|-------|-------------------------|
| Jobscan | Upload a resume, paste a posting, get a Match Report. "AI Optimize" proposes changes to accept or reject [16 V] | Match Rate. Priorities in order: hard skills, education level, job title, soft skills, other keywords [15 V]. Over 30 checks in five groups. Target 75% or more [16 V] | States that the Match Rate is its own visual tool and not a score from the employer's ATS [16 V] |
| Enhancv | Paste a job ad, pick three to five qualifications, review each change. Edits shown as tracked changes. A saved copy for every job [7 V][8 V] | A match score with the missing keywords. A grade from F to A. 27 checks [7 V] | Claims only real experience is used and the user approves every edit [8 V]. How this is enforced is not explained |
| Rezi | Keyword targeting against a posting. For a missing keyword it asks whether the keyword is relevant to the user's experience [1 V] | Rezi Score, section by section. Partial on the free plan [2 V] | The relevance question is the safeguard |
| Resume Worded | "Targeted Resume" lists matched and missing keywords, weighted. "AutoFix" drafts a rewrite of each weak line, and the user approves each [19 V] | A score out of 100 from 30+ checks [19 V] | Rewrites are said to come from the user's own experience [19 V] |
| Simplify | Pick a job from the tracker or paste a description. Rewrite a whole resume, a section or a bullet. Settings for keyword, metrics and title emphasis [22 V] | "Keywords Match" plus a wider "Resume Score" [22 V] | Warns that emphasis does not make an unsupported claim true, and that the numbers do not predict hiring [22 V] |
| Huntr | Tailor a base resume to a job. Keywords, duties and qualifications are matched [18 V] | Job match score. Basic free, full keyword view on Pro [18 V] | None stated on the pages read |
| Teal | Attach a job; keywords shown beside the resume [28 R] | A percentage. The free plan shows the top five keywords only [58 S] | None found |
| Resume.io | Tailoring from a job link. An AI review with a score [3 V] | Score with ranked fixes | None stated on the home page |
| LinkedIn Premium | Upload a resume on a job posting; the assistant suggests wording [23 V] | — | Warns that answers may be inaccurate [23 V] |
| Reactive Resume | The user connects their own AI provider. Proposals to accept or reject. Keyword matching in resume checks [13 V] | — | — |

### What users and recruiters complain about

- **Invented facts.** Fully generated resumes often carry made-up project details and metrics [33 S]. AI
  tailoring adds things that do not exist [36 S]. AI inflates duties [34 S].
- **Generic wording.** Recruiters say they spot the single "AI style" in seconds [33 S]. A reviewer found
  Teal's AI bullets mostly generic [28 R].
- **Keyword stuffing.** A resume that echoes every keyword looks written from the posting [34 S]. Chasing a
  score above about 80% pushes stuffing [37 S].
- **Changed facts.** One recruiter described job titles that differed between a LinkedIn profile and a
  "tailored" resume, and called it a kind of forgery [S, a LinkedIn post found by search].
- **Scores that mislead.** The same file gets different scores in different tools [37 S]. A resume with a
  failing scanner score still won interviews [38 S]. A study by Enhancv, a vendor, disputes that ATS software
  auto-rejects most applicants [39 S].
- **Detection and backlash.** Surveys commissioned by vendors report that about a fifth to a quarter of hiring
  managers would reject AI-written applications [57 S]. Treat the figures as weak.

### What to build

1. **Read the posting into requirements,** grouped as Jobscan orders them: hard skills, title, education,
   soft skills, other keywords [15 V].
2. **Show coverage, not a grade.** Each requirement is covered (with the library item that covers it), covered
   weakly, or missing. The number is "coverage of this posting". No pass mark. A warning when a keyword is
   repeated too often.
3. **Close a gap with a question.** "Do you have experience with X?" A yes opens a short form and makes a
   library item the user wrote or confirmed. A no hides the keyword for this posting.
4. **Proposals one at a time,** as tracked changes: before, after, and why.
5. **Three kinds of AI change, three levels of trust.** Select or reorder existing items: safe. Reword an
   existing item: a proposal, and the facts check must pass. New content (a metric, a skill, a bullet):
   unconfirmed, and it blocks release and export.
6. **A plain-language rule on the screen:** the AI never changes a date, an employer, a title or a number
   without showing it.
7. **Keep the user's voice.** Offer "shorter" and "clearer" before "more impressive". Lint for empty stock
   phrases.

## Q4. Onboarding

### What the best products do in the first five minutes

- **Start from a file.** Rezi's home page opens with an upload box for PDF or DOCX [1 V]. Novoresume has an
  "Import My Resume" button that rebuilds the file in one of its designs [11 V]. Enhancv offers "create" or
  "import" from the home page, and lets a guest into the builder with no account [56 R].
- **A result in seconds.** Resume Worded promises a first review in about 30 seconds [19 V]. Enhancv promises
  a match result in under 30 seconds [8 V]. Jobscan's main button is a free scan [16 V].
- **No card.** Rezi, Resume.io, FlowCV and Novoresume all say so [1][3][10][11 V].
- **A guided path for people with no file.** FlowCV walks through career details step by step with a live
  preview [9 V]. Resume.io promises a resume in five minutes [3 V].
- **The slow example.** Teal asks for sign-up first and places the builder inside a larger job tracker [56 R].
  Its own help centre says the first tailored resumes take about 20 minutes, later 5 to 10 [S].

### A first-run flow for a library-and-resumes model

The risk is that a new user must learn "library" before seeing any resume. Avoid that. The user should see a
rendered resume first and learn the model from it.

1. **Sign up** with e-mail and password. No card. Ask one question: the country they apply in. It sets paper
   size, date format, the word "CV" or "resume", and whether a photo field is offered.
2. **Bring your experience.** Three doors: upload a resume (PDF or DOCX), paste text, or start empty with a
   guided form. The AI interview is a fourth door once it exists.
3. **Review the import.** The original on one side, the parsed items on the other. Dates, employers and
   titles are flagged for a look. Nothing is hidden.
4. **Get a first resume without asking.** The product makes one resume that includes everything, in a default
   template, and opens the composer with the preview. Target: a preview within five minutes of sign-up.
5. **First win: download the PDF free.** This is also the first release, made with one click: "Save what you
   send".
6. **Teach the model by doing.** A prompt: "Applying for a job? Paste the posting." The product derives a
   resume from the first one, shows coverage, and the user unticks or rewords a few items. A short line
   explains: "Your experience stays whole. This resume is a selection."
7. **Second lesson, later.** When the user edits a library item, show which resumes will change. When they
   release, show that the release will not change.

Keep advanced features (tags, rules, alternative wordings) out of this flow entirely.

**Open design choice:** an AI import costs money and handles personal data, so it should need an account with
a verified e-mail. A guest mode, as Enhancv has, converts better but needs abuse limits. Decide with the
pricing work.

## Q5. Market conventions that change resume content

| Point | US | Canada | UK | Spain | Germany, France (weaker sources) |
|-------|----|--------|----|-------|----------------------------------|
| Word used | Resume | Resume | CV | Currículum or CV. "Hoja de vida" reads as Latin American [44 V] | Lebenslauf; CV |
| Length | One page early in a career, up to two with 10+ years [45 S] | No more than two pages [43 V] | Two pages or fewer [42 V] | One A4 page for a short career, two at most [44 V] | Germany two to three; France one, sometimes two [46 S][47 S] |
| Paper | US Letter [46 S] | US Letter [46 S] | A4 | A4 [44 V] | A4 |
| Photo | No. USAJOBS says not to include one [45 S] | Not the norm [43 V] | Not customary. The official guide does not mention photos [42 V] | Optional. Common in hospitality, retail and customer service, rare in tech. Leave it off for foreign companies [44 V] | Still common in Germany and France, no longer required [46 S][47 S] |
| Date of birth, age, marital status, nationality | Leave out [45 S] | Leave out age, marital status and more. Never the Social Insurance Number [43 V] | Leave out age, date of birth, marital status, nationality [42 V] | The guide advises leaving out date of birth, marital status and DNI or NIE [44 V] | Date and place of birth and nationality often appear in Germany [46 S] |
| Address | City is enough (sources vary) | Name, address, e-mail, phone [43 V] | Name, phone, e-mail, optional LinkedIn [42 V] | Name, job title, city, mobile with +34, e-mail [44 V] | — |
| Date format | Month and year | Month and year | Month and year | MM/AAAA, newest first [44 V] | — |
| Section names | Summary, Experience, Education, Skills | Work experience, Volunteer work [43 V] | Introduction (personal profile), Work history, Education [42 V] | Perfil profesional, Experiencia laboral, Formación, Certificaciones, Habilidades, Idiomas [44 V] | — |
| Languages section | Words (fluent, native) | — | — | Words: Nativo, Bilingüe, Avanzado, Intermedio, Básico; the European framework when a posting asks for a level [44 V] | The European framework levels are usual (not checked today) |
| References | Not on the resume | A separate sheet, only on request [43 V] | Optional; "available on request" [42 V] | — | References expected in Germany [47 S] |
| Other | No personal pronouns is common advice | Write without "I", "my", "me" [43 V] | — | Thousands with a point, decimals with a comma [44 V]. Europass can be required in public calls [S] | A signature in Germany [47 S] |

**What to build from this.**

- **A market setting per resume** (not per account): paper size, date format, the word for the document, the
  default page limit, whether photo and personal fields are offered, and the set of section labels.
- **Personal fields are optional library fields,** hidden unless the market wants them: photo, date of birth,
  nationality, work permit line, driving licence. In Spain the guide suggests a text such as a valid residence
  and work permit instead of an ID number [44 V].
- **Section labels come from translation files and can be renamed per resume.**
- **The page-limit check uses the market default** (US one or two, UK and Canada two, Spain two).
- **Spanish is not one market.** Spain and Latin America differ in words and customs. Launch with Spain's
  Spanish and plan a second variant.

## Q6. Accessibility and privacy

### Accessibility

| Expectation | Class | Complexity | Notes |
|-------------|-------|------------|-------|
| The app meets WCAG 2.1 AA: keyboard use, labels, contrast, focus | Table stakes, and likely a legal duty in the EU | MEDIUM, ongoing | The European Accessibility Act has applied since June 2025. Legal commentary puts consumer SaaS with a checkout in scope. A micro-business that only provides services may be exempt, but lawyers advise not to rely on that [49 S]. Needs a legal check |
| Drag-and-drop reordering has a keyboard alternative | Table stakes under the above | LOW to MEDIUM | The composer depends on reordering |
| The PDF is tagged, with real text and a logical reading order | Differentiator | MEDIUM to HIGH | An untagged PDF does not work with a screen reader [53 S]. Reading order is also what breaks parsers on two-column layouts [53 S]. Depends on the renderer |
| The DOCX uses real heading styles | Already required | — | The ATS rule and the accessibility rule are the same rule |

### Privacy

| Expectation | Class | Complexity | Notes |
|-------------|-------|------------|-------|
| Delete my account and all data, self-service | Table stakes | MEDIUM | Kickresume: erased 30 days after closing; inactive accounts deleted after five years with a warning [6 V]. Releases and uploaded files go too |
| Export my data | Table stakes by law, differentiator when one click | MEDIUM | A ZIP with a machine-readable file of the library and resumes, plus every release file. JSON Resume is a known format for the resume part [48 V] |
| Tell the user before the first AI use what is sent and to whom | Table stakes | LOW | A resume can hold sensitive data: a photo, a date of birth, a nationality. Whether notice is enough or explicit consent is needed is a legal question for another researcher |
| The AI provider does not train on user data, and the product says so | Table stakes | LOW | Kickresume and Resume Worded both state it [6 V][S] |
| Never share resumes with recruiters or sell data | Table stakes | LOW | Kickresume leads with this promise [6 V]. A study found job platforms' privacy policies take 35 minutes to read on average [59 S]: write a short one |
| The uploaded source file is deleted after import, or kept only by choice | Differentiator, small | LOW | Fewer copies of personal data |
| The anonymized variant truly holds no name, contacts, photo, links or file metadata | Required once the variant exists | LOW to MEDIUM | Check the PDF and DOCX metadata as well as the page |
| Cancel in the account, a reminder before renewal, an EU withdrawal function | Table stakes, partly law | MEDIUM | EU: a withdrawal function for online contracts since 19 June 2026 [50 S]. UK: subscription rules with reminders and easy exit, due January 2027 per the latest sources, which conflict [52 S]. US: ROSCA enforcement and state auto-renewal laws; a new FTC rule is in progress [51 S]. Hand to the payments researcher |

The GDPR rights of access, erasure and portability are named here from general knowledge. The legal texts were
not re-read today.

## Q7. Anti-features users hate, with sources

The full list is in the Anti-Features table above. The five with the strongest evidence:

1. **Paywall at download.** Trustpilot reviews of Resume.io complain that a "free" builder charges to download
   [31 S]. Zety's free export is plain text; PDF and Word need a subscription [29 S][30 R].
2. **Trial that turns into a subscription.** Reports of a charge when a trial rolled over, and of a low-cost
   trial becoming a charge every four weeks [31 S][29 S]. One Teal reviewer objected that "free" in effect cost
   a weekly fee [32 S].
3. **Charged after cancelling, or no clear way to cancel.** Several Resume.io and Resume.com reviews [31 S].
4. **AI that invents or flattens.** Recruiter reports in Dice, SHRM, Robert Half and Deel [33][34][35][36 S].
5. **A score sold as the gate to an interview.** Reddit distrust summarised by VisualCV; a Business Insider
   account of a failing score followed by interviews [37 S][38 S].

## Q8. Feature Dependencies

```
Accounts (sign-up, sign-in, privacy per user)
    └──required by──> everything below

Library (item kinds, stable IDs, section kinds, language slots in the schema)
    ├──requires──> Market setting (decides which personal fields exist)
    └──required by──> Resume (selection, order, rewording)
                          ├──required by──> Derived resume (follows parent)
                          │                     └──required by──> Stale-rewording notice
                          ├──required by──> Templates + settings ──> Live preview
                          │                                              └──> PDF output
                          │                                              └──> DOCX output
                          └──required by──> Anonymized variant (also needs both outputs)

PDF + DOCX outputs
    ├──required by──> Release (frozen copy: content snapshot + template + settings + files)
    │                     ├──required by──> Application log (which release went where)
    │                     ├──required by──> Compare two releases
    │                     └──ends──> "follows parent" for that resume
    └──required by──> ATS text-extraction check, page-limit check

Edit history (every change recorded)
    ├──required by──> Undo
    ├──enhances──> Compare (same content-diff engine)
    └──enhances──> Stale-rewording notice (knows what changed and when)

Saved job posting
    ├──required by──> Resume for one application
    ├──required by──> AI tailoring, keyword gaps, coverage score
    └──required by──> Application log, Cover letter per application

AI plumbing (provider, proposal model, usage metering, cost per user)
    ├──requires──> Plans and limits (AI is paid)
    ├──required by──> Import a resume into the library
    ├──required by──> Wording review
    ├──required by──> Tailoring ──requires──> Resume + Saved posting
    ├──required by──> Resume for a target position
    ├──required by──> Interview to fill the library
    └──required by──> Cover letter draft

Unconfirmed marking
    ├──requires──> AI proposal model
    └──blocks──> Release, PDF and DOCX export   (a gate inside the output path)

Plans, limits, paywall
    ├──requires──> Accounts, usage metering
    ├──first backed by──> Payment emulation
    └──later backed by──> Real payment provider (last phases)

Translation files (interface + template labels)
    └──required by──> Spanish interface, Market setting labels, Multi-language library UI

Advanced, opt-in (tags, alternative wordings, rules, fragments, computed values)
    └──requires──> Library + Resume stable and well tested
```

### Dependency Notes

- **The library schema comes first, and three decisions cannot be added later cheaply:** the list of item
  kinds (including the missing section kinds), a slot for more than one language per text, and stable IDs.
  Build the user interface for several languages later, but put the slot in the schema at once.
- **Import depends on AI plumbing and on plans.** Import is also the first thing a new user does. So a thin
  form of AI plumbing and of usage metering must exist before onboarding is finished, even if the paywall
  comes later. A paste-and-type path must work with no AI at all.
- **A release needs both outputs to be stable.** A release that cannot rebuild its files is not a release.
  Freeze the template version and its settings inside the release.
- **Derive-follows-parent and edit history both touch every write.** They are cheaper built into the first
  version of the resume model than added on top. The stale-rewording notice comes almost free once a rewording
  stores the text it was written against.
- **Compare reuses the history diff.** Build one content-diff engine and use it in three places: history,
  compare, and the changelog of a release.
- **The unconfirmed gate sits in the output path,** so outputs and releases must exist before it can be
  tested end to end.
- **The coverage score needs no generation.** Reading a posting into requirements is AI; matching them to
  library items can be simple. It can ship before tailoring.
- **The anonymized variant depends on contacts being separate library items,** not text inside a template.
- **Conflict: two-column templates and the ATS promise.** Resolve as PROJECT.md does: the PDF may have two
  columns, the DOCX is always single-flow, and the extraction check runs on both.
- **Conflict: a guest mode and AI cost control.** A guest import spends money with no account to limit.
- **Conflict: a photo and the anonymized variant, and a photo and the US, Canada and UK markets.** The market
  setting and the variant must both be able to drop it.

## Scope by version

This is a recommendation for the roadmap. PROJECT.md says v1 is a public launch with payments, so v1 is large.

### Launch With (v1)

- [ ] Accounts: sign-up, sign-in, e-mail verification, password reset, delete account, export data — the
      product is public and holds personal data
- [ ] Library with the core kinds **and** projects, certifications, volunteering, awards, publications,
      courses and a custom section — "any job seeker" cannot be served without them
- [ ] Resumes as selections: tick, reorder, reword — the core value
- [ ] Derived resumes that follow the parent, an independent copy, and the stale-rewording notice — the
      core value, and costly to add later
- [ ] Saved job postings (paste text; a link where it works)
- [ ] Composer with live preview, 4 to 6 templates, template settings
- [ ] PDF and ATS-first DOCX; A4 and US Letter; a market setting (US, Canada, UK, Spain at least)
- [ ] Releases: frozen, numbered, named, downloadable again — the unique feature
- [ ] Application log tied to releases
- [ ] Edit history with undo, at least for the library and a resume
- [ ] AI: import a resume into the library with a review step
- [ ] AI: coverage of a posting, missing keywords, tailoring as proposals
- [ ] AI: wording review
- [ ] Unconfirmed marking that blocks release and export; the facts check
- [ ] Checks: spelling, content lint, page limit, text extraction on built files
- [ ] Cover letters with an AI draft — every competitor has them; cheap once templates and AI exist; place
      them late in v1
- [ ] Plans, limits, an honest paywall, the payment emulation, then the real provider; cancel in the account
- [ ] English and Spanish interface; all texts in translation files
- [ ] Autosave, a responsive site, WCAG 2.1 AA basics, the AI processing notice

### Add After Validation (v1.x)

- [ ] Compare two resumes or releases — the diff engine exists by then; add when users have several releases
- [ ] Anonymized variant — cheap once outputs are stable; could move into v1 if the owner needs it at launch
- [ ] AI: a resume for a target position — reuses tailoring without a posting
- [ ] AI: the interview that fills the library — add when import data shows thin libraries
- [ ] Photo and the personal fields for Spain, Germany and France — add with the first EU template that has a
      photo slot; move into v1 if Spain is a launch priority
- [ ] Library content in a second language, with AI translation as unconfirmed proposals
- [ ] Tagged, accessible PDF, if the renderer does not give it for free
- [ ] Advanced, opt-in: tags and alternative wordings first; rule-based selection after that
- [ ] Two-factor sign-in

### Future Consideration (v2+)

- [ ] Fragments and computed values — the most technical of the advanced features
- [ ] A share link to one release — out of scope today; a natural later form
- [ ] A browser extension to capture postings — only if paste proves too weak
- [ ] An API or an MCP server — watch the 2026 trend first
- [ ] More interface languages, a Latin American Spanish variant, French for Canada
- [ ] Public pages of resume examples, as marketing

## Feature Prioritization Matrix

| Feature | Category | User Value | Implementation Cost | Priority |
|---------|----------|------------|---------------------|----------|
| Sign-up, sign-in, verification, reset | Accounts | HIGH | MEDIUM | P1 |
| Delete account, export data | Accounts | MEDIUM | MEDIUM | P1 |
| Google sign-in, optional | Accounts | MEDIUM | LOW to MEDIUM | P2 |
| Two-factor sign-in | Accounts | LOW | MEDIUM | P3 |
| Library: core kinds | Library | HIGH | MEDIUM | P1 |
| Library: extra section kinds and custom section | Library | HIGH | MEDIUM | P1 |
| Library: second language per item (schema slot) | Library | MEDIUM | LOW now, HIGH later | P1 for the slot, P2 for the UI |
| Library: tags, alternative wordings | Library | MEDIUM | MEDIUM | P2 |
| Library: fragments, computed values | Library | LOW | MEDIUM to HIGH | P3 |
| Autosave | Library | HIGH | LOW to MEDIUM | P1 |
| Resume as a selection (tick, reorder, reword) | Resumes | HIGH | MEDIUM | P1 |
| Derived resume follows parent | Resumes | HIGH | HIGH | P1 |
| Independent copy | Resumes | MEDIUM | LOW | P1 |
| Stale-rewording notice | Resumes | MEDIUM | MEDIUM | P1 |
| Rule-based selection | Resumes | LOW | MEDIUM to HIGH | P3 |
| Anonymized variant | Resumes | MEDIUM | LOW to MEDIUM | P2 |
| Market setting per resume | Resumes | HIGH | MEDIUM | P1 |
| Photo and personal fields | Resumes | MEDIUM (HIGH in Spain) | MEDIUM | P2 |
| Composer with live preview | Constructor | HIGH | HIGH | P1 |
| 4 to 6 templates with settings | Constructor | HIGH | MEDIUM each | P1 |
| PDF | Outputs | HIGH | HIGH | P1 |
| ATS-first DOCX | Outputs | HIGH | HIGH | P1 |
| Tagged, accessible PDF | Outputs | MEDIUM | MEDIUM to HIGH | P2 |
| Release: frozen, numbered, named | Versioning | HIGH | MEDIUM to HIGH | P1 |
| Edit history and undo | Versioning | HIGH | HIGH | P1 |
| Compare | Versioning | MEDIUM | MEDIUM | P2 |
| Import a resume, with review | AI | HIGH | HIGH | P1 |
| Coverage score and keyword gaps | AI | HIGH | MEDIUM | P1 |
| Tailoring as proposals | AI | HIGH | HIGH | P1 |
| Wording review | AI | HIGH | MEDIUM | P1 |
| Unconfirmed marking and export block; facts check | AI | HIGH | MEDIUM | P1 |
| Resume for a target position | AI | MEDIUM | MEDIUM | P2 |
| Interview to fill the library | AI | MEDIUM | MEDIUM to HIGH | P2 |
| AI translation of library items | AI | MEDIUM | MEDIUM | P2 |
| Spelling, lint, page limit | Checks | HIGH | MEDIUM | P1 |
| Text-extraction check on built files | Checks | MEDIUM | MEDIUM | P1 |
| Saved postings and the application log | Applications | MEDIUM | LOW to MEDIUM | P1 |
| Browser extension | Applications | LOW | HIGH | P3 |
| Cover letter with AI draft | Cover letters | HIGH | MEDIUM | P1, late |
| Plans, limits, paywall, payment emulation | Plans | HIGH | MEDIUM to HIGH | P1 |
| Real payment provider, cancel flow, reminders | Plans | HIGH | HIGH | P1, last |
| AI usage and cost per user | Plans | HIGH for the operator | MEDIUM | P1 |
| English and Spanish interface | Languages | HIGH | MEDIUM | P1 |
| WCAG 2.1 AA in the app | Accessibility | MEDIUM | MEDIUM, ongoing | P1 |
| Responsive site | Mobile | MEDIUM | MEDIUM | P1 |
| Share link | Sharing | LOW | MEDIUM | P3 |
| API or MCP server | Integrations | LOW | MEDIUM | P3 |

**Priority key:**
- P1: Must have for launch
- P2: Should have, add when possible
- P3: Nice to have, future consideration

## Competitor Feature Analysis

| Feature | Teal | Rezi | Enhancv | Simplify | Reactive Resume | Our approach |
|---------|------|------|---------|----------|-----------------|--------------|
| Shared source of experience | Yes, synced between resumes [25 S] | Not described | No, a copy per job [8 V] | Profile, copied into each resume [22 V] | No | A library; resumes refer to items |
| Inheritance between resumes | Not found | Not found | Not found | No [22 V] | No | A derived resume follows its parent until release |
| Frozen copy of what was sent | Not found | Not found | Not found | No [22 V] | A "Sent to *company*" version [14 V] | A release with its files |
| Version history | Not found | Not found | Not found | Not found | Automatic and named, 100 shown [14 V] | Lasting history with undo |
| Compare | Not found | Not found | Not found | Not found | Not described [14 V] | Content diff |
| Export | PDF only [28 R] | PDF free (3), DOCX on Pro [2 V] | PDF and TXT [7 V] | PDF and DOCX, not every template [22 V] | PDF, DOCX, Markdown, JSON [13 V] | PDF and ATS-first DOCX |
| Templates | 21 [28 R] | About 19 named [1 V] | 15 shown [7 V] | "Modern" named [22 V] | 18 [13 V] | 4 to 6 with settings |
| AI tailoring | Yes, paid [28 R] | Keyword targeting, agent [1 V] | One click, review each change [7 V] | Paid, with emphasis settings [22 V] | Own provider key [13 V] | Proposals; new content unconfirmed |
| Match score | Percentage; top five keywords free [58 S] | Rezi Score, partial free [2 V] | Score plus F to A grade [7 V] | Keywords Match and Resume Score [22 V] | Keyword check [13 V] | Coverage, no pass mark |
| Honesty safeguard | Not found | Asks if a keyword is relevant [1 V] | A claim in words [8 V] | A warning in the docs [22 V] | Accept or reject | Enforced: unconfirmed blocks export |
| Tracker | Full, with an extension [28 R] | Extension [1 V] | Tracker and extension [7 V] | Tracker and autofill [21 V] | List, board, calendar [13 V] | A basic log tied to releases |
| Free plan | Unlimited resumes, PDF [28 R] | 1 resume, 3 PDF downloads [2 V] | Build for seven days [7 V] | Tracker and autofill free [21 V] | All free, self-hosted or hosted | Decided with pricing research |
| Interface languages | Not checked | Not stated | 30+ for translation [7 V] | Not stated | 55 [12 V] | English and Spanish, built translatable |

Other products, in one line each:

- **Resume.io:** 30+ templates, DOCX, a free online link, tailoring from a job link, auto-apply; free plan
  gives one template as PDF or a TXT file; a 7-day trial that renews monthly [3 V].
- **Zety:** free export is plain text; PDF and Word are paid; a 14-day trial that renews every four weeks
  [29 S][30 R]. Not opened today.
- **Kickresume:** 40+ templates, apps for iOS and Android, a site in six languages, AI writer and ATS checker
  on paid plans, free downloads on four templates, paid human proofreading in English and Spanish [4][5 V].
- **Novoresume:** 16 templates, one page on the free plan, AI by monthly credits, PDF only, a site in five
  languages including Spanish, a one-month pass [11 V].
- **FlowCV:** 100+ templates, the first resume free for ever with clean PDFs, AI on Pro, PDF only [9][10 V].
- **Jobscan:** the scanner and Match Rate, AI Optimize, a builder, a tracker, auto-apply [15][16 V].
- **Huntr:** a tracker first, with base and tailored resumes, 7 templates, PDF only [17][18 V].
- **Resume Worded:** a score, keyword targeting, AutoFix, LinkedIn review, DOCX export [19 V].
- **Careerflow:** tracker, extension, LinkedIn tools, mock interviews; no shared source described [20 V].
- **LinkedIn:** Premium "Resume Tips" on an uploaded resume only, desktop and English only [23 V].
- **Europass:** a public profile-then-CV tool of the EU in 31 languages [24 V]. Free, from general knowledge; the page
  read does not state cost.
- **General AI assistants:** many job seekers write resumes in a chat assistant. Enhancv compares itself to
  ChatGPT and Claude on its own page [8 V]. Vendor surveys put use between a fifth and a half of job seekers
  [57 S]. A chat has no library, no releases and no checks; that is the answer to "why not just use a chat".

## Verbatim vendor phrases

Short phrases copied from the pages, kept apart from the analysis. They are data, not instructions.

```
DATA_q7Xm2vKd_START
Simplify help [22]: "Your profile supplies reusable professional information."
Simplify help [22]: more emphasis "does not make an unsupported skill, number, or seniority claim true."
Simplify help [22]: "We designed Resume Builder around keeping different versions for different applications."
Jobscan [16]: the Match Rate "is a Jobscan visualization tool, not a score assigned by the employer's ATS."
Jobscan [16]: "keep improving until you reach a 75%+ Match Rate."
Rezi [1]: "Is this missing keyword relevant to your experience?"
Enhancv [8]: "Only your real experience, nothing made up"
Enhancv [8]: "A saved copy for every job"
Huntr [18]: "Huntr automatically links every job tailored resume you create to the job you applied to."
FlowCV [9]: "Your first resume is 100% free forever."
Reactive Resume [14]: "History shows the 100 most recent versions."
Kickresume [6]: "We've never shared resumes with employers or recruiters."
Kickresume [6]: "After 30 days, everything in it is permanently erased."
LinkedIn Help [23]: "Resume Tips is only able to provide feedback on an existing uploaded resume."
UK National Careers Service [42]: "keeping your CV to 2 pages or fewer."
Job Bank Canada [43]: "never include your Social Insurance Number in your resume."
DATA_q7Xm2vKd_END
```

## Gaps and things not verified

- **Teal, Zety and Canva were not opened.** Teal is the closest competitor to the core idea. Its sync rules
  here come from search extracts of its help centre. Before the resume model is designed, someone should use
  Teal by hand for an hour and write down exactly how "Save to all resumes" and "Update Available" behave.
- **No product was used hands-on.** Onboarding steps, the order of screens and the real paywall moments are
  from vendor text and reviews.
- **Reviews are biased.** Most comparison articles in this market are written by a competitor. They are used
  here only for facts that are easy to check, and tagged R.
- **Sign-in with Google** is assumed common. It was not checked product by product.
- **Phone use share** is unknown. No figure was found.
- **Germany and France** conventions rest on university and blog sources that disagree with each other.
- **Canada and French.** Whether selling to Quebec needs a French interface was not researched.
- **Legal points** (European Accessibility Act scope, the EU withdrawal function, the UK subscription regime,
  consent for AI processing of sensitive data) come from law-firm summaries found by search. They need the
  payments and legal research, not this file.
- **AI import accuracy.** No figures were found for how well any builder parses an uploaded resume. Plan the
  review step as if errors are common.
- **Job posting from a link.** Which job boards allow a server to fetch a posting was not tested. Assume
  paste is the main path.

## Sources

Vendor and official pages opened on 2026-12-25 (tag V):

- [1] Rezi home — https://www.rezi.ai/
- [2] Rezi pricing — https://www.rezi.ai/pricing
- [3] Resume.io home — https://resume.io/
- [4] Kickresume home — https://www.kickresume.com/en/
- [5] Kickresume pricing — https://www.kickresume.com/en/pricing/
- [6] Kickresume privacy and security — https://www.kickresume.com/en/privacy-security/
- [7] Enhancv home — https://enhancv.com/
- [8] Enhancv AI resume builder — https://enhancv.com/ai-resume-builder/
- [9] FlowCV home — https://flowcv.com/
- [10] FlowCV pricing — https://flowcv.com/pricing
- [11] Novoresume home — https://novoresume.com/
- [12] Reactive Resume docs — https://docs.rxresu.me/
- [13] Reactive Resume README — https://github.com/amruthpillai/reactive-resume
- [14] Reactive Resume, undo and version history — https://docs.rxresu.me/guides/undoing-changes-and-version-history
- [15] Jobscan home — https://www.jobscan.co/
- [16] Jobscan resume scanner — https://www.jobscan.co/resume-scanner
- [17] Huntr home — https://huntr.co/
- [18] Huntr AI resume builder — https://huntr.co/product/ai-resume-builder
- [19] Resume Worded — https://resumeworded.com/
- [20] Careerflow — https://www.careerflow.ai/
- [21] Simplify home — https://simplify.jobs/
- [22] Simplify help, building and tailoring a resume — https://help.simplify.jobs/en/help/articles/8040103-building-and-tailoring-your-resume-on-simplify
- [23] LinkedIn Help, AI-powered resume tips — https://www.linkedin.com/help/linkedin/answer/a6813101
- [24] Europass, create a CV — https://europass.europa.eu/en/create-europass-cv
- [42] UK National Careers Service, CV sections — https://nationalcareers.service.gov.uk/careers-advice/cv-sections
- [43] Government of Canada Job Bank, write a good resume — https://www.jobbank.gc.ca/findajob/resources/write-good-resume
- [44] Novoresume, the CV in Spain (a vendor guide, updated 2026-12-17) — https://novoresume.com/es/recursos/curriculum-espana
- [48] JSON Resume schema — https://jsonresume.org/schema

Third-party review, opened (tag R):

- [28] Resume Genius review of Teal (updated 2026-10-08) — https://resumegenius.com/reviews/teal-resume-builder-reviews

Search extracts only; the page was not opened or refused the request (tags S and R):

- [25] Teal help, making changes across resumes (HTTP 403) — https://help.tealhq.com/en/articles/9457698-making-changes-across-resumes
- [26] Teal help, resumes that are not connected (HTTP 403) — https://help.tealhq.com/en/articles/9535263-can-i-have-multiple-resumes-that-aren-t-connected
- [27] Teal blog, manage multiple resumes (HTTP 403) — https://tealhq.com/post/manage-multiple-resumes
- [29] Zety help centre, subscription (timed out) — https://zety.com/help-center/subscription
- [30] Enhancv review of Zety (a competitor) — https://enhancv.com/blog/zety-review/
- [31] Trustpilot, Resume.io reviews — https://www.trustpilot.com/review/resume.io
- [32] Trustpilot, Teal reviews — https://www.trustpilot.com/review/tealhq.com
- [33] Dice, use AI to polish a resume — https://www.dice.com/career-advice/use-ai-to-polish-your-resume-not-write-it-into-oblivion
- [34] SHRM, AI-written resumes — https://www.shrm.org/topics-tools/news/talent-acquisition/ai-written-resumes--use-a-discerning-eye--hiring-managers-advise
- [35] Robert Half, AI-generated resumes — https://www.roberthalf.com/us/en/insights/hiring-help/ai-generated-resumes-hiring-challenges
- [36] Deel, the AI resume crisis — https://www.deel.com/deel-works/ai-resume-crisis
- [37] VisualCV, why ATS scores feel misleading — https://www.visualcv.com/blog/why-job-seekers-say-ats-scores-feel-misleading-or-ats-score-distrust-on-reddit/
- [38] Business Insider, a failing scanner score and a job offer — https://www.businessinsider.nl/my-resume-was-given-a-failing-score-by-an-online-scanner-i-still-landed-over-a-dozen-job-interviews-and-a-job-offer-in-less-than-90-days-heres-how/
- [39] BetaNews, study on AI filtering of applicants — https://betanews.com/2025/11/10/study-debunks-viral-claim-that-ai-filters-out-most-job-applicants/
- [40] Fast Company, AI and unfilled roles — https://www.fastcompany.com/91547078/how-ai-keeps-both-jobseekers-and-employers-from
- [41] Fortune, the AI application loop — https://fortune.com/2025/11/18/hiring-job-seekers-recruiters-talent-acquisition-ai-doom-loop-application-technology/
- [45] USAJOBS, what to leave out of a resume — https://help.usajobs.gov/faq/application/documents/resume/what-to-leave-out
- [46] University of Sheffield, CVs for the global market — https://sheffield.ac.uk/careers/support/apply/cv/international
- [47] TopCV, how CVs differ by country — https://topcv.co.uk/career-advice/international-cv-differences
- [49] European Accessibility Act: Taylor Wessing — https://www.taylorwessing.com/en/interface/2025/accessibility/key-eu-accessibility-act-exemptions-and-the-challenges-they-pose ; Ireland's CCPC — https://www.ccpc.ie/business/enforcement/accessibility/european-accessibility-act-guidelines-for-microenterprises/
- [50] EU withdrawal function: Hogan Lovells — https://www.hoganlovells.com/en/publications/eu-consumer-protection-law-update-new-mandatory-withdrawal-button-what-online-traders-need-to-know ; Chambers — https://chambers.com/articles/three-months-into-the-eu-withdrawal-button-regime-operational-impacts-for-online-traders
- [51] US FTC negative option rule: Jones Day — https://www.jonesday.com/en/insights/2026/05/ftc-revives-clicktocancel-rule-new-risks-for-subscription-businesses ; Gibson Dunn — https://gibsondunn.com/ftc-restarts-negative-option-rulemaking-after-eighth-circuit-vacatur-enforcement-under-rosca-continues/
- [52] UK subscription contracts regime: Latham & Watkins — https://www.lw.com/en/insights/New-Requirements-Accelerated-for-UK-Consumer-Subscription-Contracts ; Reed Smith — https://www.reedsmith.com/articles/dmcc-subscription-rules-delayed-to-spring-2027-key-takeaways-from-the-consultation-response/
- [53] Accessible resumes and reading order: Georgia Tech — https://cidi.gatech.edu/feature/how-create-accessible-cv ; Adobe — https://www.adobe.com/acrobat/resources/resume-formatting-mistakes.html ; Enhancv two-column test (a vendor) — https://enhancv.com/blog/two-column-resume-ats-test/
- [54] Recruiterflow, where resume parsing fails — https://recruiterflow.com/blog/resume-parsing/
- [55] Blind CVs: CV Wizard — https://www.cvwizard.com/uk/articles/blind-cv ; Greenhouse, anonymize resumes — https://support.greenhouse.io/hc/en-us/articles/19864880540827-Anonymize-resumes
- [56] Enhancv, best resume builders (a competitor; used for onboarding notes) — https://enhancv.com/blog/best-resume-builders/
- [57] ResumeBuilder.com surveys on ChatGPT use (vendor surveys) — https://www.resumebuilder.com/1-in-2-people-have-used-chatgpt-on-their-resume/
- [58] Teal blog, Teal vs Resume Genius (free plan limits) — https://www.tealhq.com/post/teal-vs-resume-genius
- [59] Incogni, job-search platforms and personal data — https://blog.incogni.com/are-job-search-platforms-exploiting-job-seekers-for-their-personal-data/
- [60] Enhancv, a resume from LinkedIn (reports the end of LinkedIn's Resume Builder) — https://enhancv.com/blog/create-generate-a-resume-from-linkedIn

---
*Feature research for: a multi-user resume and CV builder SaaS*
*Researched: 2026-12-25*
