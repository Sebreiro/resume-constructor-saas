# 0003 Interface translations

Status: Accepted, 2026-12-30

## Context

The interface of Resume Constructor is in English and in Spanish at launch, and more languages follow. Until now the
app wrote its texts as English literals in its components, so a text could not be translated, and nothing showed
which texts a new language needs.

Every screen of every later version shows texts, so the way a text is written, stored and read is fixed before the
first real screen is built. A user picks the language, and the pick has to hold after a reload, before the app has
accounts to keep it in.

## Decision

- **Library.** The app uses `i18next` with `react-i18next`, both pinned to an exact version. No loader package and
  no language detector package is added: the texts are bundled, and the detection is a small function of the app.
- **One module.** `src/shared/i18n/` is the only module that imports the library. It holds the one translation
  instance of the app and exports what the other modules use: the start function, the provider, the hook that gives
  a component its texts, the list of languages, the function that switches the language, and the language select.
- **Files.** The texts are JSON files under `src/shared/i18n/locales/<language>/<namespace>.json`: one folder per
  language (`en`, `es`), and one namespace for the texts every screen shares (`common`) plus one per feature. The
  files are imported statically, so they are part of the app's bundle. English is the source language: the keys are
  typed from the English files, so a wrong key at a call and a key that another language lacks both fail the type
  check. A new text goes into every language in the same change.
- **The language of a visit.** It is the saved choice; else the first language of the browser's list that the app
  has, where a region tag such as `es-MX` counts as its language; else English. English is also the fallback for a
  text that a language lacks.
- **The saved choice.** A switch writes the language code to `localStorage` under the key
  `resume-constructor.language`. A missing or unknown value, and storage that cannot be read or written, fall back to
  the detection and raise nothing.
- **The address.** The language is not part of the address: no path prefix and no query parameter. A switch applies
  at once, with no reload, and the `lang` attribute of the page follows it.
- **Spanish.** There is one neutral Spanish under the code `es`, for readers in Spain and in Latin America. Where a
  text speaks to the user it uses the informal "tú", and it avoids direct address where it can. The product name is
  not translated.
- **Checks.** Three checks guard the texts. A lint rule fails on a text a user reads that is written in a component
  and not in the translation files:
  [the screen text rule](../rules.md#screen-text-lives-in-the-translation-files). That check covers production
  components only. Test files are outside it, because a test asserts the visible texts by their literal values. This
  is the one test-only exception to the rule that
  [tests follow every production lint rule](../rules.md#tests-follow-every-production-lint-rule) (F-21), recorded in
  the rule matrix as exemption [FX-33](../rule-matrix.md#fx-33). A check fails when a language lacks a file or a key
  that another language has, holds an empty text, or uses other placeholders. A lint rule fails on an import of the
  library outside `src/shared/i18n/`:
  [the import rule](../rules.md#only-the-shared-i18n-module-imports-the-translation-library).

## Consequences

- Every screen text goes through the module's hook, its key format and its JSON file format. A change of the
  library touches one module; a change of the key format or of the file format touches every screen.
- A component test wraps what it renders in the module's provider. A test file under `src/` outside the module
  cannot import the library either.
- The compiler checks the key of a text. It does not check the values that a text interpolates.
- Both languages are in the first load. Loading the files of a language on demand is a change inside the module,
  made when the size of the first load asks for it.
- The choice is kept in one browser. Another device, or a browser with cleared storage, starts from the detection
  again, until the account keeps the language.
- If public pages later need one address per language, every route and every link changes.
- The first texts in both languages are drafts. The Spanish variant and its wording stay open to a later record.
