---
phase: 04-library-core
part: frontend-library
reviewed: 2027-01-01
head: 4fd951e
status: issues_found
counts: { critical: 1, warning: 6, info: 10 }
---

# Phase 4 review: the library in the web app

Scope: `src/frontend/user-app/src/features/library` and `src/frontend/user-app/src/api`, without the generated files.
Paths below are relative to `src/frontend/user-app/src`. Every finding comes from reading the code, and for the query
library from reading its source. No test, build or program was run, so the sequences are derived and not observed.

Not reported, because later plans own them: the lost name of "Add a role" and "Add a bullet" while their form is open,
the disc beside an open bullet form (plan 04-20), and the documents (plan 04-21).

## Critical

### CR-01: Text typed while a save runs is lost, and the page says "Saved."

**Where:** `features/library/use-item-save.ts:486-503` (`start`), `437-448` (`finish`, `showStored`), `304-307`.

**Why this severity:** the brief counts data loss as critical. What is lost is text the user typed that was never
sent; nothing stored is damaged. The time window is the save plus the read after it: short on a good connection,
up to 10 seconds for the save and 30 seconds for the read on a bad one.

The contract keeps the fields editable during a save. `latest()` is compared with the stored item after a conflict
(line 296), but after a stored save nothing compares it with what was sent. The form closes and its values go with it.

**Sequence:**

1. Open "Edit Profile" and type `Ada Lovelace`. Let `saveProfile` answer `loading` in the mock.
2. Press "Save". The form says "Saving…".
3. Type `Ada King` in the same field.
4. Release the held request.
5. The form closes, "Saved." is announced, and the page shows `Ada Lovelace`. `Ada King` is gone without a word.

The same happens to any field of any form, and to a link address typed in the bullet form.

**Why no test shows it:** `profile-part.test.tsx:311-323` ("keeps what was typed while the save ran when its answer …
arrives late") covers the answers `ItemChanged` and `offline`, and not `ok`.

**Smallest fix:** keep the text of the request that was sent (`textOf` exists already). When the ending is `stored` and
`textOf(latest())` differs from it, keep the form open with `change.item` as its new opened item and version, and show
a text that says the later part is not saved yet. An add must turn into an edit of the item just made, or the next
"Save" makes a second one. Making the fields read-only during the save is smaller, but the contract says the opposite.
**The owner has to choose**, because the contract has no text and no state for this.

## Warnings

### WR-01: Without a connection after the save, the page says "Saved." and shows the old text

**Where:** `api/library-calls.ts:59-68` (`readAgain`), `features/library/use-item-save.ts:414-419` (`readPage`),
`api/library-query.ts:25-35`.

No query or mutation sets `networkMode`, so the default `online` applies: while the browser reports that it is offline,
a query is paused and not sent. `refetchQueries` does not wait for a paused query. `readAgain` then sees the status
`success` of the earlier read, and answers `saved` with the old library.

**Sequence (edit):**

1. Load the filled library, open "Edit Profile", type `Ada Lovelace`, let `saveProfile` answer `loading`, press "Save".
2. Call `onlineManager.setOnline(false)`, which is what the `offline` event of the browser does.
3. Release the held request. The server has stored the change.
4. The form closes, "Saved." is announced, and the page still shows `Ada Pérez`. The text "Your change is saved, but
   your library could not be loaded again" never comes.

**Sequence (add):** the same with a contact: "Added." is announced and the contact is not in the list. A user who adds
it again makes it twice.

**Sequence (delete):** the item stays, and the question stays open with no message, because `isGoneFrom` is false for
the old library (`use-item-delete.ts:80`).

**Sequence ("Cancel" of a gone item):** `readPage` has the same test of the status, so the form closes and the item
that is gone stands on the page again.

**Smallest fix:** `networkMode: "always"` for the library query, so the request is sent and fails as an offline request
does. Also count a read as done only when `dataUpdateCount` grew; then a read that was not sent can never pass.

### WR-02: Without a connection, a change waits without an end instead of failing

**Where:** `api/sent-once.ts:6`, `api/library-calls.ts:284-291` and `313`, used by every save, delete and move.

The cause is the one of WR-01. A paused mutation is not sent, so the 10 second timeout of the transport never starts.

**Sequence (save):**

1. Load the library, open a form and type.
2. `onlineManager.setOnline(false)`.
3. Press "Save". The form says "Saving…", and every button of the page waits, "Cancel" too. Nothing ends this until
   the browser is online. The contract asks for "The app cannot reach the server" with "Save" as the retry.
4. `onlineManager.setOnline(true)`: the change is sent now, however long ago the press was.

**Sequence (move, delete):** the same steps leave the move buttons of the list waiting with the new order held, and the
question at "Deleting…".

**Sequence (read aside):** let a save be refused with `ItemChanged`, and go offline before the read. The aside read of
`readStoredLibrary` is paused, so the form stays at "Saving…". Line 313 waits only for a read that is `fetching`, and
does not know `paused`.

**Why no test shows it:** the mock answer `offline` is a request that fails while the browser counts as online. Only
`api/library-query.test.ts:45` switches `onlineManager`, for the rule about the reconnect.

**Smallest fix:** `networkMode: "always"` in `sentOnce`, in `readLibraryAside` and in `libraryQueryOptions`, or once in
the defaults of `app/query-client.ts`. The session, the editor query and the account forms of earlier phases have the
same default; setting it in the client mends all of them.

### WR-03: After a stored change that could not be read, the page can leave out that it is saved

**Where:** `features/library/library-screen.tsx:246-248`, called from `use-item-save.ts:443-444` and
`use-item-delete.ts:76-77`.

`onSavedNotRead` stores the `dataUpdatedAt` of the render in which the button was pressed. When another read reached
the page after the press, that number is old, and line 239 (`savedAfter === library.dataUpdatedAt`) is false.

**Sequence:**

1. Load the library and press "Move down" on a contact. The move is stored, and its read aside is held. (A save that
   failed with a 503 starts such a read as well.)
2. Open "Edit Profile", type, and press "Save"; the save is held.
3. The read of step 1 arrives. `dataUpdatedAt` changes.
4. The save is stored, and the read after it fails.
5. The page shows "The server failed to answer. Try again." and not "Your change is saved, but your library could not be
   loaded again. Try again." The user takes the change for lost and types it again.

In a test, step 1 and 3 can be one `queryClient.setQueryData(libraryKey, { ...mockFilledLibrary })` between the press
and the release, at least one millisecond after the first load.

**Why no test shows it:** `use-item-save.test.tsx:186`, `use-open-part.test.tsx:83` and `library-test-page.tsx` give
`onSavedNotRead: vi.fn()` and assert nothing about it; `library-screen.test.tsx:131` has no read in between.

**Smallest fix:** read the number at the time of the call:
`setSavedAfter(queryClient.getQueryState(libraryQueryOptions().queryKey)?.dataUpdatedAt)`.

### WR-04: A library that is older than a stored change can come back on the page

**Where:** `api/library-calls.ts:316-328`.

Before `readStoredLibrary` puts its library on the page, it compares `dataUpdateCount`. A read of the page that
**failed** meanwhile does not change that count.

**Sequence:**

1. Press "Move down" on a contact. The move is stored, and the server answers its read aside (R1) with the library of
   this moment; the answer is slow.
2. Save the profile as `Ada Lovelace`. It is stored.
3. The read after it fails. The page shows "Your change is saved, but your library could not be loaded again."
4. R1 arrives. `dataUpdateCount` is what it was and nothing is fetching, so `setQueryData` runs and the query counts as
   good again.
5. The page shows the library with `Ada Pérez`. The contract says that rows known to be old are never shown.

It needs a read that outlasts a save and a failed read, so it is rare.

**Smallest fix:** compare `errorUpdateCount` as well, and read once more when it changed.

### WR-05: "Cancel" of "Add your profile" puts focus on the page title when the profile exists by then

**Where:** `features/library/use-item-save.ts:551`, `features/library/use-library-focus.ts:79-86`.

"Cancel" goes to the place the form was opened from. For the first profile that is "Add your profile", which is not
drawn when the library has a profile. Focus then falls back to the title. The contract names "Edit" of the profile for
the same case after a conflict, "because there is one now".

**Sequence:**

1. Start with an empty library, press "Add your profile", and type `Ada Lovelace`.
2. Let `saveProfile` answer `failed`, and let the library that is read next hold that profile (stored without an
   answer). Press "Save".
3. The message says that the server failed. The library is read behind the form.
4. Press "Cancel". The card shows the profile, and focus is on "Your library" at the top and not on "Edit Profile".

A read for any other reason that brings a profile does the same. `profile-part.test.tsx:339-351` has that state and
ends it with "Save" only.

**Smallest fix:** let `leaveFor` take more than one place, and give `editProfile` as the second one;
`focus.moveTo(...places)` does this already for "Keep it".

### WR-06: A test says "is sent once" and proves nothing about it, and for two of its three rows it is not so

**Where:** `api/library-query.test.ts:66-80`.

The test is named "a request that answers … rejects with the error of the api module, and is sent once". It asserts
only the class of the error. The transport repeats a `GET` twice after a 5xx and after a network error
(`api/transport.ts:29-33`), as `library-load.test.tsx:72` and the comment above the test at `contacts-part.test.tsx`
about the failed read say.

**Sequence:** add `expect(libraryReads()).toBe(1)` after line 78. From the code, the rows `offline` and `failed` get 3,
and only `invalid-response` gets 1.

**Smallest fix:** give each row its number of requests and assert it, and change the name.

## Info

### IN-01: "Save" works again before the read behind a failed save has ended

`use-item-save.ts:490-494` lets the buttons work first and starts `showStoredLibrary` after it. The comment at 604-607
says that "the user sees a first item before an add is sent twice". Nothing ensures that: a second press at once sends
the add again. The contract accepts a second item as a known limit, so only the comment promises too much. The
note for plans 18, 19 and 24 asked for the read before the press. Fix: change the comment, or wait for the read.

### IN-02: A move can be refused because of the user's own delete or add

`use-list-moves.ts:201-202, 281-283`. A move lets only its own list wait, so the user can delete an item of that list
or add one while it runs. When the server stores that change first, the move answers `OrderChanged`, and the text says
that the list "was changed in another tab or on another device". The stored data is right; the text is not. Rare.

### IN-03: The forms choose between "add" and "edit" by a missing version

`bullet-form.tsx:58`, `role-form.tsx:96` and `contact-item.tsx:97` add when the version is `undefined`.
`job-form.tsx:93` takes `job.version` of the last render when the version is missing. No path reaches either today. If a
later change reached them, an edit would become a second item, or would go over a newer version the user never saw. Fix:
choose by `part.spot`, and throw when an edit has no version.

### IN-04: Work at every drawing of a long list

Not measured. Typing in a form redraws the form and not the page, so this is the cost of opening, closing, moving and
announcing.

- `use-item-order.ts:89-115`: for each item, `indexOf` and up to two whole copies of the list of ids, made before
  anything is pressed. 200 items make about 400 lists of 200 ids, each built in three passes. Fix: build the ids inside
  the function of the press.
- `move-problem.tsx:29-38`: `useLibraryTexts`, with a new number format, and two more hooks run for every item before
  the early return. Fix: compare the place first and put the rest into an inner component.
- The announcement is state of `LibraryScreen`, so each text, and its removal at the next press, redraws every part.
  Fix: keep the state in the region.
- `contact-item.tsx`, `job-card.tsx` and the role item each hold the hook of their delete call at rest. The bullet item
  has it only in its question. Fix: do the same everywhere.

### IN-05: A test passes when the save never runs

`use-open-part.test.tsx:209-219`. "Save" has `aria-disabled="false"` and focus right after the click, and "Saved." is
not on the page, with or without a save. The stand-in of the save is not asserted. `profile-part.test.tsx:454` proves the
rule on the real page. Fix: make the save a `vi.fn` and assert the call first.

### IN-06: A test cannot tell the stored order from a held one that never leaves

`contacts-part.test.tsx:532`. The order the poll waits for, `Talks, E-mail, Phone`, is the one on the page before the
request ends. The row `failed` of the test before it proves that the held order leaves. Fix: assert the number of
reads, or let the server hold a third order.

### IN-07: The buttons of bullets have the same names in every role

"Edit Bullet 1" exists once per role. Only the group of the role tells them apart, and a list of all buttons in a
screen reader does not show that. The contract defines the names this way, so this is **for the owner** and not a fault
of the code.

### IN-08: The mock server compares no versions

`library-mock-scenarios.ts` stores an accepted edit whatever version it carries. So only the assertions on
`sentLibraryRequests()` prove the version, and a form without such an assertion could send a wrong one unseen. The
shared cases and each kind's own tests have them today. Fix: answer `ItemChanged` by itself when the version differs.

### IN-09: `use-item-save.ts` should be split

It has 648 lines and four subjects. Almost every part imports the types of the page from it, and the files of the page,
the order and the moves import each other's types through it. Cuts that change no behaviour:

1. Lines 26-74, the types of the page (`LibraryPage`, `PagePartProps`, `OpenItemProps`, `OwnedItemProps`), into
   `library-page.ts`.
2. Lines 168-318 without `TypedValues` and `useTypedValues`: what a refusal means (`SaveEnding`, `goneKeyOf`,
   `useSend`), into a file of its own.
3. Lines 320-406, `useFormVoice`, into a file of its own.
4. Lines 408-419, `readPage`, into `api/library-calls.ts` beside `readAgain`. The two have the same fault (WR-01) and
   need the same fix.

The values, the stages, the ways to close and the actions stay together: they are one state machine.

### IN-10: Nine more kinds would copy eight pieces each

For each kind there is today: a form component with its refs and options, the switch between add and edit, a delete
question, a list with `useItemOrder`, a finder in the library, the functions for values, request, comparison and checks,
the text keys, four call hooks, and a branch in `library-rows.ts`, whose `rowsOf` and `parentKinds` are written by hand.

One general form avoids it: a descriptor per kind with `kind`, `parent`, `listOf(library, parentId)`, `fields`,
`valuesOf`, `requestOf`, `check`, `isSame`, the text keys, the name and the announcement, and the four calls. One form,
one question and one list take the descriptor, and `rowsOf`, `isIn` and `headingNear` are built from the same table.
Then a new kind is a descriptor, its group of fields and its texts. It also removes IN-03, because one place chooses
between add and edit. It is best done before the next kinds and not with them.

## Checked and found right

**Order of events**

- `readStoredLibrary` cannot repeat without end: each round needs another read or write of the page.
- A late read aside never goes over a newer good read, or over one that runs. The failed read is the exception (WR-04).
- A held order leaves at every end of a move. It stays on purpose when the order was stored and its read failed, and
  without an end only while offline (WR-02).
- The waiting state is taken back at every end, except while offline and when the page has dropped the form.
- Each `setState` during a render is on the own state of the component, has a guard, and settles.
- Two presses in one moment send one change, for a save, a delete and a move.

**Accounts**

- Every answer with data of a user is under one key prefix, and leaves with the account. Parts are keyed by the
  library and by the account. A new contact, a new job and the profile carry the library id of the page; every other
  call names an item. No path was found that saves text of one account into another, or shows it there.
- A `404` asks for the session before anything is said about the item.

**Stored text and links**

- Every `href` goes through a check of its scheme when it is drawn, and again before it is sent. Nothing is set as HTML.
- User text in translated sentences is safe: React escapes it, and the translation library does not read `{{x}}` or
  `$t(x)` inside a value. Tests cover both, and markup, for the profile, companies, roles and both questions.

**What is sent**

- Every edit sends each of its own values. A missing value, `null` and an empty text count as the same. An end or a
  label that is hidden is neither sent nor counted as a change.
- "Save mine over it" sends the version that is on the screen, and no newer one.

**Focus, announcements and layout**

- Focus after a save, "Cancel", a delete, a move and a conflict goes where the contract says, except in WR-05.
- The announcement region stands from the first render and is emptied by the next press. No text is announced twice.
- Long text wraps: each text of the user has `overflow-wrap: anywhere` and a parent that can shrink, and tests measure
  it at 320 pixels in both languages for contacts, jobs, bullets and the form messages.

**Tests**

- The shared cases of the forms wait for a state that the action causes, and check the number of requests. The tests of
  moves record each step of the page, so a wrong state in between would show.
- The weak spots that were found are IN-05, IN-06 and WR-06, and the gaps named in CR-01, WR-01, WR-02 and WR-03.

**Not checked:** the behaviour in a running browser, the generated files, the rest of the web app, and the pure tests of
checks, texts, dates and runs (`library-field-checks`, `library-texts`, `library-runs`, `partial-date`, `contact-kinds`,
`date-texts`), whose product code was read but whose cases were not.

## Fixes

The library part of the frontend. CR-01, WR-01, WR-03 to WR-05, IN-03 and IN-08 each have a test that failed before the
fix. The paths and lines above are those of the reviewed code.

- **CR-01:** fixed in `0f6e0b8` and `9796565`. Typed text stays, the form edits the stored item, and the form says so.
  The first commit alone opens no form in the running development app, so the two belong together.
- **WR-01:** fixed in `26616df`. Only an answer counts as a read, and a library older than a stored change is not
  shown. That a request fails at once without a connection (`networkMode`) is part of the shared fixes.
- **WR-02:** left here. It is part of the shared fixes.
- **WR-03:** fixed in `1973c78`.
- **WR-04:** fixed in `a525714`.
- **WR-05:** fixed in `cd94cde`.
- **WR-06:** left here. It is part of the shared fixes.
- **IN-01:** the comment says what is so, in `6da4672`.
- **IN-02:** left as a known limit: the stored data is right, and only the text of a rare refusal names another tab.
- **IN-03:** fixed in `c0dd080`.
- **IN-04:** fixed in `d9c73f9`. With 200 bullets in one role, opening a form takes 89 ms from the press to the
  next task, and took 99 to 103 ms. Each bullet is still drawn once for it. Of the four points only the one about the
  announcement has a test.
- **IN-05, IN-06:** fixed in `b210435`. Both tests now fail when what they are about is broken on purpose.
- **IN-07:** left: the contract names the buttons so.
- **IN-08:** fixed in `66ccf15`.
- **IN-09:** cuts 1 to 3 in `9c10e49`, cut 4 with WR-01 in `26616df`.
- **IN-10:** left: Phase 5 builds the general form.
