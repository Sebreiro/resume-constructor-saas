# Requirements: Resume Constructor

**Defined:** 2026-12-25
**Core Value:** One library, many resumes: a person keeps their experience once and gets a tailored resume per
position or per job in minutes, with no copy-paste and no drift between copies.

## Build order

Set by the owner. All five parts are in v1:

1. The main features: accounts, library, resumes, constructor, outputs, versioning, applications, checks.
2. The AI features.
3. Plans with a payment emulation.
4. The real payment provider.
5. PostgreSQL, the container images, the docker-compose run and the run on a Docker host. Until then the product
   is built and checked on a local run without Docker, on SQLite through Entity Framework Core.

The pricing model is not fixed yet. The owner's starting idea is a free level, a cheap paid level for composing
resumes without AI (bought once, or as a subscription), and a level with AI under fair-use limits, with no credits
shown to the user. It is worked out when the plans phase is discussed, so the requirements below fix only that
plans and limits are configuration.

## Where the work runs

Set by the owner after the research in `.planning/research/CLIENT-SIDE.md`. The browser does all it can: it
builds a resume from the library, draws the preview, builds the PDF and the DOCX, and runs the checks and the
compare. The server stores data and files, calls the AI, takes payments, and enforces only what it can see in the
stored data. So a limit or a block that runs in the browser (a paid output, the block on unconfirmed AI content)
holds for the app as shipped, not against a user who changes the code in their own browser. Limits on what is
stored (how many resumes and releases) and on AI use are enforced by the server.

## v1 Requirements

Requirements for the first public version. Each maps to roadmap phases.

### Accounts

- [x] **ACCT-01**: User can sign up with an e-mail address and a password
- [x] **ACCT-02**: User receives a verification e-mail after sign-up and can verify the address through its link
- [x] **ACCT-03**: User can sign in and stays signed in when the browser is closed and opened again
- [x] **ACCT-04**: User can sign out from any page
- [x] **ACCT-05**: User can reset a forgotten password through a link sent by e-mail
- [x] **ACCT-06**: User can sign up and sign in with Google, and one account can have a password, a Google link or
      both
- [x] **ACCT-07**: User can see and change only their own data; a request for another user's item answers "not
      found"
- [x] **ACCT-08**: User can read the terms of service and the privacy policy, and accepts them at sign-up
- [ ] **ACCT-09**: User can download an export of all the data of their account
- [ ] **ACCT-10**: User can delete their account together with its data

### Library

- [x] **LIB-01**: User can enter and edit a profile: name, location and contacts (e-mail, phone, and links such as
      LinkedIn, GitHub or a website)
- [ ] **LIB-02**: User can add an optional photo and personal fields (date of birth, nationality, work permit) to
      the profile
- [x] **LIB-03**: User can add, edit, reorder and delete jobs; a job has a company, an optional one-line
      description, and one or more roles with a title, dates and a location
- [x] **LIB-04**: User can add, edit, reorder and delete the bullets of a role, with bold text and links
- [x] **LIB-05**: User can keep several summaries
- [x] **LIB-06**: User can keep skills in named groups
- [x] **LIB-07**: User can add education entries
- [x] **LIB-08**: User can add spoken languages with a level
- [x] **LIB-09**: User can add projects
- [x] **LIB-10**: User can add certifications
- [x] **LIB-11**: User can add a custom section with a title of their own and items in it
- [ ] **LIB-12**: User can switch on advanced features; fragments and computed values are hidden until then
- [ ] **LIB-13**: User can group bullets into a fragment and include that fragment in several roles
- [ ] **LIB-14**: User can put a computed value into a summary or a bullet: the total years of experience, counted
      from the role dates

### Resumes

- [ ] **RES-01**: User can create a resume, name it, and choose which library items it shows by ticking them
- [ ] **RES-02**: User can reorder the sections of a resume and the items inside a section
- [ ] **RES-03**: User can reword a bullet, a summary, a role title or a job description for one resume, and the
      library keeps its own wording
- [ ] **RES-04**: User is told when the library text under a rewording has changed since the rewording was written
- [ ] **RES-05**: User can make a resume that is derived from another resume; it shows what its parent shows, holds
      only its own differences, and receives later changes of the parent
- [ ] **RES-06**: User can detach a derived resume from its parent, and can make an independent copy of a resume
- [ ] **RES-07**: User can link a resume to a saved job posting
- [ ] **RES-08**: User can set the market of a resume: paper size (A4 or US Letter), date format, the word "CV" or
      "resume", and whether the photo and the personal fields are printed
- [ ] **RES-09**: User can set the language of a resume (English or Spanish); its section titles and dates are
      printed in that language
- [ ] **RES-10**: User can switch a resume to its anonymized variant: placeholders replace the name and the
      contacts, and the photo and personal fields are left out
- [ ] **RES-11**: User can rename and delete a resume
- [ ] **RES-12**: User sees a new library item marked as new in existing resumes, and it is not printed in a
      resume until the user ticks it there

### Constructor

- [ ] **CON-01**: User sees a preview of the rendered resume beside the composer, and the preview is the same file
      the download gives
- [ ] **CON-02**: User can change the settings of the template: font, colors, spacing and section order
- [ ] **CON-03**: User builds every resume on one built-in template, a classic one-column layout

### Outputs

- [ ] **OUT-01**: User can download a resume as a PDF whose text can be selected and extracted
- [ ] **OUT-02**: User can download a resume as an ATS-first DOCX: real heading styles, no tables and no text boxes
- [ ] **OUT-03**: User gets downloaded files with a name built from their name, the company or position, the date
      and the version

### Versioning

- [ ] **VER-01**: User can release a resume; the release stores a frozen copy of its content and its built PDF and
      DOCX
- [ ] **VER-02**: User can open and download a release again exactly as it was released, however the library, the
      resume or its parent change later
- [ ] **VER-03**: User gets a version `major.minor.patch` on every release; the patch part rises by itself, and the
      user can raise the minor or the major part and give the release an optional name
- [ ] **VER-04**: User can compare two resumes or two releases and see the items added, dropped and reworded
- [ ] **VER-05**: User can look at the history of changes to the library and to a resume
- [ ] **VER-06**: User can undo a change from the history

### Applications

- [ ] **APP-01**: User can save a job posting: company, position, the pasted text and an optional link
- [ ] **APP-02**: User can log an application: which release went to which saved posting on which date
- [ ] **APP-03**: User can see the list of applications and open the release that was sent with each

### Quality checks

- [ ] **CHK-01**: User sees the spelling mistakes of a resume, checked in the language of the resume
- [ ] **CHK-02**: User sees content warnings on a resume: date gaps and overlaps, future dates, bullets that are too
      long and duplicate bullets
- [ ] **CHK-03**: User is warned when a resume is longer than its page limit
- [ ] **CHK-04**: User sees the result of an ATS text-extraction check on the built PDF and DOCX: the extracted
      text holds the content of the resume in the right order

### AI

- [ ] **AI-01**: User can give a job posting (a saved one, or pasted text) and get a resume drafted by the AI from
      their own library, as proposals
- [ ] **AI-02**: User sees a match score for a resume against a posting, and the keywords of the posting that the
      resume does not cover
- [ ] **AI-03**: User can ask the AI to review the wording of bullets and summaries and gets clearer wording as
      proposals
- [ ] **AI-04**: User can name a target position and get a general resume built by the AI from their own library,
      as proposals
- [ ] **AI-05**: User accepts or rejects each AI proposal by itself, and nothing changes before a proposal is
      accepted
- [ ] **AI-06**: User sees new content the AI suggested (a metric, a skill, a claim) marked as unconfirmed, and can
      confirm or remove each piece
- [ ] **AI-07**: User cannot release a resume or download its final files while it holds unconfirmed content
- [ ] **AI-08**: User is told before the first AI use that their data goes to an AI provider, and agrees to it
- [ ] **AI-09**: User works within fair-use limits on AI and sees when a limit is reached and when it resets; no
      credits are shown

### Plans and payments

- [ ] **PLAN-01**: Visitor and user can see the plans, their prices and what each includes before starting work,
      and every limit is shown before it is reached
- [ ] **PLAN-02**: User on the free level works within its limits, sees what a limit needs when it is reached, and
      loses nothing
- [ ] **PLAN-03**: User can buy a paid level in a checkout; with the payment emulation the user clicks pay, is
      redirected, and the payment succeeds by itself
- [ ] **PLAN-04**: User gets the paid features when the payment is confirmed and keeps all data when the paid
      period ends: resumes over the free limit become read-only and released files stay downloadable
- [ ] **PLAN-05**: User can use the AI features only on a level that includes AI, apart from what a free trial
      allows
- [ ] **PLAN-06**: User can see their current level, when it ends or renews, and their payments, and can cancel a
      renewing level inside the account
- [ ] **PLAN-07**: Operator can change the levels, their limits, prices and fair-use limits, and whether a level
      is bought once or renews, in configuration and without a code change
- [ ] **PLAN-08**: Operator can see which limits users reach and how far they get in the checkout
- [ ] **PLAN-09**: Operator can see the AI usage and its cost per user
- [ ] **PAY-01**: User in the EU, the UK, the US or Canada can pay through a real payment provider, with prices and
      taxes shown by the rules of their region
- [ ] **PAY-02**: User receives a receipt for every payment
- [ ] **PAY-03**: Operator can run production only with the real payment provider; the payment emulation refuses
      to start there

### Languages

- [x] **I18N-01**: User can use the interface in English or in Spanish and switch between them
- [ ] **I18N-02**: Operator can add an interface language by adding translation files, with no code change; this
      covers interface texts, template labels and e-mails

### Running it

- [ ] **OPS-01**: Developer can start the whole product with one docker-compose command
- [ ] **OPS-02**: Operator can run the product on any host that runs Docker, with PostgreSQL as the only data
      store and no service of one cloud provider
- [ ] **OPS-03**: Operator can back up and restore all data with documented commands

## v2 Requirements

Deferred to a later version. Tracked but not in the current roadmap.

### AI

- **AIX-01**: User can upload a resume (PDF or DOCX) or paste its text, and the AI turns it into library entries
  that the user reviews before they are saved
- **AIX-02**: User can be interviewed by the AI about experience that is missing, and it writes library entries
  from the answers

### Cover letters

- **COV-01**: User can write a cover letter per application, built with the styling of the resume's template
- **COV-02**: User can get a cover letter drafted by the AI, as a proposal

### Advanced model

- **ADV-01**: User can tag library items and keep alternative wordings of a bullet or a summary that a resume
  prefers
- **ADV-02**: User can let a resume section pick its items by rules (tags, exclusions, limits, pinned items)
- **ADV-03**: User can put years of experience per tag into a text, counted from the dates of the tagged roles

### Library and templates

- **LIBX-01**: User can add volunteering, awards, publications and courses as their own section kinds
- **LIBX-02**: User can keep the text of a library item in more than one language, and the AI can propose the
  translation
- **TPL-01**: User can choose among more built-in templates, including a two-column layout
- **IMP-01**: User can import the library and the compositions of the owner's CLI tool

### Experience

- **UX-01**: User can use the app with a keyboard and a screen reader (WCAG 2.1 AA)
- **UX-02**: User can use the app on a phone for reading, downloading, small edits and the application log
- **UX-03**: User's edits are saved while typing, with a visible "saved" state
- **UX-04**: User can restore a deleted resume or library item from a trash

## Out of Scope

Explicitly excluded. Documented to prevent scope creep.

| Feature | Reason |
|---------|--------|
| A free canvas designer | It cannot guarantee an ATS-first DOCX and clean text extraction |
| A block layout editor and templates made by users | Not chosen; the designer is settings on built-in templates |
| A full application pipeline (statuses, notes, contacts, reminders, a board) | The tracker stays a basic log |
| LinkedIn import | Not chosen; the AI import of a PDF or DOCX in v2 covers it |
| A public share link of a resume | Not chosen during questioning |
| Plain-text and Markdown outputs | Not chosen during questioning |
| AI credits shown to the user | The owner wants fair-use limits instead |
| A trial that turns paid by itself, and a paywall that appears only at download | The market's worst complaints; limits and prices are shown before work starts |
| A browser extension that captures job postings | High cost; pasting the text is the reliable path |
| Auto-apply and a job board | Another product |
| Native mobile apps | The web app is the product |
| Reusing the code of the CLI tool | The model is built again in C# and React; no Python runs in the product |
| Sign-in through a cloud provider's identity service | The product must run on any host |

## Traceability

Which phases cover which requirements. Filled during roadmap creation.

| Requirement | Phase | Status |
|-------------|-------|--------|
| ACCT-01 | Phase 2 | Complete |
| ACCT-02 | Phase 2 | Complete |
| ACCT-03 | Phase 2 | Complete |
| ACCT-04 | Phase 2 | Complete |
| ACCT-05 | Phase 2 | Complete |
| ACCT-06 | Phase 3 | Complete |
| ACCT-07 | Phase 4 | Complete |
| ACCT-08 | Phase 2 | Complete |
| ACCT-09 | Phase 20 | Pending |
| ACCT-10 | Phase 20 | Pending |
| LIB-01 | Phase 4 | Complete |
| LIB-02 | Phase 11 | Pending |
| LIB-03 | Phase 4 | Complete |
| LIB-04 | Phase 4 | Complete |
| LIB-05 | Phase 5 | Complete |
| LIB-06 | Phase 5 | Complete |
| LIB-07 | Phase 5 | Complete |
| LIB-08 | Phase 5 | Complete |
| LIB-09 | Phase 5 | Complete |
| LIB-10 | Phase 5 | Complete |
| LIB-11 | Phase 5 | Complete |
| LIB-12 | Phase 19 | Pending |
| LIB-13 | Phase 19 | Pending |
| LIB-14 | Phase 19 | Pending |
| RES-01 | Phase 6 | Pending |
| RES-02 | Phase 6 | Pending |
| RES-03 | Phase 8 | Pending |
| RES-04 | Phase 8 | Pending |
| RES-05 | Phase 9 | Pending |
| RES-06 | Phase 9 | Pending |
| RES-07 | Phase 17 | Pending |
| RES-08 | Phase 11 | Pending |
| RES-09 | Phase 12 | Pending |
| RES-10 | Phase 11 | Pending |
| RES-11 | Phase 6 | Pending |
| RES-12 | Phase 6 | Pending |
| CON-01 | Phase 7 | Pending |
| CON-02 | Phase 13 | Pending |
| CON-03 | Phase 7 | Pending |
| OUT-01 | Phase 7 | Pending |
| OUT-02 | Phase 10 | Pending |
| OUT-03 | Phase 14 | Pending |
| VER-01 | Phase 14 | Pending |
| VER-02 | Phase 14 | Pending |
| VER-03 | Phase 14 | Pending |
| VER-04 | Phase 15 | Pending |
| VER-05 | Phase 16 | Pending |
| VER-06 | Phase 16 | Pending |
| APP-01 | Phase 17 | Pending |
| APP-02 | Phase 17 | Pending |
| APP-03 | Phase 17 | Pending |
| CHK-01 | Phase 18 | Pending |
| CHK-02 | Phase 18 | Pending |
| CHK-03 | Phase 18 | Pending |
| CHK-04 | Phase 18 | Pending |
| AI-01 | Phase 24 | Pending |
| AI-02 | Phase 23 | Pending |
| AI-03 | Phase 21 | Pending |
| AI-04 | Phase 24 | Pending |
| AI-05 | Phase 21 | Pending |
| AI-06 | Phase 22 | Pending |
| AI-07 | Phase 22 | Pending |
| AI-08 | Phase 21 | Pending |
| AI-09 | Phase 25 | Pending |
| PLAN-01 | Phase 26 | Pending |
| PLAN-02 | Phase 27 | Pending |
| PLAN-03 | Phase 28 | Pending |
| PLAN-04 | Phase 28 | Pending |
| PLAN-05 | Phase 27 | Pending |
| PLAN-06 | Phase 29 | Pending |
| PLAN-07 | Phase 26 | Pending |
| PLAN-08 | Phase 30 | Pending |
| PLAN-09 | Phase 30 | Pending |
| PAY-01 | Phase 31 | Pending |
| PAY-02 | Phase 32 | Pending |
| PAY-03 | Phase 32 | Pending |
| I18N-01 | Phase 1 | Complete |
| I18N-02 | Phase 12 | Pending |
| OPS-01 | Phase 33 | Pending |
| OPS-02 | Phase 34 | Pending |
| OPS-03 | Phase 34 | Pending |

**Coverage:**
- v1 requirements: 81 total
- Mapped to phases: 81
- Unmapped: 0

---
*Requirements defined: 2026-12-25*
*Last updated: 2026-12-30 after the decision on where the work runs and the roadmap traceability*
