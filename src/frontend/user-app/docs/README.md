# Frontend web app docs

## Responsibility

`src/frontend/user-app/` is the browser app of Resume Constructor: a static single-page app, built by Vite, written
in TypeScript and React. It calls the backend only through the generated API client in its api module.

The app's first screen is the start screen at `/`. The page header holds the product name, which is a link to the
start screen, the account items and the language select. The screen holds its title, one sentence that says what the
product is, and one status line that reads the backend's service status. The app also has the library page, where a
signed-in user keeps the experience every resume is built from, the seven account pages (sign-up, the consent page of
a Google sign-up, e-mail verification, sign-in, forgot-password, reset-password and the account page) and the two
document pages, the terms and the privacy policy. In development and in the browser tests the real backend answers
the API calls, through the app's own origin. In the component tests mocks answer them.

## Structure

The app's code is split into layers. A module's public API is its one root `index.ts`; code outside the module
imports only that file.

- `src/app/`: the app shell. `main.tsx` starts the translations and then renders; it loads no mock code.
  `app.tsx` holds the providers and `router.tsx` the code-based route tree. `page-header.tsx` is the banner
  with the product name, the account items and the language select. `page-footer.tsx` is the footer with the links
  to the terms page and the privacy policy page. `root-layout.tsx` puts the header above the `main` landmark, which
  sets the page padding and centres the 1120 px page box (`--box-w`) once for every screen, and the footer under it,
  so every route has both. `fallback-screens.tsx` holds the two screens the router shows by itself, for an address
  with no route and for a screen that fails to render, with texts of the translation files. Nothing imports the
  shell, so it has no `index.ts`.
  - `query-client.ts` holds the TanStack Query client with the 401 rule: a query or a call that fails with a lost
    session marks the session stale, and nothing is repeated. Its defaults are `requestDefaults` of the api module. It
    also starts the rules of `user-data-rule.ts` and of `unsaved-changes.ts`.
  - `user-data-rule.ts` keeps the data of one user from the next one on the same browser, in two halves. The cache
    outlives a session, so `userDataRule` follows the session answer in the cache: when an answer names another
    account than the last one, or none, every cached answer with data of a user is dropped (`dropUserData`), the
    changes of the resumes that wait are dropped with them, and a request that still runs leaves its late answer
    nowhere. It does not matter what brought the answer: a sign-out, a lost session, a session that ended in another
    tab, or a sign-in of another person. An answer that names the same account, and a session request that failed, drop nothing. The cache is not all there
    is: a part that is on the page keeps what it holds. So the guard of a signed-in page gives every screen behind it
    the number of `usePageOfAccount` as its React `key`, and another account gets a new page with focus on its title. A
    new page for a signed-in user has that by its place behind the guard. The e-mail address stands for the account,
    because the session answer holds no id and no route changes an address.
  - `unsaved-changes.ts` makes the browser ask before a reload, before the tab closes and before another site opens, for
    as long as a change of a resume is sent, waits or has failed. It follows the queue of the changes and not a page,
    because the sending goes on after the user left the page of the resume. A refused change and a dropped one ask for
    nothing, a link of the app and "Back" are never held, and at rest the window has no listener of this rule.
  - `session-guards.tsx` holds the two guards of the routes. `behindSession` is the one way to show a page only to a
    signed-in user: it sends a visitor to the sign-in page, and it asks the session anew each time the page opens,
    because another tab may have signed in to another account. `VisitorOnly` shows a page only to a visitor and sends a
    signed-in user to the return address, or to the list of the resumes when there is none.
  - `return-path.ts` holds the return address rule (`safeReturnTarget`): the list of the app's own paths a return
    address may be, and one pattern for the page of one resume, `/resumes/` and an id of lower-case hexadecimal digits
    and hyphens. Both are compared with the whole value. The result is a route of the router, with the id as its
    parameter, and never a free address. Every other value, and no value, gives `/resumes`: the list of the resumes is
    the page a user is on after a sign-in with a password or with Google, and after a sign-up with Google, unless a
    return address names another page. A trip that connects Google to an account ends on `/account`, where it started,
    because the server sends the browser back there. A sign-up with a password signs nobody in: its user opens the link
    of the e-mail and signs in.
  - `account-nav.tsx` is the account navigation of the header: the links to sign-in and sign-up for a visitor, the
    links to the resumes, to the library and to the account page and "Sign out" for a signed-in user, and nothing while the first
    session answer is awaited. While a page asks the session anew, it keeps the items of the last answer
    (`shown-session.ts`). `sign-out-button.tsx` is its sign-out button: a press signs out at once, and a failure shows
    one line under the header's row and leaves the button to be pressed again.
  - `account-language.ts` holds the language join: the app takes the language of the account when the browser has no
    saved choice, and a language a signed-in user chooses is also saved to the account.
  - `focus-after-move.ts` holds the focus rule: after a move the user started, focus goes to the title of the
    screen, and a first load moves no focus.
  - `fresh-after-return.ts` holds the rule for a page the browser kept: when "Back" shows a page of the app without
    loading it, as it can after a trip to Google, every answer of the query cache is dropped first and then asked
    again. So nothing of the old answers, such as the session and the ways in of before the trip, stays on the page
    while the new ones are awaited or when a request fails.
  - `app-harness.tsx` is for the component tests only: it opens the whole app at an address, and it holds the answers
    of one route or counts the requests to it.
- `src/features/<name>/`: one feature per folder, for example `src/features/start/`, the start screen. A feature
  reads data only through the api module. `src/features/legal/` holds the document pages, the terms at `/terms`
  and the privacy policy at `/privacy`; they make no request.
  - `src/features/library/` holds the library page at `/library`, which the router shows only to a signed-in user. It
    is the title, a sentence, links to the sections and the nine sections: Profile with Contacts inside it, Summaries,
    Work experience, Education, Skills, Languages, Projects, Certifications and Your own sections. They stand in this
    order for every user, whatever they hold, and none is hidden or folded. Each one has a text that says what belongs
    there while the library has nothing for it. A user adds and edits every kind of item in place, and moves and deletes
    all of them but the profile.
    - What a page of any feature with forms in place needs stands in `src/shared/page-parts/`: the load, the
      announcements, the links to the sections and their addresses, the one open part with the guard against leaving,
      the answer in sight, the block of a conflict and what keeps a press cheap. The library gives these parts its
      requests, its texts, its list of sections and its places.
    - `library-screen.tsx` gives the load (`usePageLoad`) what the page needs: the library (`libraryQueryOptions`)
      together with the code of the editor, so a form opens without a wait. The parts are on the page only when all of
      it is there, so an empty text always means an empty library. The parts are keyed by the id of the library. The
      press of any button empties the announcement region (`isAnyButton`).
    - `library-sections.ts` is the one list of the sections. Each entry has the id, the kind, the key of the heading,
      the key of the text of an empty section (`emptyKey`) and the test for it (`hasItems`). The links
      (`SectionLinks`), the addresses, such as `/library#experience` (`useSectionAddress`), and the order of the page
      come from this list alone. `library-screen.tsx` says beside it what stands in each section, and
      `library-part.tsx` draws a section with its id.
      - A section after the profile has two kinds of files. `<name>-section.tsx` is what stands under its heading, such
        as `languages-section.tsx`, and `<kind>-form.tsx` is the form of an item, such as `language-form.tsx`. Skills
        and the own sections have two forms, one for the group or the section and one for what stands in it. The work
        experience has older names: `work-part.tsx`, with the forms of a job, a role and a bullet.
      - `<kind>-view.tsx` is an item as its whole text, such as `certification-view.tsx`: its name, and under it the
        lines of `src/shared/library-view/`, which a list shows under its heading. A form with many fields also keeps
        its group of fields in `<kind>-fields.tsx` and its values, its request and its check in `<kind>-values.ts`.
        `one-line-form.tsx` is the form of a kind that is one line of text: a group of skills, a skill and an own
        section.
      - Focus tells where the user is. An answer moves focus or the view only while focus is still in the form, in the
        question or on the button of the move, or was lost. A user who went on to another section, to the header or to a
        button, also one that waits for the answer, stays there and hears the result.
    - `use-library-page.ts` builds what every part of the page works with (`library-page.ts`). It holds a library back
      that no longer has the item of the open form, or the job or the role a new item belongs to, until that form is
      closed. A question before a delete holds nothing back: it closes when its item is gone.
    - An item is drawn again only when something it shows has changed. An item that nothing of the page is at gets the
      page at rest (`page-at-rest.ts`): the same object at each drawing, which acts on the page of now.
      `useKnownParts` keeps the parts of a library that say the same as before, and `WaitingPart` tells the buttons
      alone that the page waits. `drawn-items.test.tsx` counts the drawings.
    - `library-kinds.ts` is the table of the thirteen kinds of item: what each kind stands under, and where its items
      are in a library. A skill stands under a group (`skillGroup`) and an item of the user's own (`ownItem`) under an
      own section (`ownSection`), as a role stands under a job. Every other new kind has one list on the page.
      `library-rows.ts` reads it to find an item in a library, and to name the headings that can take focus after
      something has left the page. A kind without an entry does not compile.
    - One thing is open on the page at a time, a form or a question (`useOpenPart`). Every button of the page is a
      `PageButton`, so every press goes through its `press`: it closes an unchanged form and does what was pressed, and
      a changed form stays, says that its text is not saved, and gets focus on its "Save". While a request runs every
      button waits.
    - `useLeavingGuard` does the same for a link and for "Back".
    - `open-form.tsx` draws the one open form, from a table with the form of each kind. `open-form.test.tsx` opens
      both forms of each kind, so a kind whose form draws nothing fails. A new job has one of its own in it, because
      it is made with its first role. An item and an add button hold only the place of the form (`FormPlace` of
      `form-place.tsx`). So the form of a new item can become the form of the item it stored, and keeps its fields,
      its focus and its cursor.
    - `item-form.tsx` is the frame of every form and `use-item-save.ts` its save, for any kind of item. The form keeps
      the values and the version it was opened with, and closes only when the change is stored and the library was read
      again. No refusal and no failure takes a typed text away. `use-item-send.ts` finds out what a refusal means, and
      `use-form-voice.ts` holds the message of the form. A save ends in one of these ways:
      - The item is stored, and the form closes. When the user typed on while the save ran, the form stays and says that
        the later text is not saved yet. It then edits the stored item, also when it was the form of a new one: the next
        "Save" sends an edit, and "Cancel" drops only the later text.
      - The item was changed in another tab: the form shows the stored item beside the typed text and two choices
        (`ConflictBlock`). "Save mine over it" sends the version of the item that is shown and no newer one, so
        nothing is written over unseen. A stored item that says the same closes the form.
      - Something was not found: the session is asked first. Another account drops the page with the form. For the same
        account the form says that the item, or its job or role, is gone; only "Cancel" is left, which reads the library
        before the form leaves. The profile, a new contact and a new job depend on nothing that can be deleted, so they
        show a failed request.
      - Every other refusal and every failure shows its text, and "Save" is the retry. After a save that got no answer
        the library is read again behind the form, because the change may be stored all the same.
    - `kind-form.tsx` is the one form of every kind of item, a new one or a stored one, with `item-form.tsx` and
      `use-item-save.ts` in it. What differs comes from the kind, as an `ItemKind` (`item-kind.ts`), which knows
      neither the page nor how the form stands. The profile and a new job do not fit it and call `useItemSave`
      themselves. An `ItemKind` holds:
      - its entry in the table of the kinds (`place`), where the form finds its item;
      - the fields in their order, the two titles, whether the name of an item is a heading with a list under it
        (`isHeaded`), which takes focus after a new item, and whether the form is wide (`isWide`);
      - the values of a stored item (`valuesOf`), whether the typed values are still those (`isSame`), the members of
        its request (`requestOf`), its check, and the stored item as text (`savedText`);
      - three hooks: the error texts (`useErrorText`), the fields (`useFields`) and the two requests (`useCalls`). An
        add is given the id of what the new item belongs to: an item, or the library.
    - `useFields` gives the elements of the fields and draws their group. A field that holds something apart from the
      values, as the field of a formatted text holds a typed link, hands it over in `settle`. A first field that is not
      an input gives `enter`, which puts focus into it when the form opens. The form itself asks
      no session and no library.
    - The fields that several kinds have are ready parts. None of them knows a kind: labels, words and values come from
      the form, and a form of a new kind is a list of them.
      - `date-fields.tsx` has the dates. `DateField` is the month and the year of one date with its error line under
        both, and `DateGroup` a line with a hint that names what stands under it. `DateRange` is two dates that may be
        missing and a box that says that it still goes on. The form asks what a start without an end means and never
        guesses it. A role uses the single date only, because its start is required.
      - `text-part.tsx` has the formatted text (`TextPart`), and `useTextPart` gives a form its elements, `settle` and
        `enter`. A form hands `settle` on always, and `enter` only when the text is its first field. `isSameText`
        counts a typed address as a change. `requestOf` of the kind has to hold it too, as the one of a bullet does.
      - `line-field.tsx` has the field for a name, a title or another text on one line (`LineField`). It takes the
        group of fields as it is and the name of its own field, so a form hands on its props. `LocationField` of
        `role-fields.tsx` is the one for a place. `optionalMember` of `item-values.ts` leaves an empty line out of a
        request.
      - `web-link.tsx` has the field of a web address (`WebLinkField`) and the one of the link an item may have
        (`LinkField`).
      - `dated-text.tsx` joins two dates and a text that may all be missing: their values, their check, their request
        and their fields. A form with them hands over the words of the box and the label of the text.
      - In a form with a text (`isWide`) only the text is as wide as the form. The class `fields` of
        `library-fields.module.css` keeps every other field at 400 px.
    - `field-rules.ts` has the checks that every kind uses, for a line, a date, a web address and a text, each as one
      that has to be there and as one that may be missing. `writtenDateOf` and `writtenLinkOf` give the value a request
      carries. `library-field-checks.ts` has the checks of whole forms.
    - The text of a field error is found by kind and field. Each form has a table (`FieldTexts` of `field-texts.ts`)
      with the text of each code of the server for each of its fields, so the same field name can say something else in
      another kind. `lineTexts`, `linkTexts`, `formattedTexts`, `dateTexts` and `dateRangeTexts` make the entries.
      An entry is a function of the values when the text depends on them, as the value of a contact does on its kind and
      a wrong date on its year. `useFieldErrorText` turns the table into the function a form needs. The tables of the
      profile, the contacts, the jobs, the roles and the bullets stand in `library-texts.ts`.
    - The answer to a request comes into the window (`useAnswerInSight`) in a form, in a question and under a moved
      item. The answer to a move does not scroll the page while a form or a question is open.
    - `item-form-cases.tsx` is for the component tests only: the cases about a text typed during the save, another
      account, a gone item and a change in another tab, and about the place of each message in the window.
    - `section-cases.tsx` is for the component tests only as well: the cases about the order of a list, a move and its
      words, a move that is refused, a delete with its question, and a delete that fails. The test file of a kind calls
      `sectionCases` once for its list, with three stored items, their names and what the list says. Items that are
      named by their number, as bullets are, do not fit it.
    - `library-test-page.tsx` is for the component tests only too. `renderLibraryScreen` renders the real page for a
      signed-in user, and its `textsIn` reads the texts of one section. The test file of a kind calls `kindCases` once,
      with its form for a stored item, its form for a new one and its list; that runs all shared cases on the real page.
      A kind whose list does not fit calls `formCases` for each of its forms. `libraryWith` makes a library from the
      lists it is given, `testItem` a stored item of any kind, `testJob`, `testRole` and `testBullet` those of the work
      experience, and `formField` finds a field of the open form. `sectionHeadings` is the one list of the headings of
      the page in both languages. `LibraryTestPage` is a page with the parts of a test in place of the real ones.
      A test of a long text on a phone sets the page to `phoneWidth`, which is what a window of 320 px leaves for the
      library, and compares `rightmostIn` of an item with the edge of its card. Its import list names the helpers in
      groups by their purpose, in an order of its own, because the duplication check counts a list that stands in two
      files as copied code.
    - `large-library.test.tsx` is the guard for a full library: with 2,000 items on the page, once bullets and once
      skills, a form has focus within two seconds of the press.
    - `use-library-focus.ts` names the places of the page that take focus, the buttons and the headings. It moves
      focus after the next drawing and scrolls that place into the window, a heading with its focus ring.
    - `profile-part.tsx` is the profile, its text and its form. `contacts-part.tsx` is the list of the contacts; the
      text and the form of one are in `contact-form.tsx`. `item-card.module.css` is the card of an item or of a list.
    - `work-part.tsx` is the work experience: one card for each job, and "Add a job" after the last one. A card
      (`job-card.tsx`) is a group named by the company. It holds the company and the description, then each role with a
      line above it, and "Add a role" last. A role (`role-item.tsx`) is a group named by its title. It holds the title,
      the dates and the location, and under them its bullets (`bullets-list.tsx`) with "Add a bullet" after them.
      - A new job is saved with its first role, because a job always has one. So the only role of a job has no "Delete"
        and no move buttons.
      - After a new job or a new role focus goes to its name, because the next step is under it. After a new bullet or a
        new contact it goes back to the add button.
      - The form of a job leaves the roles on the page, and the form of a role its bullets.
      - A bullet has no name, so its buttons are named by its number in the list.
      - A bullet is stored as runs. `toTextRuns` of `src/shared/library-view/` turns them into those of
        `src/shared/formatted-text/` and `library-runs.ts` turns them back for a request, which always carries the
        canonical form. The feature imports no package of the editor.
    - Every kind is built from the same parts, and its own files say only what is different. Its form is its `ItemKind`,
      drawn by `KindForm`. Its list is its `ListKind`, drawn by `ItemSection`.
    - `item-section.tsx` is the one list of every kind, on the page or in the card of an item (`owner`). It draws the
      items with their actions and their question, and after the last one the add button or the place of the form of a
      new item (`AddItem` of `add-item.tsx`). In a card it also shows the text of an empty list, and the add button
      names the item it adds to, as in "Add a bullet Senior engineer", because a page has one for each role. What
      differs comes from the kind, as a `ListKind` (`list-kind.ts`), and the list never asks which kind it is. A
      `ListKind` holds:
      - the kind, and how an item stands in the list (`look`): a list item that is named by its whole text, as a contact
        (`plain`), by a text that is not shown, as a bullet (`hiddenName`), or by a heading (`headed`), or a group of
        its own (`group`), as a job and a role;
      - what an item shows (`textOf`), and for a group the list that stands in it (`listOf`);
      - when they differ from the rest, the classes of the list (`listStyles`), and whether an item can be deleted by
        the number of items (`canDelete`): the only role of a job cannot;
      - two hooks: the finished texts (`useTexts`), among them the question, in which the kind itself counts what goes
        with an item, and the two requests (`useListCalls`).
    - `item-group-card.tsx` is an item that is a group: a card in a list of the page, and a part with a line above it in
      the card of another item. The list in it stays while the form of the item is open.
    - `item-view.tsx` is one stored item in any of these looks: its text with its actions, and the places of its
      question, of its form and of the text of a move. `headed-item.tsx` adds the heading, which can take focus.
      `item-heading.tsx` is that heading and the one of a list. The heading of a section, which has level 2, is larger
      than every name inside it.
    - Three parts act on a stored item. `ItemSection` gives each of them what it needs, and none of them names a kind:
      - The action row (`ItemActions`) gets the kind and the id of the item and the id of the element with its name,
        which each button adds to its own text. It has "Edit", and the other buttons only when the item has them:
        `moves` for the two move buttons and `canDelete` for "Delete".
      - The move (`useItemOrder`) gets the list by the place of its add button, its stored items, the call that sends
        the ids, and the text that says the new place. It gives the items in the order to show, and with `movesOf` what
        the move buttons of each do; a list of one has none. The call sends only and reads nothing (`sentCall` of the
        api module), because the move reads the library itself. The list shows a `MoveProblem` last in each item, and
        its heading has one directly under it, for an item that is gone.
      - The question before a delete (`DeleteQuestion`) gets what is open, the version of the item, the finished
        question, the text of its red button and the call, which reads the library again (`libraryCall`). It stands
        under the text and the action row. After the refusal of the server that an item is the only one, its red button
        waits while that is so (`isOnlyRole`).
    - `use-list-moves.ts` keeps the moves of every list of the page, because a move can outlive its list. The pressed
      order is held over the one of the cache, which never gets a guessed order. A move ends in one of these ways:
      - Stored: the library is read again and the new place is announced. When that read fails the page keeps the order.
      - The list was changed elsewhere: the page shows the stored order and says so, in one step.
      - Every failure: the old order comes back in the same step as its text. After a request that got no answer the
        library is read again behind the page.
      - Focus stays on the pressed button, or where the user put it since. `keepInPlace` scrolls the page by the
        height that came or went above an open form or question, so that one does not move on the screen.
    - `use-item-delete.ts` is the delete of every kind of item. A changed item is shown as it is now and the question
      asks once more; the red button always sends the version the page shows. An item that is gone already counts as
      deleted once the library that was read is known to be the same one. Every failure keeps the question, and the red
      button is the retry.
  - `src/features/resumes/` holds the pages of the resumes. The router shows both only to a signed-in user: a visitor
    signs in first and is then on the same page again.
    - `resumes-screen.tsx` is the page at `/resumes` (`ResumesScreen`): the title and a sentence that says what a
      resume is.
    - `composer-screen.tsx` is the page of one resume at `/resumes/$resumeId` (`ComposerScreen`): every item of the
      library as a choice, and beside it what the resume shows. A tick and a move are on the page at once and are saved
      without a button. The router gives the screen the id also as its React `key`, so a move from one resume to
      another starts the page anew and carries nothing over.
    - `use-resume-changes.ts` is the one way in and the one way out of the composer (`useResumeChanges`). A press goes
      in, is turned into changes and given to the queue of the api module. Out come the resume, the choices and the
      content: the last answer of the server with every change that waits on top of it, in the order of the presses. It
      is the only place of the app that calls `resolveResume`, so a part that needs the content takes it from here.
      `contract-fit.test.ts` proves that the answers of the server are what the resolver reads, and that its changes
      are what the queue sends.
    - `use-composer-load.ts` reads the session, the library and the resume as one wait with one failure
      (`useComposerLoad`). When the browser shows the tab again, the page waits for the answer of the session, reads the
      library and the resume together and takes both in one step; a failure of this read is silent. The queue uses the
      same read after a change that was refused, and asks the session before it.
    - `gone-page.tsx` is the page of an address that names no resume of the user (`GonePage`). It says the same for an
      unknown, a deleted and a foreign one, so it tells nothing about other accounts.
    - `composer-frame.tsx` draws the page from given values (`ComposerFrame`), always at the same place of the tree: the
      title, the announcement region, the sentence and the two links stay while the page waits, after a failure and
      when the resume is there. `composer-sections.ts` lists the sections for the links and for an address with one.
    - `save-bar.tsx` is the bar that says whether the last changes are saved (`SaveBar`), with "Try again" after a
      failure and "Got it" after a change from elsewhere. It stays at the top of the window, and `use-bar-in-place.ts`
      holds the page in place when it gets higher or lower.
    - `choices-part.tsx` is the region of the choices (`ChoicesPart`): the line on new items (`new-items-line.tsx`) and
      the sections (`choice-section.tsx`, `choice-list.tsx`, `choice-row.tsx`, `choice-actions.tsx`).
      `choice-texts.ts` says what an item is called and why a ticked one is not shown. `use-press-in-place.ts` keeps the
      pressed control where it was in the window.
    - `content-area.tsx` is the region with what the resume shows (`ContentArea`). `resume-content.tsx` and
      `content-item.tsx` draw it, and `first-difference.ts` finds the place that a press changed, which the area
      brings into view.
    - `press-texts.ts` says what a press did beside what its control says itself, and `use-joined-announcements.ts` says
      the texts of quick presses together, half a second after the last one. Only the announcement region and the alert
      of the bar speak in the composer.
    - A press draws only the rows that change. `large-resume.test.tsx` holds that with 2,000 items of which 1,000 are
      ticked: it counts the rows and texts that a tick and a move of a section draw again, and it measures each press
      until the content is drawn. The limit is 2 seconds. A machine of CI can be four times slower than the one of a
      developer, so a press that takes more than 500 milliseconds there is too slow: look for what is drawn or
      computed without need, and leave the limit as it is.
  - `src/features/account/` holds the seven account pages, one screen per file: sign-up at `/sign-up`, the
    consent page of a Google sign-up at `/sign-up/google`, sign-in at `/sign-in`, forgot-password at
    `/forgot-password`, reset-password at `/reset-password`, e-mail verification at `/verify-email` and the
    account page at `/account`. The router of the shell shows the sign-up page, the consent page and the sign-in
    page only to a visitor and the account page only to a signed-in user; the other three are open to both.
  - The account forms are built from the shared form parts of `src/shared/forms/`, and the feature binds those
    parts to its own fields and texts: the checks of the passwords and of the consent box (`field-checks.ts`), the
    maps from the server's field codes and problem codes to the keys of the account texts (`form-texts.ts`), and the
    hooks that call the shared ones with these maps (`use-form-request.ts`, `use-error-lines.ts` and
    `use-asked-request.ts`). The forms also share the e-mail field (`email-field.tsx`), the field for a new password
    (`new-password-field.tsx`), which the sign-up form, the reset form and the add-password form have, and the
    one-field form with an e-mail address (`email-request-form.tsx`).
  - A request goes on after its page was left. An answer that would move keyboard focus or the browser first asks
    whether its part is still on the page (`useIsOnPage` of `src/shared/forms/`), so it never acts on the page the user
    went to.
  - The parts of a page sit beside its screen: the sign-up form (`sign-up-form.tsx`), the view that tells a user to
    open the e-mail, with "Send the e-mail again" (`inbox-view.tsx`), the blocks that send the verification
    e-mail again from the sign-in page and from the verification page (`sign-in-resend.tsx`,
    `verify-email-resend.tsx`), and the label of the consent box with its two document links
    (`consent-label.tsx`), which the sign-up form and the consent page share.
  - The consent page (`google-sign-up-screen.tsx`) finishes a Google sign-up. The server opens it after a trip
    to Google for an address that has no account yet, and keeps the pending sign-up in a cookie of its own. The
    page has one title in every state and shows one of four views under it. While it asks the server once for the
    pending sign-up, a status line says so. With a pending sign-up it shows the form: the address that came from
    Google, which cannot be edited, the consent box, which is never ticked at first, the button "Create account"
    and the link "Back to sign up". A submit without the tick sends nothing and shows the consent error on the
    box. With the tick the page sends the acceptance, the two version names of the documents and the interface
    language, and nothing of the address. After a sign-up that went well the session is asked again and the guard
    of the route moves the user to the list of the resumes. With no pending sign-up, and when the server answers that
    it is gone, the page shows its ended text as an alert with the link back. When the request for the pending
    sign-up fails, the page shows the text of the failure, the trace id line and "Try again". A sign-up the
    server accepted is never sent a second time: when the session request after it fails, the form shows that
    failure, and the next press asks only for the session again.
  - The Google block (`google-block.tsx`) is the second way in on the sign-in page and on the sign-up page: the
    word "or", the tonal button "Continue with Google" with text only, and a message of its own, under the
    password form and outside it. It shows no logo and loads nothing of the provider. A press asks the server to
    start the trip (`useGoogleStart`), with the return address of the sign-in page when it has one, and hands the
    answered address to the function of `useLeaveForProvider`, and to nothing else. The block keeps its waiting
    look until the page is gone, and is at rest again when the browser shows the page again from its history. A
    move the user gives up, with Escape or the stop button of the browser, leaves the page where it was: the wait
    ends 15 seconds after the move began, with no text, and the button is the retry. The trip is one hook
    (`use-google-trip.ts`), which the account page uses too. It ends without a move when the user has left the page
    before the server answered (`useIsOnPage`). A page sends one request at a time: while the start runs the
    controls of the password form wait, and while the password form sends the Google button waits. The consent box
    of the sign-up form is not needed for a press.
  - The result of a trip to Google comes back in the address of the page, in the search value `google`, which the
    callback of the server writes. `google-result.ts` holds the six result codes, the codes each page shows, and
    the text key and the look of each code. The route of the callback is outside the published contract, so the
    list is kept by hand and holds the same names as the contract project of the backend. The value is only
    compared with the fixed names and never shown. The sign-in page shows four of the codes in its page notice
    (`google-notice.tsx`), between the title and the form: a cancel at the provider in a status element with the
    muted dot, and a failed sign-in, an address Google does not call verified and an account that exists and is
    not connected each as an alert. The notice is written after the page is on the screen, moves no focus, and
    stays until the page is left; the wait for the screen and the text of a code are in `use-notice-message.ts`,
    which the account page uses too. When it has read the value, the route removes the value from the address with a
    replacing move that keeps the return address, so a reload and "Back" do not show the text again. A value that
    is no code of the page shows nothing and is removed the same way. The page reads the value only when the
    session answer says signed out or the session request has failed, so a signed-in user is moved on by the guard
    of the page and sees no result text. The account page is the second page that reads the value, so `/sign-in`
    and `/account` are the two routes with a `google` value: after a trip that started on "Connect Google" the
    section "Ways to sign in" shows the four codes of a connect in the message of its Google row, a connect that
    went well and a cancel in the status element, and a failed trip and a Google account that is connected to
    another account each as an alert. The section reads the value once its rows are on the page and writes the
    text after that, and it writes the text of a connect that went well only when the answer about the ways in
    holds a Google account, so an address alone never makes the page say that Google is connected. The route of
    `/account` then removes the value with a replacing move, whatever it holds. A visitor who opens `/account`
    with a value is moved to the sign-in page by the guard, whose move carries no `google` value.
  - The section "Ways to sign in" of the account page (`ways-in-section.tsx`) shows how the account can be opened
    and lets its user change that. It asks the server for the ways in (`signInMethodsQueryOptions`) when it is put
    on the page and again after every change, and shows two rows, Password and then Google. Each row is a group
    with its name, its state, one control and a message of its own. The Password row (`password-row.tsx`) shows
    "Set" with the button "Remove password", or "Not set" with the add-password form. The Google row
    (`google-row.tsx`) shows "Connected" with the button "Disconnect Google", or "Not connected" with the button
    "Connect Google". A way in that is the only one of the account cannot be removed: its button is unavailable
    through `aria-disabled`, stays a tab stop, and a sentence under it says what to do first; the server refuses
    such a removal too. "Connect Google" starts the same trip as the Google block, with the purpose "connect"
    and no return address (`useGoogleTrip` of `use-google-trip.ts`), and "Disconnect Google" sends one call, with
    no confirmation. The state of the section (`use-ways-in.ts`) sends one request at a time, so while one runs
    every button of the section waits. It asks for the ways in again after a change and after a refusal that says
    the page is old, writes the result of a change into the message of its row, and moves focus to the heading
    of the section after a change.
  - A part that asks the server on its own, with no press of the user, shows that request in a status block: the
    account page does so for the session, its section for the ways in, and the consent page for the pending
    sign-up. The shared form parts build the message of each block and the button "Try again" under a failure, and
    `use-asked-request.ts` gives them the texts of the account pages.
  - `link-fragment.ts` reads the account id and the token of an e-mail link from the fragment of the address,
    after `#`, and removes the fragment from the address at once, with a replacing move, so the token is in no
    address the address bar or "Back" shows. The history list of the browser has by then recorded the address the
    tab first loaded, with its fragment, and no code of a page can take it out: a reset link that was opened and
    not used stays a working link there until it expires, so the lifetime of the token on the server is what
    limits it. A link that arrives while the page is open, as when a user pastes it into the tab, takes the place of
    the link before it, and the page starts anew with it. The reset-password page and the verification page use
    it.
- `src/shared/<name>/`: components and helpers that more than one feature uses, one module per folder.
- `src/shared/ui/`: the shared controls: the buttons (`Button`, which is red with `variant="danger"` for a deletion,
  and `PrimaryButton`), the form fields (`TextField`, `NarrowTextField`, `PasswordField` with "Show password",
  `SelectField`, `CheckboxField`), the message of a form (`FormMessage`), the link (`TextLink`), the text that only a
  screen reader reads (`ScreenReaderText`) and the title of a page (`PageTitle`, which the focus rule of the shell
  moves focus to).
  The frame of a field (`field-frame.tsx`) stays inside the module: it is the label, the error line and the hint line
  around the control of the text fields and of the select field. The error line (`FieldErrorLine`) is one part, so these
  fields and the checkbox field follow the same alert rule: the line is an alert only when the screen passes an alert
  key. `NarrowTextField` is for an input that is too narrow for a sentence under it, as a year: it renders no error
  line, and its screen renders that line at a wider place.
- `src/shared/page-parts/`: what a page of a signed-in user does, for every feature that has one. It names no feature:
  a page gives its requests, its texts, its sections and its places. Only the block of a conflict has texts of its
  own, from the namespace `library`. The parts with a style have it beside them: `conflict-block.module.css`,
  `load-block.module.css` and `section-links.module.css`.
  - `use-page-load.ts` is the load of a page (`usePageLoad`): the session, and for a signed-in user the requests of
    the page as one load with one failure. A page gives it the options of its queries and the function that reads the
    id of the library from an answer, and gets the answers only when all of them are there. A request whose `enabled`
    is `false` is not sent and not waited for. An answer whose last read failed is not given out, and neither is one
    from before a change that was stored and could not be read again (`onSavedNotRead`). An answer with the id of
    another library means that another account signed in elsewhere in the browser: everything of the first one is
    dropped and the session is asked again before the page loads for that account. After "Try again" and after a loss
    focus goes to the title, or to the section of the address.
  - `load-block.tsx` is the block that stands in the place of the page until then (`LoadBlock`): the loading text of the
    page for every wait, and after a failure the text of its kind, the trace id line and "Try again", which asks only
    what failed. A page whose changes can be stored without being read again also gives `savedText`, which says so.
  - `announcement-region.tsx` is the one hidden text that says how a change ended (`AnnouncementRegion`). It stands
    directly after the title in every state of the page. `useAnnouncement` gives a page the function for a text, and the
    page says with `emptiesOn` which presses empty the region, so a text that comes twice is read twice.
  - `section-links.tsx` has the links to the sections (`SectionLinks`). A page gives the sections, each with its id and
    its finished heading, the name of the navigation and its route. The list may change while the page is open, and a
    heading may be a title of the user. A press brings the heading to the top of the window, with the room above it that
    the style of the section asks for, and puts focus on it, also the second time. A link is no button of the page: it
    closes, saves and asks nothing, so an open form stays as it is.
  - `use-section-address.ts` follows an address with a section (`useSectionAddress`), for the path and the sections the
    page gives it. `showSection` is what a link and an address have in common.
    - The page opens at the section once in a visit, when it is shown for the first time: `usePageLoad` takes the
      function for it as `openAtSection`. A section that is typed later counts as a press, and "Back" and "Forward" move
      the view and no focus. A name that is no section does nothing.
    - It also keeps the section with focus in its place while something above it changes its height, because Safari does
      not. A scroll is no such change: the place it ends at is kept from then on. A difference of one pixel counts as a
      scroll, because Safari can move the page by that much on its own, so after a form closes the page may stand one
      pixel off.
    - Known limit: an address with a section that the user types by hand counts as the first entry in the router's
      history. A jump of two or more entries from it to another page, with a changed form open, can go back by the wrong
      number of entries or load the page anew. The browser asks before it loads anew, so no typed text is lost unseen.
  - `use-open-part.ts` keeps the one form or question that is open on a page (`useOpenPart`). A page names the type of
    its places, which is an object, and every button of the page goes through `press`: it closes an unchanged form and
    does what was pressed, and a changed form is held. The form puts into `formRef` how it tells that it is changed,
    how it says so and what takes focus then.
  - `use-leaving-guard.ts` holds a changed form against a link and against "Back", and lets the browser ask before a
    reload (`useLeavingGuard`). A page gives it its open part. It holds nothing once the session is not signed in, so
    "Sign out" and the move of a guard always work, and the typed text is gone then. It compares the paths, so a move
    between places of the page is never held.
  - `conflict-block.tsx` is the choice of a form whose item was changed elsewhere (`ConflictBlock`): the stored item,
    which the page gives as its normal text, and the two answers.
  - `answer-in-sight.ts` brings the answer to a request into the window, and what has focus with it when both fit
    (`useAnswerInSight`, and `bringIntoSight` for one element). A page gives the message and the parts a user who waits
    has focus in, and nothing is scrolled for a user who went on to another place.
  - `focus-place.ts` is the question whether code may move focus (`isFocusWith`): focus is in one of the given parts, or
    nowhere.
  - `keep-in-place.ts` keeps an element where it is on the screen through a step that changes what stands above it
    (`keepInPlace`).
  - `known-parts.ts` keeps the objects of an older answer that say the same as those of a newer one (`useKnownParts`),
    also when an item or a section stands in another place of its list, and `use-newest.ts` keeps a function the same
    one at each drawing (`useNewest`). So a part in `memo` is not drawn again.
  - `waiting-part.tsx` tells the buttons of a part that the page waits (`WaitingPart`, `useIsWaiting`), and the items
    around them are not drawn again.
- `src/shared/resume/`: what a resume shows, as one pure function from the library and the stored resume
  (`resolveResume`). [What a resume shows](resume-resolver.md) has its rules, each with an example, and
  [it stands by itself](rules.md#the-resume-module-stands-by-itself): it imports nothing outside its folder.
  - `resolve-resume.ts` makes the result, and `library-index.ts` finds the items, with the table of what stands under
    each kind, the one test whether an item is shown and the one order of a list.
  - `resume-types.ts` has the types of the two inputs and of the result. A page hands over the answers of the backend as
    they are. A release stores the result, so its form stays readable.
- `src/shared/formatted-text/`: a text with bold words and links, as a list of runs. It is the only module that
  imports the packages of the editor. Record
  [0004](decisions/0004-formatted-text.md) says why.
  - `formatted-text.tsx` shows the runs (`FormattedText`), with a link only for an address that passes the check of
    `safe-link.ts`.
  - `formatted-text-field.tsx` is the field of a form (`FormattedTextField`): the label, the error line and the hint
    line. It loads the code of the editor, which is a file of its own, and a page calls `loadFormattedTextEditor`
    before it shows a form, so the field is there at once.
  - `formatted-text-editor.tsx` holds the buttons "Bold" and "Link" around the area (`bare-editor.tsx`), and
    `link-part.tsx` the part in which the address of a link is typed. `focus` of the field shows the part of the area
    with the cursor, because a long text is higher than the window of a phone. A form calls `settleLink` of the field
    before it checks its fields for a save, so a typed address is not lost.
  - `editor-schema.ts` names everything a text can hold, and `join-blocks.ts` makes one line of a paste.
  - `composing-key.ts` knows a key press that an input method takes, as for Japanese. Such an Enter does not save, and
    such an Escape does not close the link part.
  - `canonical-runs.ts` gives the one form of a text, in which two texts are compared and a text is sent, and
    `run-document.ts` turns runs into a document of the editor and back.
- `src/shared/library-view/`: how an item of the library reads, for every feature that shows one. It has no form, no
  button and no heading: a feature puts the name over the lines. Its texts are those of the namespace `library`.
  - `item-lines.tsx` is what stands under the name of a job, a role, an education entry, a language, a project, a
    certification and an item of an own section. Each part asks only for the members it shows, so the item can come
    from the library or from a resume.
  - `stored-lines.tsx` is the line of two dates and the text of an item (`DatedTextLines`), each only when it is there.
  - `stored-link.tsx` is a stored address (`StoredLink`): a link in a new tab only when `isSafeWebLink` allows it, else
    plain text.
  - `contact-kinds.ts` has the kinds of a contact, what the value of each one is, and how a contact looks: a value is a
    link only for a kind whose value is one and when `isSafeWebLink` allows the address, and everything else is plain
    text. A kind the app does not know shows as "Other".
  - `date-texts.ts` has the words of dates: one date, a start and an end of which each may be missing, and the two dates
    of a certification.
  - `partial-date.ts` reads, writes and compares a year with an optional month, and has the first and the last year the
    server takes.
  - `language-levels.ts` has the levels of a language in their order, each with its words. A level of the contract
    without words does not compile.
  - `text-runs.ts` turns the stored runs of a text into those of `src/shared/formatted-text/`.
- `src/shared/forms/`: the parts every form and every block that loads its data share. They name no feature and hold
  no text of one: a feature passes its fields and its texts as arguments, as a finished text or as a function from a
  code to one. The parts keep codes only and read a text at every render, so a shown message follows a language
  change. The texts of a failed request, "Try again" and the trace id line come from the shared translation files.
  - `field-error.ts` holds the error of a field as codes, the check that a field has a value, and the check of an
    e-mail address by the server's rule.
  - `request-problem.ts` turns the display state of a failed request into what a message shows: the page's own text
    of a problem code, or the shared text of the request kind with the trace id line. A code the page has no text for
    and a field error for a field the page does not have show the text of a failed request.
  - `use-form-request.ts` is the hook of a running request: one request at a time, its message, and the submit of a
    form. A request the server refuses for a value of a field carries the server's field errors in its outcome.
  - `use-error-lines.ts` is the hook of the error lines of the fields, for the checks of the browser and the field
    errors of the server alike. It moves focus to the first field with an error, which may be an input, a select or an
    editing area, brings that field into the window with its label when one of the two is not whole in it, because
    Safari would cut them, and holds the one rule of when a line is an alert.
  - `use-asked-request.ts` builds the message of a status block, for a request a page sends on its own: the checking
    text or the text of the failure. It keeps the error of the last request while the request is sent again.
    `try-again-button.tsx` is the button "Try again" under it.
  - `use-is-on-page.ts` tells an answer that arrives late whether its part is still on the page.
- `src/shared/testing/`: helpers for the component tests only, which no production file imports. The production type
  check leaves the folder out. `screen-harness.tsx` renders a screen inside a router and a query client and checks
  that "Try again" keeps its place while its request runs. `screen-cases.tsx` holds the cases every screen test
  shares: the kinds of a failed request and the check of a running request. `contrast-theme.ts` shows a page with the
  colors of a contrast theme of the system, which only Chromium can do. `resume-fixture.ts` holds a full library with a
  resume over it and what that resume shows, `resume-generator.ts` makes a library with a resume from a number, and
  `large-library.ts` holds a library of 2,000 items with a resume that shows 1,000 of them.
- `src/shared/i18n/`: the interface texts. It holds the translation files
  (`locales/<language>/<namespace>.json`), the one translation instance and the language select, and it is the only
  module that imports the translation library. The namespace `common` holds the texts of every screen and of the
  header. The namespace `library` holds the texts of the library and of the formatted text field, and the namespace
  `resumes` those of the list of the resumes and of the page that composes one. `isolatedName` puts a name of the user
  into a sentence so that the direction of its letters does not change the order of the words around it.
- `src/shared/legal/`: the version names of the two documents, the terms and the privacy policy. The document pages
  show them and the sign-up request carries them. They equal the version names in the settings file of the backend
  host, which `tooling/document-versions.test.ts` checks.
- `src/api/`: the api module, with the transport, the mutator, the typed errors, the query options and the mock
  worker bootstrap of the component tests. The generated client lives inside it, in `src/api/generated/`, and only
  the api module imports it.
  - The transport (`transport.ts`) sends the request header `X-RC-Request` on every call, which the backend
    requires of every request that changes something.
  - `request-display-state.ts` turns an error of a call into what a screen shows: the kind of the failure, or the
    problem code and the field errors of the backend's answer, each a value of the contract's enums `ProblemCode`
    and `FieldErrorCode`.
  - `request-defaults.ts` holds the defaults of every query and every call. A request is sent also while the browser
    says that it has no connection, so it fails with a text and never waits without an end.
  - The session query (`sessionQueryOptions`) is the app's one query for who is signed in: its answer never goes stale
    by time. It is asked again each time the browser shows the tab again, because the user may have signed out in
    another tab, when a page that needs a session opens (`askSessionAnew`), after `markSessionStale`, after an account
    call that changes the session, and when the browser shows a page it kept. The query client of the shell runs
    `markSessionStale` for an error that `isSessionLostError` accepts.
  - `user-data.ts` holds the prefix `userDataKey` and `dropUserData`. The key of every query whose answer holds data of
    a signed-in user starts with that prefix, as the library and the ways in do, because the rule of the shell finds
    those answers by it. A test of the module lists the queries with the prefix and the three without such data, so it
    fails for a new query until that one is listed.
  - A drop cancels the reads that run, but the answer of a call that changes something still comes, perhaps when another
    user is signed in. Two functions keep such an answer out of the cache. `watchUserData` is called before the request
    is sent, and the function it gives tells whether the data of the user was dropped since. `answerTaker` is the same
    for a call that gets a whole resume back: the function it gives stores the answer, unless the cached one is newer,
    and stores nothing after a drop. Each new call that stores an answer with data of a user goes through one of them.
    What is no query joins the drop with `dropWithUserData`, as the queue of the changes does.
  - The library query (`libraryQueryOptions`) asks for the whole library. It is asked each time its page opens, never on
    window focus or on reconnect, and its answer is dropped when the page is left, so no visit shows the answer of an
    earlier one.
  - The calls that change the library are one hook per route, named after its operation: `useAddSkill`, `useEditSkill`,
    `useDeleteSkill` and `useOrderSkills`. `library-calls.ts` holds those of the profile, the contacts, the jobs, the
    roles and the bullets, `library-flat-calls.ts` those of the summaries, the education, the languages, the projects
    and the certifications, and `library-grouped-calls.ts` those of the skill groups with their skills and of the own
    sections with their items. `library-call.ts` makes them all. A call is sent once, and after the server stored the
    change the library is read again. It answers `saved` with that library, or `savedNotRead`, and rejects only when
    the change was not stored. The call of a move, such as `useOrderContacts`, sends only, because the move reads the
    library itself. `readStoredLibrary` reads the library after a refusal or a move, puts it on the page and gives it
    back, and rejects when that read fails. A page can hand it another read, such as the one of a resume, and takes both
    answers in one step. `showStoredLibrary` does the same behind the page after a change that got
    no answer, and `readPageLibrary` is the read after a stored change, in which only an answer counts. `sent-once.ts`
    holds the options every call of the module shares.
  - `resume-query.ts` holds the two queries of the resumes. The list (`resumesQueryOptions`) is kept for one minute
    after its page was left, and one resume (`resumeQueryOptions`) until the session of its user ends, because changes
    may still be sent for it after its page was left. Both are asked again each time their page opens, never on window
    focus or on reconnect. A resume has a revision that grows with each change of it, and `newerResume` is the one rule
    about it: an answer with a lower revision than the cached one is not stored, whether a read or a change brought it.
  - `resume-calls.ts` holds the three calls about a whole resume: `useCreateResume`, `useRenameResume` and
    `useDeleteResume`. Each is sent once and ends as `saved`, as `savedNotRead` when the list could not be read after
    the change or no page shows it, or as `dropped` when the data of its user was dropped meanwhile: then nothing was
    stored in the app, also after a failure, and the page does nothing. A change that was not stored rejects. A new
    resume is put first into the cached list, which is not read for it. A resume that was already gone counts as
    deleted, and a deletion drops the changes that wait for it. `readPageResumes` reads the list of the open page again,
    such as after a refusal.
  - The ticks and the orders of a resume go through a queue. `resume-changes.ts` and `resume-change-steps.ts` hold the
    queue itself, which knows no route and no cache, and `resume-sending.ts` joins it with the routes, the cache and the
    session: `resumeChangesOf` gives the one queue of a query client, and `useResumeChangeState` the state of one resume
    for a page. The changes of one resume are sent one after another, in the order of the presses. The `phase` of a
    resume is `rest`, `sending`, `retrying` after "Try again", `readingAgain` while the open page is read after a
    refusal, `failed` when the changes can be sent again, or `refused` after a `404` or a `409`, when they never can.
  - The account calls are thirteen hooks, one per changing account route (`useSignUp`, `useVerifyEmail`,
    `useResendVerification`, `useSignIn`, `useSignOut`, `useForgotPassword`, `useResetPassword`,
    `useSetLanguage`, `useGoogleStart`, `useGoogleSignUp`, `useSetPassword`, `useRemovePassword` and
    `useGoogleUnlink`): each is sent once, a sign-in, a Google sign-up and
    a password reset ask the session again before they report success, and a sign-out sets the session to signed
    out. An accepted sign-in whose session request fails is reported as that failure, so the sign-in form shows
    it; the cached session answer stays as it was and stale. The Google sign-up does the same, and it remembers
    that the server accepted it for as long as the page that called it is mounted: a later call sends no sign-up
    and only asks the session again. The Google start is the one call whose success has a body, the address of
    the provider's page, and it leaves the session as it was. The three calls that change a way in
    (`useSetPassword`, `useRemovePassword` and `useGoogleUnlink`) touch neither the session nor the ways in: the
    section "Ways to sign in" asks for the ways in again itself. A second call of one of them while the first
    runs sends nothing and ends as the first does. The answers of these three write the session cookie again and the
    answer of a sign-out deletes it, so the four are sent one after another: a sign-out that is pressed during a
    change waits for the answer of the change, which could otherwise bring the cookie back.
  - The query of the pending Google sign-up (`googlePendingSignUpQueryOptions`) asks the server whose sign-up
    waits in this browser: the answer is "pending" with the address that came from Google, or "none". It is asked
    once by the consent page, also when the development build mounts the page twice, is not repeated by the
    query on window focus, on reconnect or after a failure, and is dropped when the page is left.
  - The account mocks are for the component tests only: `applyAccountMock` sets what the session route and each
    account call answer, `sentAccountRequests` lists the calls the app sent with their bodies, and with no mock
    applied the session is signed out and every call answers success; the Google start answers the fixed address
    `mockProviderAddress`, which no test opens. The session route follows the calls as the server does: an accepted
    sign-in or Google sign-up makes it answer signed in, and an accepted sign-out or password reset makes it answer
    signed out. So a test of a sign-in sets no session answer after the page is on the screen. The mock also sets
    what the route of the pending Google sign-up answers (`pendingSignUp`): a pending sign-up with the fixed address
    `mockPendingSignUpAddress`, none, a held request, or one of the three failures. With no mock applied it answers
    none, and an accepted Google sign-up turns a pending answer into none, as the server does. The mock sets what the
    route of the ways in answers too (`waysIn`): a password alone, which it answers with no mock applied, a Google
    account alone, both, a held request, or one of the three failures. An accepted call that changes a way in changes
    that answer as the server does, and the mock refuses no call by itself. A test of two people in one browser has a
    second account, the session answer `signed-in-as-another`.
  - The library mock works the same way: `applyLibraryMock` sets what the route of the library answers a signed-in
    session, an empty library, a library of the test, a held request, a late answer or a failure. With no mock applied
    it is an empty library, and a signed-out session always gets the refusal of the server. `libraryReads` counts the
    requests, and `releaseHeldLibraryRequests` answers the held ones. The mock also sets what each call that changes the
    library answers (`calls`), `sentLibraryRequests` lists those calls with their bodies, and an accepted one is in the
    next library. `endConnectionWithTheAnswer` ends the connection in the moment a held change is stored.
  - The mocked library refuses by itself what the server refuses: an item or a parent that is gone, an older version, an
    order that is not the one of the whole list, a full list, a full library, and a value that is missing, too long or
    no date. It does not check the form of an address or the signs of a text, it stores the parts of a text as they are
    sent, and it deletes the only role of a job: a test of these refusals names the answer itself. The library and its
    answer stand in `library-mock-store.ts`, the empty and the filled library in `library-mock-fixtures.ts`, the bounds
    and the reader of the values in `library-mock-values.ts`, and the four calls of a kind in `library-mock-kind.ts`.
    `library-mock-item-answers.ts` is the table with one description for each of the thirteen kinds.
  - The mock of the resumes works as the one of the library does: `applyResumesMock` sets the resumes of the server
    (`resumes`) and what each of the eight operations answers (`calls`), `resumeReads` counts the two reads,
    `sentResumeRequests` lists the calls with their bodies, and `releaseHeldResumeRequests` answers the held ones. With
    no mock applied the list is empty. A change is stored when its request arrives, also when its answer is held. The
    ids of a tick are looked up in the library of the library mock, so a test that ticks names a library with these
    items. The server stands in `resume-mock-store.ts`, two resumes in `resume-mock-fixtures.ts`, and the scenarios in
    `resume-mock-scenarios.ts`. A test does not end while a change waits: it waits until `hasUnsaved` of the queue is
    false, or it drops the queue. Otherwise the next change is sent in the time of the next test. `openAppAt` empties
    the cache and not the queue.
  - `leave-for-provider.ts` holds the one function of the app that assigns the window's location:
    `leaveForProvider` moves the browser to the address of the sign-in provider, which the server answered. It
    follows only an absolute `https` address or an address of the app's own origin, which the local stand-in has, and
    throws for every other one, so the screen shows the text of a failed request. A screen
    reads the function from `useLeaveForProvider`, and a component test wraps the screen in
    `LeaveForProviderContext` with a stand-in as its value, because a real move would unload the test page. The
    stand-in comes through a context because a test cannot replace a module of the api module: the setup of the
    component tests loads the api module before any test file.
- `contract/`: the OpenAPI contract the client and the mocks are generated from. It holds `api.json`, the committed
  copy of the contract the backend publishes, written by `pnpm run contract:write`.
- `public-dev/`: the MSW service worker script, served only to the component tests. The dev server and the
  production build have no public folder.
- `e2e/`: Playwright browser tests and their fixtures, run on Chromium, Firefox and WebKit. A run starts the backend
  itself, builds the app and serves the build, on ports 5081 and 5174, with a new SQLite file. `database-folder.ts`
  makes the temp folder of that file and removes it when the run ends. A run also gives the backend its own mail folder,
  the folder `mail` beside the database file (`mail-folder.ts`), the app's address on port 5174 as the public address of
  the links, a poll time of 200 ms for the e-mail worker, a low password hash iteration count, no wait between two
  e-mails to one account, high rate limits and a stamp check interval of one second, so a password reset and a change of
  the ways in end the session of another browser within the test. It also names the local stand-in as the provider of
  Google sign-in, at the address of that backend, with the two fixed client values of the stand-in, so a developer's own
  Google values never reach a run and no run asks Google. These values are fit only for a test and are set only in
  `playwright.config.ts`, as environment variables of the backend the run starts; of them, the provider and the two
  client values are also in the Development settings file of the backend. `caught-mail.ts` reads the e-mails the backend
  caught: `waitForMail` waits for the newest e-mail for an address and `linkOf` gives the link in it.
  - `account.ts` holds the steps the account tests share: a new address under `example.test` (`newAddress`), the
    sign-up form (`fillSignUpForm`, `signUp`), the link of a caught e-mail opened in the page (`openMailLink`), the
    sign-in form (`submitSignInForm`, `sendSignInForm`, `signIn`), the page after a sign-in, which is the list of the
    resumes (`expectResumesPage`, where `signIn` ends), the way from there to the account page with the link of the
    header (`goToAccount`), sign-out from the header (`signOut`), the
    forgot-password form (`askForReset`), what the session route answers for the page (`sessionStateOf`), a
    verified account with nobody signed in (`makeVerifiedAccount`), the requests of a page to one path
    (`requestsTo`) and the helpers of the keyboard tests: what has focus (`focusedStop`, `expectFocusOn`), whether
    Tab stops on links (`tabReachesLinks`), the stops a test expects (`reachableStops`, `stopsThrough`) and the walk
    over them (`tabThrough`). It also holds the step
    that answers the page of the local stand-in for Google sign-in (`passStandIn`): it waits for the page by its
    title, types the address, sets the box of the verified address and the subject when the test gives them, and
    presses "Continue" or "Cancel". The texts of that page and the start of its path are constants of the file
    (`standInPage`), as is the name of the Google button (`continueWithGoogle`). The step of a whole trip
    (`continueWithGoogleAs`) presses that button in the main part of the page and answers the stand-in, and the
    texts the sign-in page shows after a trip that signed nobody in are constants too (`googleResultTexts`). The
    step of a whole Google sign-up (`signUpWithGoogle`) makes the trip from the sign-up page, ticks the consent
    box of the consent page and presses "Create account"; it ends on the list of the resumes too. A shared check
    sees the account page of an account (`expectAccountPage`). The path and the texts of the consent page are
    constants of the file (`googleSignUpPage`). For the section "Ways to sign in" the file holds its texts (`waysInSection`), the
    finders of its heading and of the group of a row (`waysInHeading`, `wayInGroup`), the step that adds a
    password (`addPassword`), the step of a whole connect, which presses "Connect Google" in the Google row and
    answers the stand-in (`connectGoogle`), and the texts the Google row shows after that trip
    (`connectResultTexts`).
  - `library.ts` holds the steps the library tests share: the page opened by its address (`openLibrary`), a part by
    its heading (`partOf`), the buttons of an item by its name (`itemNamed`) and the save with the Enter key
    (`saveForm`). `openNewLibrary` opens the page of a new account, and `addContact`, `addJob` and `addBullet` add an
    item with the form of the page. `openItem` opens the form of a stored item and `deleteItem` deletes one, both with
    the keyboard. `linkLastWords` makes a link of the last words of a formatted text. For the text of a bullet the
    file holds the stops of its field (`bulletField`), its area (`bulletArea`), a selection made with keys
    (`selectBack`, which ends when the browser has told the page what is selected), a key with the command key of the
    editor (`pressCommand`) and the comparison of a formatted text by its words, its bold parts and its links
    (`expectText`).
  - `library-content.ts` says what a filled library can hold (`LibraryContent`). `openFilledLibrary` opens the page of a
    new account with such a library, which the page sent with requests of its own, for a test that looks at a full
    library and does not prove how it was typed.
  - `library-journey.ts` has the walks of a test that uses nothing but keys (`startJourney`), and the stops of the
    page: those of an item (`actionsOf`, `actionsOfOnly`) and those of all sections (`stopsOfSections`), which knows
    the add button of each list.
  - The spec files, one per subject: `app.spec.ts` (the shell and the start screen on the real backend),
    `language.spec.ts` (the language select), `sign-up.spec.ts` (sign-up, the verification e-mail and its link, and
    what sign-in says before the verification), `session.spec.ts` (a user who is still signed in after the browser was
    closed and opened again, the session cookie, the way back to the account page and to the page of one resume after a
    sign-in, a signed-in user who opens the sign-in page and is sent to the list of the resumes, and sign-out from the
    account page and from a public page),
    `password-reset.spec.ts` (the reset link of the caught e-mail, the new password, a link that works once, and the
    reset that ends the sessions of the account), `google-start.spec.ts` (a press on "Continue with Google" on the
    sign-in page and on the sign-up page opens the page of the stand-in under the app's own origin, with no request to
    another origin, and "Back" from there shows the sign-in page at rest with a button that works),
    `google-sign-in.spec.ts` (the trips to Google that sign nobody in: a Google sign-in with the address of an
    existing account does not open the account, and the password still does; an address Google does not call verified
    makes no account; a cancel shows its notice; a reload does not show a result again; and the return address
    survives a refused trip), `google-sign-up.spec.ts` (a visitor signs up with Google and has to accept the two
    documents on the consent page before the account exists; a later Google sign-in with the same address opens the
    same account every time, and lands on the return address when the sign-in page has one; a Google sign-up replaces
    an account of the address that was never verified, so its password opens nothing afterwards; the consent page with
    no pending sign-up shows the way back; and a signed-in user is sent from the consent page to the list of the
    resumes),
    `google-ways-in.spec.ts` (the ways into an account on the account page, which proves two things. A user with a
    password connects Google and signs in with it, and a user who came through Google adds a password and signs in
    with it. And with both ways a user removes either one while the other stays, and cannot remove the last one: its
    button is unavailable with its sentence, also after a reload, and a press sends nothing. The spec also holds that
    a Google account of another account cannot be connected, that a cancelled connect shows its notice, that the
    browser that made a change stays signed in, and that another browser of the account is signed out),
    `google-keyboard.spec.ts` (the Google parts with the keyboard alone: "Continue with Google" comes after the submit
    button, Enter in a field never starts a trip, a whole Google sign-up, the consent page and the section "Ways to
    sign in" with their tab order and where focus goes; a result of a trip moves no focus; and no page with a Google
    part scrolls sideways at 320 px, in English and in Spanish), `keyboard.spec.ts` (the forms with an address, the
    header and the footer with the keyboard alone: the tab order and where focus goes), `library-profile.spec.ts` (a
    profile that is added, edited and read after a reload, a changed form that holds a link and "Back", two tabs that
    edit one profile and never go over each other unseen, and a form of one account that saves nothing into another
    one), `library-contacts.spec.ts` (a contact of each kind, and a contact that is edited, moved and deleted with the
    keyboard, each read after a reload), `library-jobs.spec.ts` (jobs, their roles and their bullets, one with a bold
    word and a link, that are added, edited, moved and deleted with the keyboard, each read after a reload),
    `library-bullets.spec.ts` (the editor of a bullet: bold by button and by key, a link, undo and redo, a paste of
    another page, texts that look like code, and no style element in the page), `library-sections.spec.ts` (the
    sections whose list stands on the page: two items are added to each, and one is edited, moved and deleted, each
    read after a reload, with its bold words and its links), `library-groups.spec.ts` (a group of skills and an own
    section with what stands in them: several skills one after the other, a group that is deleted with its skills,
    two items with one title, and a whole group and a whole own section that are moved, the section with another title
    too, while what stands in them stays there), `library-keyboard.spec.ts` (the library with the keyboard alone: a job, a bullet, a
    move and a delete, the tab order of the page with every kind of item and of each form of the profile, the contacts
    and the jobs, and where focus goes, each time with its ring in the window), `library-keyboard-sections.spec.ts`
    (both forms of every other kind: the fields forward and back, "Save", "Cancel" and Enter, and where focus goes),
    `library-narrow.spec.ts` (every state of a library with the longest texts of every kind at 320 px, in English and
    in Spanish: nothing stands outside the window and each button label takes one line; and on the window of a phone
    the cursor of a long bullet, a message and the heading after a delete are in view), `library-two-tabs.spec.ts` (a
    change, a delete and a move that are refused because another tab was faster, a form of one account that saves
    nothing into the library of another one, a session that ends with a form open, and the ways out that a changed
    form holds), `library-section-links.spec.ts` (the links to the sections and their addresses: where the view and
    focus go after a press, "Back", "Forward", a typed address and "Library" in the header, with a changed form or a
    question that stays open, a save that ends after the user went to another section, and a form that closes below
    its button), `library-wrong-field.spec.ts` (after a submit with an error the first wrong field stands in the
    window with its label, for each kind of field and for the sign-up form, and the page does not move when it did
    before), `library-isolation.spec.ts` (two accounts in one browser: the next user sees an empty library and no
    word of the one before, also in a page that stayed open) and `foreign-origin-guard.spec.ts` (the guard of
    `fixtures.ts` itself).
  - A keyboard test asks the browser whether its Tab key stops on links (`tabReachesLinks`), because that is a
    setting of the browser: Safari, and a WebKit build that follows it, skips links. Where the answer is no, the
    test leaves the link stops out of the tab order it expects, and its report carries the annotation "Tab stops
    on links" with the answer.
  - A test that selects text with the keyboard does so with `selectBack`. The browser tells the page what is selected
    a moment after the key, before it draws its next picture, so a test that presses a button sooner acts on the
    selection without its last key. `selectBack` ends after that picture.
  - The cookie test of `session.spec.ts` reads the attributes of the session cookie from the `Set-Cookie` header
    of the sign-in answer in every browser. It also reads `SameSite` from the browser's cookie list where a probe
    cookie shows that the list keeps the value, and its report carries the annotation "The cookie list keeps
    SameSite" with the answer.
- `tooling/`: the app's own check scripts, run by the package scripts, and their proofs.
- `proofs/`: the known-bad and clean samples the tooling proofs run the checks against.
- `docs/`: this page, the rules (`rules.md`), the rule matrix (`rule-matrix.md`) and the decision records.

Tests live in two places. A component test sits beside the file it tests (`button.tsx` and
`button.test.tsx`). A browser test that opens the whole app lives in `e2e/`, and every e2e test imports `test`
and `expect` from `e2e/fixtures.ts`, which fails the test on any request to an origin other than the app's. A test
that needs one more browser context, for a second browser or for the same browser opened again from a saved storage
state, opens it only with `openGuardedContext` of the same file, so that context is guarded too. The Firefox of a run
remembers no form entries: with that memory on, Firefox sometimes keeps a press of a test for itself
(`playwright.config.ts` has the numbers).

`tooling/vitest-browser-setup.ts` gives every component test the same start: the mocks answer as at the start, the
browser's storage is empty, the interface is English, and the mouse pointer stands in the last corner of the window. The
browser keeps one pointer for all tests, and a control that is drawn under it takes its hover look. A test ends only
after its page has left and no call of the api module runs, so a request of one test is never counted in the next one. A
failed read is sent again after a pause, and that wait counts too (`tooling/open-calls.ts`). The file also gives a
connection that a mock breaks the same error in every browser, and in WebKit it removes the service worker of the mock
after each file.

The component tests use one fixed port. To run them in two checkouts at the same time, set the variable `COMPONENT_PORT`
in one of them to another port. They run on Chromium. What depends on the engine, such as the editor, focus and the
keys, is run on another one by hand with `COMPONENT_BROWSER`, as the
[rule on coverage](rules.md#component-coverage-of-90-lines-and-80-branches) says. In WebKit the tests of the library
hold. About fifty tests of the account pages, the sign-up and the header fail there, because Safari gives a button no
focus from the pointer and its Tab key skips links; `vitest.config.ts` says so at the variable. A test that is about
focus presses with `pressByKey` of `src/shared/testing`.

## Adding a kind of library item

The [steps of the backend](../../../backend/docs/user-data.md#adding-a-kind-of-library-item) come first. They end with
the new contract and the generated client. A certification is the model of a kind with a list of its own, a group of
skills of a kind that other items stand under, and a skill of a kind under another item. The files stand in
`src/features/library/`, unless a step says otherwise.

1. **The api module.** Write the four hooks in `library-flat-calls.ts` or `library-grouped-calls.ts` and export them
   from `index.ts`: `libraryCall` for the add, the edit and the delete, and `sentCall` for the order. Add the two names
   of the kind and its description to `library-mock-item-answers.ts` and an item to `library-mock-fixtures.ts`. Add a
   row to the table of `library-item-calls.test.tsx`, list the new mocks in `generated-mocks.test.ts`, and add a refused
   request to `library-mock-scenarios.test.ts`.
2. **The place on the page.** Add the kind to `LibraryItemKind` in `use-library-focus.ts`. The type check then asks
   for its line in the table of the kinds (`library-kinds.ts`) and for its line in the table of forms
   (`open-form.tsx`). A kind with a list of the page also gets its section in `library-sections.ts`; the type check
   then asks for a third line, what stands in the section, in the table of `library-screen.tsx`. Add its row to
   `library-rows.test.ts`: its parent, its list and the headings around it. Add the heading to `sectionHeadings` and
   an item to `sectionLists` in `library-test-page.tsx`, the empty text to `library-screen.test.tsx`, the address to
   `library-section-links.test.tsx`, and the heading and the empty text to `sectionNames` and `emptyParts` in
   `e2e/library.ts`.
3. **The values.** Write the fields, the values of the form, the request and the check, with the rules of
   `field-rules.ts`. The values, the check and the request of dates, a text or both come from `date-fields.tsx`,
   `text-part.tsx` and `dated-text.tsx`. A new bound in `library-limits.ts` is a copy of the one of the backend. Write
   the table of the error texts with the helpers of `field-texts.ts`, and add a new text to the namespace `library` in
   every language, its key to `locales.test.ts`, and the key of an error text to `field-texts.ts` too.
4. **The parts.** Write the group of fields from the ready ones that [the structure](#structure) names, and in
   `<kind>-form.tsx` the `ItemKind` and the component that hands it to `KindForm`. A kind that is one line of text
   gives its words and its requests to `one-line-form.tsx` instead. What stands under the name of an item is a part of
   `item-lines.tsx` in `src/shared/library-view/`, because a resume shows the same lines. `<kind>-view.tsx` puts the
   name over them for the choice after a conflict. Then write the `ListKind` and give it to an `ItemSection`, as
   [the structure](#structure) describes: in `<name>-section.tsx` for a list of the page, or in the `listOf` of the
   kind it stands under.
5. **The tests.** Call `kindCases` once with both forms and the list. Give the kind its line in `open-form.test.tsx`,
   which the type check asks for, and its rows in `drawn-items.test.tsx`.
6. **The browser tests.** Add the text of the add button to `libraryTexts` in `e2e/library.ts`, the button to
   `stopsOfSections` in `e2e/library-journey.ts` and the kind to `LibraryContent` in `e2e/library-content.ts`. A kind
   with a list of the page is an entry in the table of `library-sections.spec.ts`; one under another item has a test
   like those of `library-groups.spec.ts`. The forms are an entry in `library-keyboard-sections.spec.ts`. Then give
   the kind to the full library of `library-keyboard.spec.ts`, the longest one of `library-narrow.spec.ts` and the
   first user of `library-isolation.spec.ts`.
7. **The privacy policy.** It names what the product stores. When the kind holds something the policy does not name yet,
   add it to the namespace `legal` in every language and to `libraryFacts` in `legal-screens.test.tsx`, and give the
   policy a new version name in `document-versions.ts` and in the settings file of the backend host.

## Commands

Run each command in `src/frontend/user-app/`.

| Command                          | What it does                                                                                        |
| -------------------------------- | --------------------------------------------------------------------------------------------------- |
| `pnpm install --frozen-lockfile` | Installs exactly the packages in the committed lockfile                                             |
| `pnpm run browsers`              | Downloads Chromium, Firefox and WebKit with their system libraries                                  |
| `pnpm dev`                       | Starts the dev server on port 5173; it forwards `/api/` and `/dev/google-stand-in/` to the backend  |
| `pnpm run contract:write`        | Run while the backend runs in Development: writes the published contract into `contract/api.json`   |
| `pnpm run generate`              | Regenerates the client and mocks from `contract/`, and the MSW worker                               |
| `pnpm run check:static`          | `pnpm check` without the component tests; the CI `static` job runs it                               |
| `pnpm check`                     | Every check except the e2e tests, from the toolchain pins to the production bundle                  |
| `pnpm run test:e2e`              | The e2e tests on the three engines; the run starts the backend, builds the app and serves the build |
| `pnpm check:full`                | `pnpm check`, then the e2e tests on the three engines                                               |

`pnpm dev` needs the backend on `http://localhost:5080`: the dev server forwards every request under `/api/` to
it, so the page calls only its own origin, `http://localhost:5173`. It forwards one more path,
`/dev/google-stand-in/`: the backend serves the local stand-in for Google sign-in there, in development only, and
its page has to open on the app's own origin. `tooling/dev-server-forward.test.ts` pins the two paths, and nothing
else is forwarded. To forward to another address, set the environment variable `BACKEND_URL` before `pnpm dev`.
The [root README](../../../../README.md) has the command that starts the backend. A browser that opened the app
while the dev server still served the mock worker can still hold that service worker: unregister it once in the
browser's developer tools.

The e2e tests do not use that backend. A run starts its own backend on port 5081, builds the app and serves the build
on port 5174 with the same two forwards, with a new SQLite file in a temp folder of its own, so it needs the .NET SDK
and both ports free, and it never touches a developer's running programs or database. The run removes that folder when
it ends.

CI runs the same package scripts, so a local run and a CI run check the same things.

## CI

The frontend has its own GitHub Actions workflow, `.github/workflows/frontend.yml`, named `frontend`. It runs on a
push to `main` and on pull requests, but only when a file it depends on changes: a file under
`src/frontend/user-app/`, one of the frontend workflow files, one of the actions they use (`setup-frontend`,
`setup-dotnet` and `upload-results`), a file of the backend solution folder `src/backend/resume-constructor-core/`, or
`global.json`. The backend files are in the list because the browser tests start the real backend. A pull request
that changes none of these, such as one that changes only Markdown in the root `docs/`, does not run it; the
`backend` workflow runs on every pull request. A newer push to a pull request cancels the older run.

The workflow calls three reusable workflows, one job each. Every job runs the `setup-frontend` action, which
installs pnpm from `packageManager` and Node from `.node-version` and runs `pnpm install --frozen-lockfile`, and then
runs one package script in this folder:

| Job         | Workflow                 | Package script                                                                                   |
| ----------- | ------------------------ | ------------------------------------------------------------------------------------------------ |
| `static`    | `frontend-static.yml`    | `pnpm run check:static`: every stage of `pnpm check` except the component tests                  |
| `component` | `frontend-component.yml` | `pnpm run test:component`: the component tests on Chromium with the coverage gate                |
| `e2e`       | `frontend-e2e.yml`       | `pnpm run test:e2e --project=<engine>`, once each on Chromium, Firefox and WebKit, fail-fast off |

Each job installs the browser it needs with `playwright install --with-deps`. The `e2e` job also runs the
`setup-dotnet` action, before the `setup-frontend` action: it installs the .NET SDK of `global.json`, restores the
backend in locked mode and builds it in Release, so the browser tests can start the backend. No job uses a container
or Docker.
A failed browser test leaves its trace, the record of every step, page and request, among the results the job uploads.

`pnpm check` runs `check:static` and then `test:component`, so a local run checks what the `static` and `component`
jobs check, and `pnpm check:full` adds the e2e tests. `WorkflowTests` in the backend ArchitectureTests check the
triggers, the path filter, the package scripts, the engines, the toolchain setup, the .NET step of the e2e job, the
ban on containers and the hardening of the workflows; the matrix rows [F-08](rule-matrix.md#f-08),
[F-10](rule-matrix.md#f-10) and [F-35](rule-matrix.md#f-35) name them.

## Rules

- [Frontend code rules](rules.md): every rule of the app's code, each under its own heading with an `Enforcement:`
  line.
- [Rule matrix](rule-matrix.md): how each rule is enforced and proven, its scope and its exemptions, and the only
  place to change that. `pnpm run check:matrix` checks it on every `pnpm check`.

## Decision records

Each record states its context, the decision and its consequences.

- [0001 Frontend stack](decisions/0001-frontend-stack.md): TypeScript, a Vite static SPA and React, with pnpm,
  orval, ky, TanStack Query, Zod, MSW, TanStack Router and CSS Modules, taken as one set from the LangProj frontend.
- [0002 Development and browser tests use the real backend](decisions/0002-dev-and-e2e-use-the-real-backend.md):
  the dev server forwards `/api/` and `/dev/google-stand-in/` to the backend, the browser tests start the backend
  with a new SQLite file and open the built app, and the mock worker runs only in the component tests.
- [0003 Interface translations](decisions/0003-interface-translations.md): `i18next` with `react-i18next` behind the
  one module `src/shared/i18n/`, bundled JSON files with keys typed from English, and the language saved in the
  browser and kept out of the address.
- [0004 Formatted text](decisions/0004-formatted-text.md): bold words and links as a list of runs and not as HTML or
  Markdown, an editor on Tiptap with a closed schema behind the one module `src/shared/formatted-text/`, and no raw
  HTML in the app.
