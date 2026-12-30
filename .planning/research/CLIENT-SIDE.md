# Client-Side Research: Can Most of the Work Run in the Browser?

**Project:** Resume Constructor
**Question from the owner:** Can most of the work run in the browser instead of on the server, and will it be good
enough? It would save server load. Saving of data stays on the server.
**Researched:** 2026-12-25
**Confidence:** MEDIUM (the key numbers were measured today, on one machine and one test document)

## Short answer

- **Can it run in the browser? Yes, almost all of it.** Typst compiles in the browser as WebAssembly, on the same
  Typst version as the server (0.15.1). A warm compile of a two-page resume took 5 to 30 ms in Edge and Firefox.
  The layout was the same as the server's PDF. The bytes were not.
- **Is it good enough? For the live preview, yes. For files that leave the product, no.** The release guarantee,
  the block on unconfirmed AI content, the paid outputs and the usage limits need a party the user cannot change.
  That party is the server.
- **How much server load is saved? Little.** One server render costs about 50 ms of CPU and 19 MB of memory
  (measured). One 2 vCPU machine at about 4 EUR a month can render previews for thousands of daily users. AI costs
  about fifty times more than rendering.
- **Recommended: Option B in a narrow form, "the browser draws, the server decides".** The server keeps the one
  resolver, every check, every gate and the building of every file that is downloaded or released. The browser
  takes one job: it compiles the live preview with Typst WebAssembly in a Web Worker. The server preview stays as
  the fallback. Build the server path first, because every option needs it.
- **Do it for the speed of the preview, not for the bill.** The first research round ruled Typst in the browser
  out because typst.ts was on Typst 0.14.2. That reason is out of date: release candidate 0.8.0-rc4 is on 0.15.1.
- **Not recommended:** Option C (the browser builds everything), and a second resolver in TypeScript.

## How to read this file

- **HIGH** means an official source was read today, or the thing was measured today. A measurement is HIGH only
  for the machine and the document it was made on.
- **MEDIUM** means several sources agree. **LOW** means one source, or an estimate of this research.
- Every number marked "measured" comes from one laptop: AMD Ryzen 7 5800H (8 cores), Windows 10, Node 24.22.1,
  Edge 159 (Chromium) and Firefox 162. The test document is a two-page A4 resume: 4 jobs with 5 bullets each,
  a summary, skills, education and languages, passed to the template as JSON, set in Libertinus Serif.
- "CPU 4x" and "CPU 6x" mean the browser's CPU throttle. It stands in for a slow laptop or a phone.
- **Not measured:** WebKit (Safari). The browsers of the repository's tests were not installed on this machine.
  A real phone. A Linux server. Treat these as open until the spike.
- Sources are numbered in the last section, as [S1], [S2] and so on.

## 1. Per kind of work: can it run in the browser, with what, and how well?

| Kind of work | Browser technology | Quality against the server | What the server still does |
|--------------|--------------------|----------------------------|----------------------------|
| **Resolve a resume** (selection, order, rewordings, derived resumes, fragments, the computed value, the anonymized variant) | Three ways, compared in section 4: a second resolver in TypeScript; the C# resolver as WebAssembly (measured: 1.47 MB compressed, 0.3 s start, 6 ms a call); or no resolver in the browser at all | Same result only if the rules are one source. A TypeScript twin can drift. The C# WebAssembly build is the same code but runs in an interpreter | **Everything, in the recommendation.** The server resolves in milliseconds and sends the resolved resume and the render view. AI, the release gate, compare and export all need the resolver on the server anyway |
| **Live preview** | `@myriaddreamin/typst-ts-web-compiler` 0.8.0-rc4 (Apache-2.0, on Typst 0.15.1) in a Web Worker. 8.30 MB over the wire with Brotli (28.8 MB raw), plus about 0.8 MB of fonts per family. Shown with `pdfjs-dist` 6.5.438, which the server design uses too. One maintainer, last commit 2026-11-09, no stable release on Typst 0.15 yet | **Faster than the server.** Warm compile 5 to 30 ms on a desktop, 24 to 130 ms at CPU 4x to 6x. Same text positions and page count as the server PDF on the test document (HIGH for that document). Not the same bytes | Sends the render data. Keeps the server preview as the fallback. Builds the real file for download and release |
| **Final PDF** | The same compiler. Tagged PDF, PDF/A-2b and PDF/UA-1 export worked in the WebAssembly build (measured; not checked with a validator) | Technically equal. But the browser's file is not the server's file, and a user can change the client | **Builds it.** Only a server-built PDF passes the gate, counts against limits and goes into a release |
| **DOCX** | `docx` 9.21.0 (MIT, about 68 KB compressed for the parts used, very active: published 2026-12-24). Wrote real `Title`, `Heading 1`, `Heading 2` styles, a numbering part, a hyperlink and a right tab stop, with no table and no text box (measured) | Good enough for an ATS-first file. Less control than the Open XML SDK, and no validator | **Builds it** with `DocumentFormat.OpenXml`, checked by `OpenXmlValidator`. DOCX is also a paid output in the pricing proposal |
| **Spelling** | While typing: the browser's own checker (no download). As a check: `nspell` 2.1.5 (MIT, 4 KB, last release 2022) with Hunspell dictionaries: English 163 KB, Spanish 192 KB compressed. Load time 0.13 s for English and 0.86 s for Spanish on a desktop, 12 to 37 MB of memory (measured) | Close, not equal. `nspell` reads the same dictionaries but is not full Hunspell and is not maintained. The browser's own checker differs per browser and gives no list | **Runs the check** (`WeCantSpell.Hunspell`), with the user's word list from the database. It costs milliseconds. Nothing is gained by moving it |
| **Content lint** (date gaps, overlaps, long bullets, duplicates) | Plain TypeScript, no library | Equal, if written once. Written twice it drifts | **Runs it** on the resolved resume and returns codes with the composer query. Milliseconds |
| **Page-limit check** | The local compile gives the page count at once | Equal while the layout is equal (it was, on the test document) | Checks the count of the file it builds. That count is the one that blocks or warns at release |
| **ATS text-extraction check** | PDF: `pdfjs-dist` text extraction (measured: 320 text items from the two pages in 70 to 240 ms). DOCX: `fflate` 0.8.4 (MIT) to unzip, then read `word/document.xml` | Comparable for a hint. `pdf.js` and PdfPig are different extractors; two extractors are better than one | **Runs the check on the files it built**, with PdfPig and the Open XML SDK. A check of a file the browser built proves nothing about the file that is released |
| **Compare** two resumes or releases | The item-level diff needs two resolved resumes. The word-level diff inside a reworded item: `diff` 10.0.1 (BSD-3-Clause, 3 KB, active) | Equal | **Computes the item-level diff** (it holds the release snapshots, and compare is a paid feature in the pricing proposal). The browser only draws the word-level diff |
| **File naming** | A ten-line function | Equal | **Names the file** in the download response. The browser shows the name the server gave |
| **History and undo** | None that helps. Ctrl+Z inside a text field stays the editor's own | Not comparable. History is stored data | **All of it.** The change log is written in the same transaction as the change. Undo is a new change |
| **Match score** against a posting | String matching of posting keywords against resume text, in TypeScript | Equal for the arithmetic. The keywords come from an AI call | **All of it.** The keyword extraction is an AI call, and the score reads the resolved resume |

The pattern in the table: only two rows are expensive on a server, the preview and the final PDF. Every other row
costs milliseconds on the server. Moving those rows saves nothing and adds a second implementation.

## 2. Typst in the browser

### What exists

| Package | Version | Typst inside | Licence | State | Confidence |
|---------|---------|--------------|---------|-------|------------|
| `@myriaddreamin/typst-ts-web-compiler` (typst.ts) | 0.7.0 (stable, 2026-06-01) | 0.14.2 | Apache-2.0 | Not usable: wrong Typst version | HIGH [S1][S3] |
| `@myriaddreamin/typst-ts-web-compiler` (typst.ts) | 0.8.0-rc4 (release candidate, 2026-11-09) | **0.15.1** | Apache-2.0 | Works (measured). A release candidate: the last stable release is 0.7.0 | HIGH [S1][S3] |
| `typst-wasm` | 1.0.0 (2026-07-17) | Not stated | MIT | Young project, 48 stars, last push 2026-07-24. Not tested here | MEDIUM [S1][S8] |
| Anything official from Typst | None | — | — | Typst publishes no npm package and no WebAssembly build. Its web app is closed source. Whether it compiles in the browser was not confirmed | MEDIUM [S9] |

Facts about typst.ts that matter:

- **It is a fork, not the upstream compiler.** The build replaces the Typst crates with a fork that is 8 commits
  ahead of the tag `v0.15.1`. The commits touch 18 files, among them the line-breaking code and the frame code.
  The commit titles say "record label position", "add extra content hint" and "expose function details".
  HIGH [S4].
- **One maintainer.** 1,279 stars, 74 open issues, last commit on 2026-11-09. It followed Typst 0.15.0 within two
  weeks, as a release candidate. It followed Typst 0.15.1 (2026-07-17) only on 2026-11-09, almost four months
  later. Its last stable release is 0.7.0 of 2026-06-01, on Typst 0.14.2. HIGH [S2][S3].
- **Typst CLI 0.15.1 is still the newest Typst** (released 2026-07-17). HIGH [S2].

### Size

| File | Raw | Gzip | Brotli | Confidence |
|------|-----|------|--------|------------|
| Compiler WebAssembly, 0.8.0-rc4 | 28.77 MB | 10.53 MB | **8.30 MB** | HIGH (measured from the npm tarball) |
| Compiler WebAssembly, 0.7.0 | 27.01 MB | 10.34 MB | 7.69 MB | HIGH |
| Renderer WebAssembly, 0.8.0-rc4 (only for drawing without a PDF) | 1.22 MB | 0.47 MB | 0.40 MB | HIGH |
| JavaScript glue, bundled and minified | 34 KB | — | 9 KB | HIGH |
| One font family, four styles (Libertinus Serif, OTF) | 1.19 MB | — | 0.82 MB | HIGH |
| `pdfjs-dist` 6.5.438 viewer and worker (also needed by the server design) | 1.66 MB | 0.49 MB | 0.45 MB | HIGH |

- The first open of the composer downloads about **9.1 MB** more than the server design: the compiler and one font
  family. That is about 7 s at 10 Mbit/s, 4 s at 20 Mbit/s and 1.5 s at 50 Mbit/s (arithmetic). After that the
  browser cache holds it.
- Fonts cannot be shipped as WOFF2 subsets. Typst reads whole TTF and OTF files. Each font the settings offer
  (CON-02) is one more family to download, on demand. LOW (own knowledge of Typst's font loading).
- By default typst.ts downloads its fonts from a public CDN (`cdn.jsdelivr.net`). That must be switched off
  (`disableDefaultFontAssets`) and the product's own fonts loaded from its own origin. HIGH (read in the package
  source, and done in the test) [S1].
- One blog post about a resume editor built this way reports 13 MB of WebAssembly and font loading that took
  "tens of seconds" on a bad network when fonts came from a CDN. LOW [S10].

### Speed (measured)

| Where | Start: fetch and compile the WebAssembly | Load fonts, create compiler | First PDF | **Cold total** | **Warm PDF, small edit** (median / worst) | Warm PDF, edit that reflows a page |
|-------|------|------|------|------|------|------|
| Edge 159, Web Worker | 144 ms | 36 ms | 231 ms | **412 ms** | **6 / 21 ms** | 8 / 11 ms |
| Firefox 162, Web Worker | 279 ms | 51 ms | 31 ms | **361 ms** | **8 / 21 ms** | 8 / 11 ms |
| Edge 159, CPU 4x | 348 ms | 170 ms | 1,657 ms | **2,183 ms** | **24 / 126 ms** | 28 / 69 ms |
| Edge 159, CPU 6x | 544 ms | 200 ms | 1,360 ms | **2,113 ms** | **47 / 126 ms** | 121 / 217 ms |
| Node 24 (same engine as Chromium) | 36 ms | 46 ms | 219 ms | 302 ms | 9 / 31 ms | — |

- All files came from the same machine, so the download time is not in these numbers.
- "Warm" means the compiler stays alive in the worker between edits. Typst remembers the parts of the layout
  that did not change. That is the incremental compile: no extra code is needed for it. HIGH (measured).
- The compiler must be told to drop old cache entries after each compile (`evictCache`). Without it a long
  editing session runs out of WebAssembly memory. The package documents this. HIGH [S1].
- The one blog post that gives a number reports 200 to 400 ms per compile for a one-page resume. That matches the
  cold compile here, not the warm one. LOW [S10].

### Memory

- The compiler's WebAssembly memory was **22 MB** after 60 compiles, in Edge and in Firefox. HIGH (measured).
- The whole Node process grew by about 100 MB, which includes the compiled machine code. HIGH (measured).
- Phones: WebKit bug reports say only about 300 MB is reliably available to a WebAssembly page on iOS, and that
  the limit depends on memory pressure. This compiler is far below that. MEDIUM [S14]. Not tested on a phone.

### Web Worker

It runs in a Web Worker (measured in Edge and Firefox). It must: a 28 MB module that takes up to 2 s to start on
a slow CPU would freeze the page on the main thread.

### Browser engines

| Engine | Result | Confidence |
|--------|--------|------------|
| Chromium (Edge 159) | Works, in a worker and on the main thread | HIGH (measured) |
| Firefox 162 | Works, in a worker | HIGH (measured) |
| WebKit (Safari) | **Not tested.** WebAssembly itself is supported. This is the main open point for the spike | LOW |

### Same file in the browser and on the server?

| Comparison | Result | Confidence |
|------------|--------|------------|
| Typst CLI, twice, fixed timestamp | Byte-identical | HIGH (measured) |
| WebAssembly build, twice, fixed timestamp | Byte-identical | HIGH (measured) |
| Typst CLI with built-in fonts against the CLI with the same fonts from a folder | Byte-identical | HIGH (measured) |
| **Typst CLI against the WebAssembly build**, same Typst version, same fonts, same input, same timestamp | **Not byte-identical** (44,975 against 44,991 bytes). **Same layout:** all 320 text items have the same text and the same position to 0.001 pt, and both files have two pages | HIGH for this one document |

- The cause of the byte difference was not found. The fork is the likely reason.
- So the honest promise for a browser preview is "the same pages", not "the same file". A test must prove it for
  every template and fixture: build both, extract text with positions, compare.
- The WebAssembly build takes the same options as the CLI for a fixed timestamp, PDF standards and tags
  (`creation_timestamp`, `pdf_standard`, `pdf_tags`). HIGH (read in the source and used in the test) [S5].

### Tagged PDF and PDF/A

Tagged PDF is on by default in the WebAssembly build, as in the CLI. Export with `a-2b` and with `ua-1` worked
and wrote the matching markers into the file. HIGH (measured). The files were not run through a PDF/A validator.

### Can the preview skip the PDF?

- Yes. The compiler can write a "vector" format instead of a PDF (measured: 7 to 9 ms warm, 115 KB), and the
  renderer package draws it to canvas or SVG and updates only what changed. MEDIUM [S6]; the drawing step was
  not measured here.
- **Not recommended.** Building the PDF is just as fast (6 to 9 ms warm). The PDF path needs no second
  WebAssembly module, uses the same viewer for the local and the server preview, and lets a test compare like
  with like. The renderer also has two open security reports about script injection through links and titles in
  its SVG and HTML output. HIGH for the existence of the reports [S7].

## 3. DOCX in the browser

| Library | Version | Licence | What it is | Fit for an ATS-first DOCX |
|---------|---------|---------|------------|---------------------------|
| `docx` | 9.21.0 (2026-12-24), 6,042 stars | MIT | Builds a document from code | **Yes.** See the test below |
| `docxtemplater` | 3.72.0 | MIT (core; some modules are paid) | Fills a hand-made `.docx` template | Possible: the template file carries the styles. Loops over jobs and bullets work; fine control does not |
| `docx-templates` | 4.15.1 | MIT | The same idea | As above |
| `html-to-docx` | 2.0.0 | MIT | Converts HTML | No. The styles are what the converter decides, which is the opposite of the ATS rule |

All versions and licences: HIGH [S1].

**Test of `docx` 9.21.0 (measured).** A document with a title, two heading levels, a line with a right-aligned
date, three bullets and a link was built in 32 ms and is 10 KB. Inside the file:

- paragraph styles `Title`, `Heading1`, `Heading2` and `ListParagraph`, all defined in `styles.xml`;
- a numbering part with a real bullet list, and `numPr` on each bullet;
- a hyperlink as a relationship with an external target;
- a right tab stop, and a language tag;
- no table, no text box, no drawing.

**Against `DocumentFormat.OpenXml` 3.5.1:**

| Point | `docx` (npm) | `DocumentFormat.OpenXml` |
|-------|--------------|--------------------------|
| Real heading styles, lists, links, tab stops | Yes (measured) | Yes |
| Control | High. It always adds parts the product does not need (footnotes, endnotes, a theme, a long style list) | Total: the product writes exactly the XML it decides |
| Checking a built file | No validator | `OpenXmlValidator` in tests |
| Reading a DOCX (text extraction for the ATS check) | Not its job; needs `fflate` plus XML reading | Same package |
| Maintenance | Very active, one main author | Microsoft |
| Size | About 68 KB compressed in the browser | No cost to the browser |
| Runs where | Browser and Node | Server |

**Conclusion.** `docx` is good enough to build an ATS-first DOCX in the browser. It is not a reason to move the
DOCX there. A DOCX costs the server milliseconds and no process start. Building it in the browser would mean a
file the server never saw, in a format that is a paid output. Keep `DocumentFormat.OpenXml` on the server.

## 4. Where the shared logic lives

The resolver and the checks are rules. If the browser resolves by itself, the rules must exist there too.

| Way | Size and start-up | Risk | Effort | Verdict |
|-----|-------------------|------|--------|---------|
| **(a) TypeScript only; the server stores what the browser sends** | Small | The server cannot resolve. So it cannot run the release gate on what will be printed, build a release, run AI on a resume, compare, or check anything. Every guarantee moves to code the user controls | Lowest | **No.** It removes the product's promises |
| **(b) Written twice, in C# and TypeScript, kept equal by shared test cases** | Small (tens of KB) | Drift. The merge rules of derived resumes are named the hardest design in the product; they would exist twice for ever. The frontend's coverage gate (90% of lines) applies to the second copy too | About 1.7 times the resolver work, and double upkeep | Only if an instant preview without a server round trip becomes a must |
| **(c) The C# logic compiled to WebAssembly, called through `[JSExport]`, no Blazor** | **Measured:** 4.62 MB raw, **1.47 MB Brotli**, 13 files, for a minimal module that uses `System.Text.Json` and LINQ (trimmed, invariant culture, no AOT). Cold start 0.29 to 0.34 s on a desktop, 1.4 s at CPU 4x, 2.6 s at CPU 6x. One call that resolves 200 items: 6 ms warm on a desktop, 90 ms at CPU 6x, because the code runs in an interpreter. A real resolver would be larger: 2 to 3 MB is a fair guess | One source of truth. The APIs are supported by Microsoft; only the project templates are called experimental [S11]. It adds a .NET build to the frontend build, which today needs no .NET. It worked under a strict policy with `'wasm-unsafe-eval'` only (measured) | Medium: build wiring, a worker, tests in three engines | The best of the five **if** a resolver in the browser is ever needed. Not needed in the recommendation |
| **(d) The TypeScript logic also runs on the server** | Server side: Jint 4.18.2 (BSD-2-Clause, a managed interpreter, targets .NET 10, 99.9% of its conformance tests) needs no extra runtime [S12]. Node would be an extra runtime, which the owner does not want | The core rules of the product would live in JavaScript inside .NET. The backend's analyzers, architecture tests and the Domain rules would not see them. Jint's own text says it is not a security boundary | Medium to high, and against the decision "the model is built again in C#" | **No** |
| **(e) A core in Rust, compiled to WebAssembly for both sides** | Small module. The server would host it with Wasmtime (NuGet 51.0.2) | A third language that nobody on the project writes. Against "one stack" | Highest | **No** |

**Recommendation: none of the five in v1. Keep the rules in C# on the server, once.**

- The resolver takes milliseconds because one user's data is small. It is not server load worth saving.
- Every edit is saved to the server anyway. The answer to that save can carry the new resolved resume and the
  render data. The browser then only compiles.
- The cost is one network round trip between an edit and the new preview. If that delay is ever felt as too
  slow, take way (c) first and way (b) second.

## 5. What the server must keep, whatever is moved

The browser is under the user's control. A user can open the developer tools and change any code and any data the
browser holds. So a rule is only a rule if the server applies it.

| Thing | If the browser does it | What it means | Who must do it |
|-------|------------------------|---------------|----------------|
| **Paid outputs** (DOCX, the anonymized variant, compare, paid templates) | A changed client unlocks anything it can build by itself | For a consumer product the loss is small: few users patch a web app. But it cannot be measured or stopped, and "paid" becomes a request, not a rule. Security writers agree on one line: a check in the client is only there so that honest users do not see buttons they cannot use; every paid ability is checked on the server [S15]. MEDIUM | Server |
| **Unconfirmed AI content cannot be released or downloaded** (AI-07) | With a compiler in the browser, a user who edits the client can build a clean PDF of text they did not confirm | This cannot be prevented once a compiler is in the browser. It is the same act as copying the text into Word. The rule protects against an accident, not against the owner of the resume. What stays absolute: nothing the **product** hands out (a download, a release, a file in the application log) contains unconfirmed content | Server gate, in the domain layer, as designed |
| **What a release stores** | The browser uploads the files it built | "Exactly as it was" still holds, because the bytes are stored. But the server cannot know that the file matches the frozen content. Any file could be stored as "release 1.0.2". To check it the server must build the file again, and then the upload was pointless | Server builds, in the release transaction |
| **Giving a release again exactly** | — | Holds in every option, as long as the built bytes are stored | Server stores the bytes |
| **The change log** | The browser reports its changes | A log the user's client writes is not a history. Undo depends on it | Server, in the same transaction as the change |
| **The data export** (ACCT-09) | — | It is a server job over stored data. No option changes it | Server |
| **Counting usage for limits** (resumes, releases, AI, downloads) | A count kept in the browser can be reset | Only actions that reach the server can be counted. A file built locally is never counted | Server |
| **AI calls and payments** | Never from the browser | The provider key and the payment secret cannot be in client code | Server |

The other direction, the Typst sandbox:

- Today's design compiles user text with Typst on the server at every pause in typing. The text arrives as JSON
  data, never as markup, and Typst has no shell and no network. The remaining risk is a compile that eats CPU or
  memory. That is why the first round asked for limits and an isolated process.
- In the browser the compiler runs inside the WebAssembly sandbox of the user's own tab. A hostile input can
  only hurt its author. That removes the risk for every compile that moves to the browser.
- In the recommendation the server still compiles, but only for downloads and releases: a few times per
  session, not at every pause. The limits and the isolation stay. A strict per-user rate limit then costs the
  user nothing. Only Option C removes the server sandbox completely.

How other products deal with it:

- Reactive Resume (open source, about 47,000 stars) states for its version 6 that PDF generation runs "in the
  browser and on the server" with one engine, and that it no longer needs a headless browser service. That is
  the split recommended here. HIGH for the statement [S16].
- OpenResume runs only in the browser and has no accounts and nothing to sell. That is Option C, and it fits a
  free tool. HIGH for the statement [S16].

## 6. How much server load is really saved

### One server render (measured)

Typst CLI 0.15.1, the official binary, the two-page test resume, 30 runs:

| Case | Wall time | CPU time | Peak memory |
|------|-----------|----------|-------------|
| `typst compile` to PDF, built-in fonts only (`--ignore-system-fonts`) | **57 ms** (51 to 76) | **about 47 ms** | **19 MB** |
| The same with `--jobs 1` | 58 ms | about 47 ms | 17 MB |
| The same to SVG | 59 ms | about 47 ms | 18 MB |
| Process start only (`typst --version`) | 30 ms | about 16 ms | 2 MB |
| The same compile **with** the system fonts scanned | 240 to 950 ms | about 156 ms | 20 MB |

- About half of the wall time is the process start, on Windows. A Linux server starts a process faster. LOW.
- `--ignore-system-fonts` is not only for repeatable output. Without it a render is five to fifteen times slower.
- CPU time on Windows is reported in steps of 15.6 ms, so "47 ms" means "between 31 and 47 ms".
- This closes the largest gap of the first research round ("render time is not measured"): **the server preview
  is fast enough.**

### What a small machine can serve (estimates, LOW)

Assumptions: a cloud vCPU is slower than this laptop's core, so one render costs 120 ms of CPU there. An active
user causes about 8 preview renders a minute (a 500 ms debounce, one render per pause, a cache by content hash).
A user edits for about 20 active minutes a day.

| Quantity | Value |
|----------|-------|
| CPU for one actively typing user | 8 × 0.12 s = about 1 CPU-second a minute = **1.6% of one vCPU** |
| Users typing at the same moment that one vCPU can serve | about 60 |
| The same for 2 vCPU, with nothing else on the machine | about 125 |
| Renders in a 30-minute session | about 150, or 18 CPU-seconds |
| 1,000 daily active users | about 19,000 CPU-seconds a day = **22% of one vCPU on average**, under one vCPU at a peak of three times the average |
| Memory | 19 MB per running render; four at once is under 100 MB |

One 2 vCPU machine, which also runs the API and the database, should carry the previews of **one to a few
thousand daily active users**. Before that limit the fix is cheap: a second machine of the same size.

### Against everything else

| Cost | Size | Confidence |
|------|------|------------|
| A 2 vCPU, 4 GB cloud machine | about 3.50 to 4.50 EUR a month | MEDIUM [S17] |
| Preview rendering for 1,000 daily active users | a quarter of that machine: **about 1 EUR a month** | LOW (estimate) |
| AI for one paying user in a typical month, mid-tier model | about 2.08 USD (`PRICING.md`) | LOW (estimate of the first round) |
| AI for 1,000 daily active users, if 3% pay | about 60 USD a month | LOW |

**The saving is small.** Moving the preview to the browser saves about 1 EUR a month per thousand daily users.
AI costs about fifty times more. The database, backups and e-mail also cost more than rendering.

What moving the preview does change on the server:

- Typst runs drop by about fifty times (a few final builds per session in place of about 150 previews).
- A burst of users can no longer slow each other's preview.
- The per-user limit on concurrent renders stops being something the user can feel.

### The delay the user feels

Both paths wait for the same debounce after the last key. After it:

| Step | Server preview | Browser preview |
|------|----------------|-----------------|
| Send the edit, get the answer | 30 to 200 ms (network) | The same round trip, because the server resolves. Zero only with a resolver in the browser |
| Build the PDF | 60 to 150 ms (process start and compile), more when the server is busy | **5 to 30 ms** on a desktop, 24 to 130 ms on a slow CPU (measured) |
| Bring the PDF to the browser | one more response of about 45 KB | none |
| Draw it with `pdf.js` | the same in both | the same in both |
| **Total after the debounce** | **about 200 to 500 ms** | **about 50 to 250 ms**, and the same on a slow or far-away server |

- The browser preview is about twice as fast, and it does not get slower when the server is busy. It allows a
  shorter debounce.
- The price is paid once: about 9 MB to download, and 0.4 s (desktop) to 2 s (slow CPU) to start the compiler
  when the composer opens. Until the compiler is ready, the server preview can show the first page.

## 7. Risks of the browser route

| Risk | What was found | Mitigation |
|------|----------------|------------|
| **First-load size and time** | About 9.1 MB more on the first open of the composer; then cached. Cold start 0.4 s on a desktop, about 2 s at CPU 4x to 6x (measured) | Load it only in the composer, in a worker, after the page is usable. Serve it with Brotli and a long cache lifetime under a hashed file name. Show the server preview until it is ready |
| **Old devices and phones** | Warm compile at CPU 6x: 47 to 130 ms, still fine. Memory 22 MB. No real phone was tested. Phone pages are a v2 requirement (UX-02) | A capability check at start: no WebAssembly, low memory, or a start that takes too long → the server preview. A setting to switch the local preview off |
| **Differences between engines** | Chromium and Firefox gave the same numbers and the same file size. **WebKit was not tested** | The spike runs the worker in the repository's own tests on all three engines. If WebKit fails, WebKit users get the server preview |
| **Test work** | The component tests run in a real Chromium, so the real compiler can run in them. The coverage gate (90% of lines) covers the new worker code. The browser tests on three engines need at least one test that edits and sees a new preview | A layout parity test in CI: build every fixture with the CLI and with the WebAssembly build, compare text positions and page count. Budget for it: the test matrix of every template doubles |
| **Font licences** | Fonts are sent to every browser as whole files. The OFL allows bundling fonts with software and serving them from a website, and asks for the copyright and licence text to go with them (OFL FAQ 1.4, 1.8, 1.20, 2.1). Converting or subsetting a font is a "modified version" and may not keep a reserved name (2.2, 2.6). Typst needs the unmodified file, so that case does not arise. HIGH [S13] | Only OFL or Apache fonts, as already decided. Add a column "may be served to browsers" to the font register. Serve the licence files beside the fonts. Never ship a font from Windows or a paid font without a web licence |
| **Template source readable by anyone** | The `.typ` files must be sent to the browser. Anyone can read and copy them | Accept it for v1: one classic template has little to protect. For later paid templates: send a template's source only to users who may use it, and show others a server-rendered sample |
| **Content Security Policy** | WebAssembly needs `'wasm-unsafe-eval'` in `script-src` (Chrome 97, Firefox 102, Safari 16; 96.9% of users) [S18]. **typst.ts needs more: it fails under that policy, because it calls `new Function`. It needs `'unsafe-eval'`** (measured in Edge on 0.8.0-rc4; the open issue 915 reports the same for 0.7.0, with two fixes proposed in July and November 2026 and not merged) [S7] | A worker is governed by the policy of its own script response, not by the page's policy [S19] (seen in the test: a strict page with a looser worker ran). So `'unsafe-eval'` can be limited to the one worker file, which holds no session and renders no page. Better: wait for the fix, or carry the five-line patch |
| **Browser build and server build on the same Typst version** | The browser build follows typst.ts. typst.ts followed Typst 0.15.1 almost four months late and has no stable release on Typst 0.15. The server cannot upgrade Typst before typst.ts does | Pin both in one place. One CI check that the two versions are equal. The parity test. Accept that Typst upgrades wait for typst.ts, or build the WebAssembly module from upstream Typst (needs a Rust toolchain in the build; not tried here) |
| **A release candidate of a fork, from one maintainer** | See section 2 | The preview is the only thing that depends on it. If it breaks or is abandoned, the switch goes to "server preview" and nothing else changes. That is why the server path is built first |
| **Users whose browser cannot run it** | Every browser that can run the app can run WebAssembly. The real cases are a failed download, a blocked file type on a company network, low memory, and WebKit until tested | **The server preview is the fallback, so both are built.** The extra cost is small, because the server must build the same PDF for downloads anyway: the fallback is that same call |
| **Longer sessions** | Without cache eviction the compiler runs out of memory | Call `evictCache` after every compile; restart the worker if a compile fails |

## 8. Three options, side by side

| | **Option A: the server does everything** | **Option B (narrow): the browser draws, the server decides** | **Option C: the browser does everything it can** |
|---|---|---|---|
| **Resolver, lint, spelling, compare, match score** | Server | Server | Browser, in TypeScript (way a) or twice (way b) |
| **Live preview** | Server-built PDF, shown with `pdf.js` | Browser-built PDF from server-resolved data, shown with `pdf.js`; the server preview is the fallback | Browser |
| **Final PDF and DOCX** | Server | Server | Browser (`typst.ts`, `docx`), uploaded for a release |
| **Release gate, limits, entitlements** | Server | Server | Server, only for what it can see |
| **Data, AI, payments** | Server | Server | Server |
| **Pros** | One engine, one path. The preview is the file. No download. Simplest tests. Measured fast enough (57 ms a render) | Preview about twice as fast and independent of server load. About fifty times fewer Typst runs on the server. No rule exists twice. Every guarantee is unchanged. Can be switched off | No render load at all on the server. No Typst on the server, so no sandbox. Works with a weak connection |
| **Cons** | Every pause in typing costs a server render. A busy server slows every preview. The render service must be isolated and limited from the first day | 9 MB more on the first load. A dependency on a release candidate of a fork. A parity test and three-engine tests. The policy exception for the worker. "The preview is the file" becomes "the preview is the same pages" | The gate on AI content, paid outputs and limits become requests. The server cannot vouch for a release file. Two DOCX writers or a weaker one. The rules live in the browser. The ATS check runs on files the server never saw |
| **Server load from rendering** | About 1.6% of a vCPU per typing user; about 1 EUR a month per 1,000 daily users | About one fiftieth of A, plus the fallback users | None |
| **Effect on the paywall** | Enforced | Enforced. One leak: a technical user can build a clean PDF locally. The clean PDF is free in the pricing proposal | Not enforceable for anything built in the browser |
| **Effect on the release guarantee** | Full | Full: the release is built and stored by the server | "Exactly as stored" holds. "Is what the content says" does not |
| **Effect on AI-07** | Absolute | Absolute for everything the product hands out. A patched client can print unconfirmed text locally | Weak |
| **Build effort** | Baseline | Baseline plus about two weeks for one developer (LOW): the worker, the font and template assets, the policy, the parity test, the three-engine test, the switch | Higher than A: a second resolver or a move of the rules, a second DOCX path, upload and verification of files, and then the server checks that must come back |
| **Roadmap phases that change** (numbers of `SUMMARY.md`) | None | 5 (rendering and preview): a spike and a second preview source. 1: static file rules for the WebAssembly file and fonts. 10 (template settings): the parity matrix. 11 (checks): where the page count comes from. 20 (hardening): the policy | 4, 5, 6, 7, 11, 12, 13 and 14: nearly every phase after the library |

### Recommendation: Option B, in its narrow form, built in two steps

1. **Step one is Option A's server path.** The resolver, the render view, the Typst CLI behind its port, the
   server preview endpoint, the DOCX writer, the gate. Every option needs these, and the measurement shows the
   server preview is already fast enough to launch on.
2. **Step two adds the browser as a second preview source** behind one small frontend module with a switch:
   local compile where it works, server preview where it does not. It starts with a spike of a few days.

The spike passes when all five hold:

1. The worker compiles the fixture resume in the repository's browser tests on Chromium, Firefox **and WebKit**.
2. The parity test passes on every fixture: same page count and same text positions as the server PDF.
3. The page keeps a policy without `'unsafe-eval'`. The exception is limited to the worker file, or the fix is
   in typst.ts.
4. The composer is usable before the compiler has loaded, and the cold start stays under about 3 s at CPU 4x.
5. The owner accepts a pinned release candidate, or a stable typst.ts on the server's Typst version exists.

Main reasons:

- **The guarantees are the product.** A frozen copy of what was sent, a block on unapproved AI claims and an
  honest paywall are what set this product apart. All three need the server. Option B keeps them whole.
- **No rule is written twice.** The hardest logic, the merge rules of derived resumes, stays in one place.
- **It is reversible.** If typst.ts breaks, lags or is abandoned, the switch goes back to the server preview.
- **It gives the owner what was asked for where it is real:** the only heavy work, the render at every pause,
  leaves the server.
- **Honest about the size of the win:** the money saved is small. The gain is a faster preview and a server
  whose load no longer follows typing.

### What would change the recommendation

- **To Option A for v1, with step two after launch:** the spike fails on WebKit, on parity or on the policy; or
  v1 has to shrink (the first research round already names the size of v1 as its first risk). Nothing is lost:
  step two can be added later without touching the server.
- **Toward a resolver in the browser (way c):** users in tests feel the round trip between an edit and the
  preview as slow, or the product gets a mode without an account.
- **Toward Option C:** the product becomes a free, local-first tool with nothing to enforce. That is another
  product.
- **Toward more trust in the browser build:** Typst publishes an official WebAssembly package, or the product
  builds its own module from upstream Typst and gets byte-identical output on both sides.
- **Toward moving the preview sooner:** production numbers show rendering above about a third of a vCPU for
  long periods.

## 9. What changes in the stack and the architecture if the recommendation is adopted

### `STACK.md`

| Choice | Today | Becomes |
|--------|-------|---------|
| 1. PDF rendering | Typst CLI 0.15.1 for everything; render time "not measured" | Unchanged for downloads and releases. Add the measured numbers (57 ms, 47 ms CPU, 19 MB). State that `--ignore-system-fonts` is required for speed as well |
| 2. DOCX | `DocumentFormat.OpenXml` 3.5.1 on the server | **Unchanged.** `docx` (npm) was tested and is not adopted |
| 3. Live preview | Only the server-rendered PDF. "Typst in the browser: No" | Two preview sources behind one module `src/shared/pdf-preview`: the local Typst compiler in a Web Worker, and the server render as fallback. `pdfjs-dist` draws both. The row "Typst in the browser" changes from "No, wrong version" to "Yes for the preview, never for a file that leaves the product" |
| 8. Text extraction | PdfPig and the Open XML SDK on the server | Unchanged |
| 10. Background work | Outbox worker: mail, payment events, clean-up. Rendering runs in the request | **Unchanged.** No new job. Renders in the request drop to downloads, releases and fallback previews |
| 12. Frontend additions | — | Add `@myriaddreamin/typst.ts` and `@myriaddreamin/typst-ts-web-compiler`, both pinned at `0.8.0-rc4` (Apache-2.0). Not the renderer package and not the all-in-one bundle. A Web Worker module. Default font download from a CDN switched off |
| 13. Spelling | Hunspell on the server; the browser's checker while typing | Unchanged |
| 14. Compare | DiffPlex 1.9.0 on the server for the word-level diff | Optional: draw the word-level diff in the browser with `diff` 10.0.1 and drop DiffPlex. This settles row 15 of the disagreement table in `SUMMARY.md` |
| 16. docker-compose | Caddy serves the app; the `api` image holds the Typst binary, fonts and templates | Caddy also serves the WebAssembly file, the fonts and the template files: hashed names, long cache, Brotli, the `application/wasm` type, and the policy headers (one looser policy for the worker file only). Fonts and templates come from one source folder into both the `api` image and the frontend build |
| "What NOT to use" | "typst.ts in the browser for the preview: built on Typst 0.14.2" | Remove the row. Add: typst.ts 0.7.0 (it is on 0.14.2); typst.ts as the builder of final files; the typst.ts SVG renderer (open injection reports) |
| Version compatibility | typst.ts 0.7.0 ↔ Typst 0.14.2 | typst.ts 0.8.0-rc4 ↔ Typst 0.15.1. New rule: the server's Typst version and the browser's are pinned together and checked in CI |

### `ARCHITECTURE.md`

| Part | Today | Becomes |
|------|-------|---------|
| Resolver (Pattern 2, "where it runs") | On the backend, in the request | **Unchanged.** It is stated as a decision: no resolver in the browser in v1 |
| Live preview flow | The composer query returns the resolved resume and a hash; the browser fetches the PDF by hash | The composer query also returns the **render data**: the exact JSON the server would give to the Typst CLI, with the template key and version. The browser compiles it. `GET /resumes/{id}/preview?h=` stays as the fallback |
| Render view contract | Internal, between Application and the renderers | The render data crosses the HTTP contract. Send it as the finished JSON text plus its hash, so no second mapping exists in the browser. Its contract version now has three readers: the Typst renderer, the DOCX renderer and the browser |
| Templates component | Files shipped in the image | The same bundle is also published as static files, by version. A template version is immutable on both sides |
| Preview cache | In-process cache of preview PDFs by hash | Kept, but only for fallback users. It is no longer the first scaling concern |
| Unconfirmed AI content in the preview | The preview is rendered with visible marks and is never a clean file | The marks are in the render data. State the limit openly: the server gate is absolute for downloads and releases; a changed client can print unmarked text locally |
| Release (Pattern 2, "what a release freezes") | The server resolves, gates, renders and stores | **Unchanged.** The toolchain record gains nothing; the browser build never produces a stored file |
| Checks | Pure checks on the resolved resume; extraction check on built files | Unchanged. The page count in the composer comes from the local compile as a hint; the count that warns or blocks comes from the server-built file |
| PDF engine needs (Pattern 7) | Runs in a Linux container, takes data, bundled fonts, fast, pinned | Add: has a WebAssembly build on the same version, or the preview falls back to the server |
| Anti-pattern 5 | "A preview made by a different renderer than the export" | Reworded: a different **engine** is the anti-pattern. The same engine version in the browser is allowed when a parity test proves the same pages |
| Scaling priorities | First bottleneck: rendering for the live preview | First bottleneck becomes AI concurrency. Preview rendering matters only for fallback users |
| Renderer isolation (row 4 of the disagreement table) | To be decided in the rendering spike | Still decided there. The exposure is lower: a strict per-user rate limit on server builds no longer hurts the editing feel |
| Frontend structure | `shared/pdf-preview/` holds the viewer | It also holds the preview source switch and the worker. The composer feature does not know which source drew the page |

### Requirements and other files touched

- **CON-01** says "the preview is the same file the download gives". With a local preview it must say "the same
  pages", or the release and download dialogs must show the server-built file before the user confirms.
- **`PITFALLS.md`:** pitfall 5 (one engine) gets the parity test. Pitfall 6 (fonts) gets "may be served to
  browsers". Pitfall 10 (renderer power) gets the lower exposure. Three new pitfalls: version drift between the
  two builds, the first-load size, and the policy exception.
- **`SUMMARY.md`:** the stack line "Typst in the browser is ruled out" and the gap "render time is not measured"
  are both out of date.

## 10. Open points the owner must decide

1. **Is the local preview in v1, or right after it?** The server path comes first in both cases. The spike
   decides whether step two fits into v1.
2. **The wording of CON-01.** "The same file" or "the same pages, proven by a test".
3. **Which browser build of Typst.** Pin the release candidate 0.8.0-rc4 of typst.ts; wait for a stable release
   and launch on the server preview; or build an own module from upstream Typst, which adds a Rust toolchain to
   the build.
4. **The policy exception.** Accept `'unsafe-eval'` for the one worker file until typst.ts is fixed, or carry a
   small patch, or wait.
5. **The first-load cost.** Is about 9 MB once, on the first open of the composer, acceptable for the markets
   at launch?
6. **Template source in the browser.** Accept that the one classic template is readable. Decide the rule for
   paid templates before the first one is made.
7. **Phones.** Phone pages are v2. Until then: local preview off on small or weak devices, or on wherever it
   passes the capability check?
8. **What the preview says about itself.** A small "draft preview" label, and the real server-built file shown
   in the release dialog, or no visible difference.
9. **The word-level diff.** Move it to the browser and drop DiffPlex, or keep it on the server.

## 11. What was not verified

- WebKit (Safari), on a desktop and on iOS. No real phone. No low-memory laptop; the CPU throttle stands in.
- The server numbers on Linux and on a real cloud vCPU. The 120 ms planning figure is an estimate.
- More than one test document. Parity was proven for one two-page resume in one font. Long names, other scripts,
  hyphenation and US Letter were not tried.
- The cause of the 16-byte difference between the CLI and the WebAssembly PDF.
- The PDF/A and PDF/UA files against a validator.
- The typst.ts renderer (drawing without a PDF) and `typst-wasm` 1.0.0: read about, not run.
- Whether the Typst web app itself compiles in the browser. No official statement was found.
- The number of preview renders per session. It is an estimate; measure it after launch.
- `nspell` against real Hunspell on Spanish text. The claim that they differ on some words is from memory.

## 12. Sources

All checked on 2026-12-25.

| # | Source | Used for | Confidence |
|---|--------|----------|------------|
| S1 | npm registry (`npm view`, and the package tarballs) for `@myriaddreamin/typst.ts`, `@myriaddreamin/typst-ts-web-compiler`, `@myriaddreamin/typst-ts-renderer`, `typst-wasm`, `docx`, `docxtemplater`, `docx-templates`, `html-to-docx`, `nspell`, `dictionary-en`, `dictionary-es`, `typo-js`, `hunspell-asm`, `pdfjs-dist`, `diff`, `fflate`, `mammoth` | Versions, licences, publish dates, file sizes, type declarations, default font URLs | HIGH |
| S2 | `https://api.github.com/repos/typst/typst/releases` | Typst 0.15.1 (2026-07-17) is the newest; 0.15.0 on 2026-06-15; binary sizes and SHA-256 of the release files | HIGH |
| S3 | `https://api.github.com/repos/Myriad-Dreamin/typst.ts` and its releases; `Cargo.toml` at tags `v0.7.0` and `v0.8.0-rc4` | Which Typst each typst.ts version is built on; stars, open issues, last commit | HIGH |
| S4 | `https://api.github.com/repos/Myriad-Dreamin/typst/compare/typst:v0.15.1...typst.ts/v0.8.1` | The fork: 8 commits, 18 files | HIGH |
| S5 | `https://raw.githubusercontent.com/Myriad-Dreamin/typst.ts/v0.8.0-rc4/packages/compiler/src/lib.rs` and `builder.rs` | PDF options in the WebAssembly build; the `new Function` calls | HIGH |
| S6 | `https://github.com/Myriad-Dreamin/typst.ts` (README) | The vector format, the renderers, the three ways of use, fonts from a CDN by default | MEDIUM |
| S7 | typst.ts issue 915 ("Web compiler can't run under a strict CSP: it requires 'unsafe-eval'", open, 2026-12-10), pull requests 881 and 905 (open), issues 908 and 909 (open) | The policy problem and its state; the injection reports on the SVG and HTML renderer | HIGH |
| S8 | `https://forum.typst.app/t/typst-wasm-compile-typst-in-browsers-node-and-serverless-runtimes/9399` and `https://api.github.com/repos/typst-wasm/typst-wasm` | The second WebAssembly project | MEDIUM |
| S9 | `https://typst.app` and `https://github.com/typst/webapp-issues`, through search | No official WebAssembly package; the web app is closed source | MEDIUM |
| S10 | `https://dev.to/kakutixyz/building-a-privacy-first-resume-editor-with-typst-wasm-and-react-1d13` (2026-05-23) | One team's experience: sizes, compile times, font loading | LOW |
| S11 | `https://learn.microsoft.com/en-us/aspnet/core/client-side/dotnet-interop/?view=aspnetcore-10.0` and `.../wasm-browser-app?view=aspnetcore-10.0` | `[JSExport]` without Blazor in .NET 10; the APIs are supported, the templates are experimental | HIGH |
| S12 | `https://github.com/sebastienros/jint` (README) and `https://api.nuget.org/v3-flatcontainer/jint/index.json`; the same NuGet index for `wasmtime`, `microsoft.clearscript.v8`, `microsoft.netcore.app.runtime.mono.browser-wasm` | JavaScript inside .NET; versions | HIGH for versions, MEDIUM for the project's own claims |
| S13 | `https://openfontlicense.org/ofl-faq/` | Fonts in software and on websites; reserved font names | HIGH |
| S14 | WebKit bug reports 269777, 221530 and 256703, through search | Memory available to WebAssembly on iOS | MEDIUM |
| S15 | `https://freemius.com/blog/how-to-lock-paid-features-in-your-ai-app/`, `https://onsecurity.io/article/pentest-findings-bypassing-freemium-with-client-side-security-controls`, `https://vercel.com/academy/subscription-store/understanding-access-control`, through search | Paid features are enforced on the server | MEDIUM |
| S16 | `https://raw.githubusercontent.com/AmruthPillai/Reactive-Resume/main/README.md` and `https://raw.githubusercontent.com/xitanggg/open-resume/main/README.md` | Where two open-source resume builders build their PDF | HIGH |
| S17 | `https://www.hetzner.com/european-cloud` and `https://www.hetzner.com/cloud/cost-optimized`, through search | The price of a 2 vCPU machine | MEDIUM |
| S18 | `https://caniuse.com/mdn-http_headers_content-security-policy_script-src_wasm-unsafe-eval` | Browser support for `'wasm-unsafe-eval'` | HIGH |
| S19 | `https://developer.mozilla.org/en-US/docs/Web/API/Web_Workers_API/Using_web_workers` | A worker follows the policy of its own script response | HIGH |
| M | Measurements of this research, made in a scratch folder outside the repository: the Typst CLI 0.15.1 binary; typst.ts 0.8.0-rc4 in Node 24, Edge 159 and Firefox 162; a minimal .NET 10 `browser-wasm` module; `docx` 9.21.0; `nspell` 2.1.5; `pdfjs-dist` 6.5.438 | Every number marked "measured" | HIGH for this machine and this document only |
| P | `.planning/PROJECT.md`, `REQUIREMENTS.md` and the research files `SUMMARY.md`, `STACK.md`, `ARCHITECTURE.md`, `PITFALLS.md`, `PRICING.md` in this repository | The current design, the phase numbers, the AI cost figures | — |

---
*Client-side research for: Resume Constructor*
*Researched: 2026-12-25*
