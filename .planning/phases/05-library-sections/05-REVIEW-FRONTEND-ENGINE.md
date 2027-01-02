---
phase: 05-library-sections
part: frontend-engine
reviewed: 2027-01-02
head: 2726ada
status: issues_found
counts: { critical: 0, warning: 3, info: 5 }
---

# Phase 5: review of what every kind of library item shares

All paths are under `src/frontend/user-app/`. The review was done by reading. No test, build or program was run, so a
sequence below is derived from the code and was not seen in a browser.

## Critical

None.

## Warnings

### WR-01: "Save" drops the user's text without a word after a save whose answer was lost

- **Where:** `src/features/library/use-item-save.ts:434-437`, with `:376-378` and `opened` from `:186`.
- **What goes wrong:** the form treats "the fields hold what they held when I was opened" as "nothing to save". After a
  save without an answer that is not true any more.
  1. The form is opened on an item with the text "A", version 1. The user types "B" and presses "Save".
  2. The server stores "B" as version 2. The connection breaks before the answer. The form says that the request failed.
     `showStoredLibrary` reads the library, so the page holds "B" behind the form. `opened` is still "A", version 1.
  3. The user decides to stay with the old text, types "A" again and presses "Save".
  4. `options.isSame(latest(), opened)` is true, so `onCancel()` runs. The form closes, nothing is sent, nothing is said,
     and the library holds "B".

  The user pressed "Save" on "A" and sees "B" on the page. Every kind of item has this, because the hook is the one way
  to save. The line is from Phase 4; this phase gives it to nine more forms.
- **Smallest fix:** remember that a save of this form ended without an answer, and skip the shortcut then. The send
  carries version 1, the server answers `ItemChanged`, and the choice between the two texts is shown, as the contract
  asks. Forget it again where `setOpened` takes a stored item. An untouched form over a newer library must still close,
  so do not compare with the version in `page.library`.
  ```ts
  if (!wasUnanswered && opened !== undefined && options.isSame(latest(), opened)) {
  ```
- **Proof to add:** one shared case in `item-form-cases.tsx`: a save that is stored but answers `failed`, the old text
  typed again, "Save": a second request is sent. No present case does this. "typed back to what was sent" (`:407`) is
  about the sent text, and `use-open-part.test.tsx:174` has no save before it.

### WR-02: after a save, focus leaves the button the user went to, if that button waits

- **Where:** `src/features/library/use-item-save.ts:224` and `src/features/library/use-library-focus.ts:136-139`. The
  present behaviour is fixed by `src/features/library/use-open-part.test.tsx:203-210`.
- **What goes wrong:** a keyboard user presses "Save" and goes on with Tab to "Edit second" while the save runs on a slow
  connection. All page buttons are `aria-disabled` then. The answer comes, `isOnWaitingButton()` is true, and focus and
  the view jump back to "Edit first". The same user on a link of the header stays. The check reads the attribute alone,
  so it also takes a button that is unavailable for its own reason, such as "Move up" of the first item.
- **Why it breaks the contract:** 05-UI-SPEC.md, "A request runs": "focus moves only when it is still in the form, in
  the question or on the pressed button, or was lost with it. Else focus and the view stay where the user went". The
  table of focus says the same of "another place of the page". A delete (`rescue`, only when focus is nowhere) and a move
  (`keep`) follow this; only a save does not. The row in "Changes to the earlier contracts" names just a section link,
  "Library" and a typed section. It is narrower than the other two rows and may be where the behaviour comes from.
- **Smallest fix:** take `|| page.focus.isOnWaitingButton()` out of `leaveFor`, remove the function and its member of
  `LibraryFocus`, and let the test expect focus on "Edit second". Correct the sentence above `useClosings`
  (`:211-213`) and the narrow row of the contract.

### WR-03: two kinds of late answers after a sign-out have no test

- **Where:** `src/api/library-calls.test.tsx:361`, `src/app/user-data-rule.test.tsx:207` and `:216`.
- **What is proven:** a held read **of the page itself**, then a sign-out and another person who signs in, then the
  answer: `user-data-rule.test.tsx:216`. The same on a page that stayed open: `:207`. The cancel by itself:
  `src/api/user-data.test.ts:47`. The read after a stored change when the library was dropped meanwhile:
  `library-calls.test.tsx:165`.
- **What is not proven:**
  1. The read aside of `readStoredLibrary` (`src/api/library-calls.ts:217-244`), the only product code that writes a
     library into the cache. The test at `:361` destroys the observers; it neither drops the data of the user nor signs
     out. A sign-out leads through `dropUserData`, which is another path.
  2. A held **change** (save, delete, move) that answers after the sign-out, and after another person signed in.
- **Is the product wrong?** By reading, no. The read aside stands under `userDataKey`, so `dropUserData` cancels it, its
  promise rejects and `setQueryData` is not reached. A change that answers later reads only a library query that is in
  use, with the present session, and its caller compares `libraryId`. But one change of the key in `readLibraryAside`, or
  a move of it in Phase 6, would put one person's library before another, and no test would fail.
- **Smallest fix:** two tests.
  - In `library-calls.test.tsx`: answer the library `{ late: … }`, start `readStoredLibrary(client)`, wait for the read,
    `dropUserData(client)`, `releaseHeldLibraryRequests()`. Expect a rejection and no library in the cache.
  - In `user-data-rule.test.tsx`: a held `saveProfile` of the first person, "Sign out", sign in as the second, release.
    Expect `expectLibraryOfAda()`, and nothing in the announcement region.

## Info

### IN-01: the text of a change that runs stays in memory after a sign-out until the request ends

`src/api/library-call.ts` with `src/api/sent-once.ts`. `dropUserData` empties the query cache only. The variables of a
running mutation, which hold the typed text, stay in the mutation cache until the request settles, at most the total
timeout of the transport, and leave at once then. Nothing shows them. No fix is needed; the security audit should know
it.

### IN-02: the history of the router counts a typed section as entry 0

`src/features/library/use-section-address.ts:169`, with `parseHref` and `onPushPopEvent` in `@tanstack/history` 1.162.5.
An entry without a state gets the index 0 there. One step back or forward is right from such an entry. A jump of two or
more entries from it to another page (by the history menu of the browser) gives a wrong `delta`. With a changed form the
guard then goes back by the wrong number of entries; for the first entry of the visit that is `go(0)`, a reload. The
browser asks before that reload, because the form is changed. So no text is lost unseen. It is rare and the fault is in
the library: write it down as a known limit, or give the typed entry a state with `history.replaceState` in
`onPlaceChange`. Read in the source, not tried.

### IN-03: the order of the levels knows a case that cannot occur

**Category:** necessity. `src/features/library/language-view.tsx:21-23`. The schema of the answer refuses a level that
is not in the contract before the page sees it, so `known === undefined` cannot happen on the page. See question 7. The
code follows the contract, so leave it unless the schema changes; say in the comment that the schema refuses such a
level first. `levelOf` itself is needed by the select of the form.

### IN-04: `work-part.module.css` is the style of ten files and not of the work experience

Used by `headed-item.tsx`, `one-line-form.tsx`, the views of education, languages, projects, certifications and own
items, and the forms of jobs, roles and own items. `work-part.tsx` itself does not use it. Rename it to what it holds,
for example `item-text.module.css`. Do it before Phase 6 takes the views.

### IN-05: comments and a name that still speak of jobs and roles only

- `src/api/library-query.ts:8-9`: "with the profile, the contacts and the jobs". The answer has nine sections.
- "the job or the role" for any parent: `use-item-save.ts:481`, `use-library-page.ts:17`, `use-item-order.ts:66`,
  `item-form-cases.tsx:41`. Skill groups and own sections are parents too.
- `delete-question.tsx:23`: `isOnlyRole` says it is left out for every other kind, but `item-section.tsx:110` gives it
  for every kind. The default `true` also means the opposite of what a reader expects of an absent flag. Make it
  required, or call it `canDelete` as its source.

## Questions of the builders, answered

1. **Focus on a button that is unavailable during a save.** The contract is right and the code is not: focus stays where
   the user went. Change `leaveFor` and the test (WR-02).
2. **A cheaper way to make all buttons wait.** Yes: in `WaitingPart` (`waiting-part.tsx:35-37`) hand on
   `useDeferredValue(useIsWaiting(page))`. The buttons are then drawn in a step the browser can interrupt, so the field
   and the progress text do not wait for them, and a short save may skip the drawing. The press stays safe, because
   `openPart.press` asks `isWaiting` of now (`use-open-part.ts:119`) and not what the button shows. Do WR-02 first:
   `isOnWaitingButton` reads the attribute from the page, which would lag. It does not make the work smaller, only less
   in the way, and the gain is not measured. Not needed for this phase.
3. **Three tests of `contacts-part.test.tsx` that fail in WebKit only.** Change the tests, not the app.
   - The button that ends at 500.0625 px: `:606` compares with the exact height of the window. `isInSight`
     (`item-form-cases.tsx:487`) allows a part of a pixel; use it here.
   - The two "offline" ones (`:518`, `:557`): the mock breaks the connection inside a service worker. ky knows a lost
     connection of Safari by its message "Load failed" without a stack, and every other message counts as unknown, which
     reads as a server failure. The app has no service worker, so a real lost connection takes the known path. The exact
     message of the mock was not seen: print it once in WebKit to confirm, then leave these two out there with that
     reason.
4. **The three shared cases that press with the pointer.** They press with the keyboard already. A user of Safari loses
   nothing. After a pointer press focus is on the page body, which counts as "with the form", so it still goes to its
   place. In a delete question it goes to the group around the button, which can hold focus; it stays there when the
   delete fails, and is saved when the question leaves. This is read from the code, not tried in Safari.
5. **The test for focus that went elsewhere while a save ran.** It exists since plan 05-12:
   `section-links.test.tsx:296` (save, delete and move that end well), `:307` (that fail) and `:319` (the user is in the
   header). They fail when `leaveFor` always moves focus. Only the waiting button is missing there, see WR-02.
6. **The name `work-part.module.css`.** Rename it (IN-04).
7. **A level that is newer than the app makes the whole library fail to load.** Keep it. It can only happen to a tab that
   is older than the server. The text says "The server sent an answer the app cannot read. Reload the page and try
   again.", and a reload brings the new app. Left out instead, the level would be missing with no word, and an edit of
   that language in the old form would ask for a level again and replace it. The sentence of the contract that such a level is left out has
   no effect (IN-03).
8. **The tolerance of one pixel in `noteScroll`.** Right. `depth` is the rounded sum of two numbers that are read one
   after the other, so a difference of one is noise. A real change of height by one pixel in the same moment as a scroll
   is at worst not made up for, by that one pixel; a larger one is still seen by the `ResizeObserver`. In CI only the e2e
   tests prove it on WebKit.
9. **Writes into the cache after an answer** (asked for the security audit). One place writes a library, and it is safe
   by reading. No test holds that read, signs out and then answers: WR-03.

## Checked and found right

- **Rows that are drawn only on change.** An item with nothing open gets one constant page whose functions ask the page
  of now (`page-at-rest.ts`, `use-newest.ts`). The item, its name, its moves and whether it can be deleted are props, so
  a new version, name or order draws it. An open item gets the live page. A new language comes through hooks inside the
  rows. Lists in groups hear "waiting" through the context of the part around them. No handler keeps an old version.
- **No button stays waiting.** Each start of a save, a delete, a move and "Cancel" of a gone item has its end on every
  path, also when the request fails or the form leaves.
- **`known-parts.ts`** replaces a part only when all of it says the same, in every depth.
- **Conflicts.** "Save mine over it" sends the version that was shown and no newer one. A second change is shown again.
  A save that says the same as the stored item closes the form.
- **Text typed while a save runs** is kept, also when the user types the first text back: `stayWith` takes the stored
  item as the new start, so WR-01 does not happen there.
- **Moves.** Two moves at once, a refused order, a failed read after a move and a parent that is gone end with the order
  of the server. The held order leaves when a newer one was read.
- **Reads that overtake each other.** `readStoredLibrary` reads again when a read of the page ended meanwhile, so the
  page never goes back to an older library.
- **The address.** A section is followed once in a visit, and not again for another account. An unknown section moves
  nothing. "Back" and "Forward" move no focus, moves inside the page are not held by the guard, and the way out is.
  Reload at a section and a typed section are proven by e2e tests.
- **Sign-out with a changed form** asks nothing and leaves nothing of the text on the page. A session that ends during a
  save leads to the sign-in page, and another account drops the form.
- **Focus** after an edit, an add, a delete, a cancel, a conflict, a gone item and a failed move goes to the places of
  the contract, apart from WR-02.
- **The shared test helpers** cannot pass on nothing: `rightmostIn` is endless for an empty part, and the test of the
  large library sees its rows and a wait above zero before it compares.

## Fixes

- **WR-01:** fixed in `c922076`. After a save without an answer an edit counts as changed until the form has another
  stored item, so "Save" sends the text and a press elsewhere is held. "Cancel" shows the library that was read after the
  failure. One shared case for every kind.
- **WR-02:** fixed in `d734635`, with the row of `05-UI-SPEC.md`. No browser spec held the old behaviour.
- **WR-03:** two tests in `cf5f723`. The first fails when the read aside stands outside `userDataKey`, the second when a
  save writes its answer into the cache.
- **IN-01:** left. It is for the security audit.
- **IN-02:** left. It is a known limit, for the app's README.
- **IN-03:** the comment, in `bb3c1be`.
- **IN-04:** fixed in `d69ab76`: `item-text.module.css`.
- **IN-05:** fixed in `bb3c1be`: the comments speak of any item that holds a list, and the question before a delete takes
  `canDelete`.
