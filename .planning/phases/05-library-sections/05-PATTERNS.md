# Phase 5: Library sections - Pattern Map

**Mapped:** 2027-01-01, on the code of `feature/04-library-core` at `a7fb6b5`
**Files analyzed:** 47 rows below; a row with "per kind" stands for nine files, or for the number it names
**Analogs found:** 42 exact or role matches, 2 partial, 3 without one (and the guard test with 2,000 items, a case inside a test file)

Line numbers are those of the code now. They replace the ones of `05-RESEARCH.md` and of `04-19-SUMMARY.md` where
they differ. Found by reading; no test was run. All analogs are tracked files. A line of a file that the fix round of the screens changed is the line after that round.

Path prefixes:

| Short | Full |
|-------|------|
| `Domain/`, `DAL/`, `Application/`, `Application.Abstractions/`, `API/`, `API.Abstractions/`, `CompositionRoot/`, `IntegrationTests/` | `src/backend/resume-constructor-core/ResumeConstructor.Core.<name>/` |
| `lib/` | `src/frontend/user-app/src/features/library/` |
| `src/`, `e2e/` and other app files | `src/frontend/user-app/` |

Read these first:

1. [Code written once per kind in the app](#code-written-once-per-kind-in-the-app-base-of-the-general-form-in-10): the base of the general form.
2. [Pinned places](#pinned-places-every-list-count-and-test-a-new-kind-extends): the checklist for the acceptance criteria.
3. [Where the research and the code differ](#where-the-research-and-the-code-differ).

---

## File Classification

### Backend

| New/Modified file | Role | Data flow | Closest analog | Match |
|---|---|---|---|---|
| `Domain/Library/{Summary,SkillGroup,Education,SpokenLanguage,Project,Certification,CustomSection}.cs` (new, 7) | model | CRUD | `Domain/Library/Contact.cs` | exact |
| `Domain/Library/{Skill,CustomItem}.cs` (new, 2) | model | CRUD | `Domain/Library/Role.cs` | exact |
| `Domain/Library/XValues.cs` (new, per kind) and `BulletValues.cs` | model | transform (checks) | `RoleValues.cs`, `ContactValues.cs` | exact |
| `Domain/Library/LanguageLevel.cs` (new) | model (enum) | — | `Domain/Library/ContactType.cs` | exact |
| `Domain/Library/{ItemValues,RootValues,ChildValues}.cs` (new) | model (base class) | transform | none | none |
| `Domain/Library/TextRules.cs` (from `BulletRules.cs`), `ValueReader.cs` | utility | transform | `BulletRules.cs`, `ValueReader.cs` | exact |
| `Domain/Library/{UserLibrary,LibraryItemKind,ChangeAction,LibraryField}.cs`, `Bullet.cs`, old values (modified) | model | CRUD | themselves | exact |
| `DAL/Library/LibraryKindMapping.cs` and a second mapping file; `LibraryItemMapping.cs` | config | CRUD | `LibraryKindMapping.cs` | exact |
| `DAL/ChangeLog/XStateWriter.cs` (new, per kind) | utility | transform | `RoleStateWriter.cs`; with a text `BulletStateWriter.cs` | exact |
| `DAL/ChangeLog/{StateWriters,ChangedItemKind}.cs` (modified) | config | transform | themselves | exact |
| `DAL/Migrations/*_LibrarySections.cs` (new) | migration | batch | `20270101110349_Library.cs` for form only | partial |
| `Application.Abstractions/Library/{IXService,XDto,XValuesDto}.cs` (new, per kind), `LanguageLevel.cs`, `LibraryDto.cs` | service contract | request-response | `IContactService.cs`, `IRoleService.cs`, `ContactDto.cs`, `ContactValuesDto.cs` | exact |
| `Application/Library/XService.cs` (new, per kind) | service | CRUD | `ContactService.cs`; with a parent `RoleService.cs` | exact |
| `Application/Library/LibraryChangeRunner.cs` (+ `AddAsync`, `EditAsync`) | service | CRUD | its own `ReorderAsync`, lines 128-148 | role |
| `Application/Library/{LibraryMapping*,LibraryFieldPaths,LibraryRegistration}.cs` | utility, config | transform | themselves | exact |
| `API.Abstractions/Library/{AddX,EditX}RequestDto.cs`, `XResponseDto.cs` (new, per kind), `LanguageLevel.cs` | contract | request-response | `AddContactRequestDto.cs`, `EditRoleRequestDto.cs`, `RoleResponseDto.cs`, `ContactType.cs` | exact |
| `API.Abstractions/{ApiRoutes.cs,Library/LibraryResponseDto.cs}` (modified) | contract | request-response | themselves | exact |
| `API/Library/XEndpoints.cs` (new, per kind) | route | request-response | `RoleEndpoints.cs`, `ContactEndpoints.cs` | exact |
| `API/Library/KindRoutes.cs` (new) | route helper | request-response | `RoleEndpoints.Map`, lines 42-56 | partial |
| `API/Library/{LibraryEndpoints,LibraryResponses*}.cs` | route, utility | transform | themselves | exact |
| `API/Protection/RequestBodyLimitMiddleware.cs:41` | middleware | request-response | itself | exact |
| `CompositionRoot/appsettings.json:33` | config | — | itself | exact |
| `IntegrationTests/Library/XTests.cs` (new, per kind) | test | request-response | `ContactTests.cs`; with a parent `RoleTests.cs` | exact |
| `IntegrationTests/Domain/*RuleTests.cs` (new, the rules of the kinds) | test | transform | `Domain/ItemRuleTests.cs` | exact |
| The walks, fillers and counts of `IntegrationTests/` (modified) | test | batch | themselves; see the pinned places | exact |
| `IntegrationTests/Persistence/MigrationChainTests.cs` (+ a filled library) | test | batch | its lines 29-57 | role |

### App

| New/Modified file | Role | Data flow | Closest analog | Match |
|---|---|---|---|---|
| `lib/item-kind.ts` (new, the descriptor type and the table of kinds) | config | transform | `ItemSaveOptions`, `lib/use-item-save.ts:38-97` | role |
| `lib/kind-form.tsx` (new, the one form) | component | request-response | `ContactForm`, `lib/contact-item.tsx:94-125` | exact |
| `lib/item-section.tsx` (new, the list part and its row) | component | CRUD | `lib/contacts-part.tsx`, `lib/contact-item.tsx:133-154` | exact |
| `lib/item-group-card.tsx` (new, a card with a list inside) | component | CRUD | `lib/job-card.tsx`, `lib/bullets-list.tsx` | exact |
| `lib/library-part.tsx` (moved out) | component | — | `lib/library-screen.tsx:69-75` | exact |
| `lib/section-links.tsx` and its style, test (new) | component | event-driven | none | none |
| `lib/date-fields.tsx` (moved out, with the box) | component | transform | `lib/role-fields.tsx:26-106`, `165-173` | exact |
| `lib/text-part.tsx` (new, label, optional or not) | component | transform | `lib/bullet-form.tsx:40-80` | exact |
| `lib/field-rules.ts` (moved out) | utility | transform | `lib/library-field-checks.ts:23-55`, `118-184` | exact |
| `lib/x-values.ts` (new, per kind) | utility | transform | `lib/item-values.ts:250-316`, role dates `56-169`, text `414-451` | exact |
| `lib/x-fields.tsx` (new, per kind) | component | transform | `lib/contact-fields.tsx`, `lib/role-fields.tsx` | exact |
| `lib/x-section.tsx` (new, per kind or per parent) | component | CRUD | `lib/contacts-part.tsx`, `lib/job-card.tsx` | exact |
| `lib/{open-form.tsx,library-rows.ts,use-library-focus.ts,library-texts.ts,library-screen.tsx,use-leaving-guard.ts,use-item-order.ts}` (modified) | mixed | mixed | themselves | exact |
| `lib/section-cases.tsx` (new, shared cases of a section) | test helper | event-driven | `itemFormCases`, `lib/item-form-cases.tsx:560-575` | role |
| `lib/x-section.test.tsx`, `x-values.test.ts` (new, per kind) | test | event-driven | `lib/contacts-part.test.tsx:74-120` | exact |
| `src/api/library-calls.ts`, `src/api/index.ts` | service | CRUD | themselves, `library-calls.ts:124-184` | exact |
| `src/api/library-mock-scenarios.ts` | test helper | CRUD | itself, lines 285-448 | exact |
| `contract/api.json`, `src/api/generated/**` | generated | — | the committed copies; written by the tool, never by hand | exact |
| Locales, `locales.test.ts`, legal texts and version | config | — | themselves | exact |
| `e2e/library-sections.spec.ts` (new), `e2e/library.ts` | test | event-driven | `e2e/library-contacts.spec.ts`, `e2e/library-jobs.spec.ts` | exact |
| `e2e/library-section-links.spec.ts` (new) | test | event-driven | none | none |

`lib/` names of new general parts are proposals; CONTEXT leaves them free.

---

## Pattern Assignments: backend

### A root kind in the domain

**Analog:** `Domain/Library/Contact.cs:22-53`. Constructor, edit that answers "nothing changed", and the constructor of EF Core:

```csharp
    internal Contact(ItemSeed seed, Guid accountId, int position, ContactValues values)
            : base(kind: LibraryItemKind.Contact, seed: seed, accountId: accountId, parentId: null, position: position)
    ...
    internal bool Edit(ContactValues values)
    {
        if (Type == values.Type
                && string.Equals(a: Value, b: values.Value, comparisonType: StringComparison.Ordinal)
                && string.Equals(a: Label, b: values.Label, comparisonType: StringComparison.Ordinal))
        {
            return false;
        }
        ...
        RaiseVersion();
        return true;
    }

    [Obsolete(message: "For EF Core only.")]
    private Contact()
```

- **A child** (`Skill`, `CustomItem`): `Domain/Library/Role.cs:26-38`. It takes the parent object and passes
  `accountId: job.AccountId, parentId: job.Id`, so a child never has another owner than its parent.
- **A text:** `Domain/Library/Bullet.cs:31-41` compares with `Text.Equals(other: text)`. An optional text needs
  `Equals(objA:, objB:)`, because both sides can be null.

### The values and their check

**Analog:** `Domain/Library/RoleValues.cs:29-52`, one `ValueReader` that collects every broken rule:

```csharp
        var reader = new ValueReader();
        string titleLine = reader.ReadRequired(
                field: LibraryField.RoleTitle, value: title, limit: LibraryLimits.MaxNameLength);
        PartialDate startDate = ReadStart(reader: reader, start: start);
        PartialDate? endDate = reader.ReadDate(field: LibraryField.RoleEnd, value: end);
        if (endDate is not null && endDate.IsBefore(other: startDate))
        {
            reader.Refuse(field: LibraryField.RoleEnd, kind: RuleKind.Invalid);
        }
```

| Rule to make general | Where it is now | Goes to |
|---|---|---|
| Two dates | `RoleValues.cs:36-41` | `ValueReader`, with both fields as arguments and both dates optional |
| A web address | `ContactValues.cs:79-106` (`ReadLink`, `ReadAddress`) | `ValueReader`. `ReadAddress` refuses an empty value as `Required`; an optional link must not |
| A formatted text | `BulletRules.cs:15-47`; `OfText` and `OfLink` name `LibraryField.BulletText` and `BulletLink` | `TextRules`, required and optional |
| An enum that is not in the list | `ContactValues.cs:60-62`: `reader.Refuse(field: LibraryField.ContactType, kind: RuleKind.Invalid)` | the same for the level |

### `UserLibrary`: one add and one edit

General already: `ListOf` (61-65), `Delete` (207-227), `Order` (239-253), `AddTo` (259-271), private `Edit` (273-284).
Named by kind and to be replaced: `AddContact` (94-99), `AddRole` (135-142), `AddBullet` (149-156), `EditContact`,
`EditJob`, `EditRole`, `EditBullet` (163-196). `AddJob` (107-128) stays and calls the new add for its role. The order of
the checks to keep, from `AddRole`:

```csharp
        return _list.Find<Job>(id: jobId) is Job job
                ? AddTo(
                        parentId: jobId,
                        make: position => new Role(seed: seed, job: job, position: position, values: values))
                : Refuse(outcome: LibraryChangeOutcome.NotFound);
```

`Delete` names one kind, `item is Role` at line 220, for the last role. It is a rule and stays; no new kind has one like it.

### Columns and discriminator

**Analog:** `DAL/Library/LibraryKindMapping.cs:44-68`. A date has `HasConversion<PartialDateConverter>()` and
`HasMaxLength(maxLength: PartialDateConverter.MaxLength)`, a text `HasConversion<FormattedTextConverter>()` and no length,
a link `LinkAddress.MaxLength` (line 26). The class lists an `IEntityTypeConfiguration<X>` per kind in lines 14-18.
Register each kind in `DAL/Library/LibraryItemMapping.cs:22-26`:

```csharp
        builder.HasDiscriminator(propertyExpression: item => item.Kind)
                .HasValue<Contact>(value: LibraryItemKind.Contact)
```

### State writer

**Analog:** `DAL/ChangeLog/RoleStateWriter.cs:8-31`, whole. Each member has the name of its column, and a date is written as
`role.End?.ToString()`. `BulletStateWriter.cs:30-31` writes the text with `WriteRawValue`, which takes no null: one shared helper
writes null for the four kinds with an optional text. A summary always has a text.

### Service of a kind

**Analog:** `Application/Library/ContactService.cs`, for a parent `RoleService.cs`. What is written in each class now:

| Step | `ContactService` | `RoleService` | Moves to |
|---|---|---|---|
| Check and refuse, in the add and in the edit | 27-31, 54-58 | 27-31, 49-53 | `LibraryChangeRunner.AddAsync`, `EditAsync` |
| The library id of the body is the one of the account | 33-36 | none | `AddAsync` of a root kind |
| The seed is made before the change, so a repeated try keeps the id | 38 | 33 | `AddAsync` |
| `Invalid` and `ChangeAsync` | 106-124 | 103-121 | gone |
| `DeleteAsync`, `ReorderAsync` of one call each | 68-94 | 63-90 | stay |

Keep the order of the root add: check the values, then compare the library id, then make the seed.

### Endpoints of a kind

**Analog:** `API/Library/RoleEndpoints.cs`. `Map` (42-56) is the same in every kind but for names and patterns, and is what
`KindRoutes` takes over:

```csharp
        RouteGroupBuilder roles = app.MapGroup(prefix: string.Empty);
        roles.ProducesProblem(statusCode: StatusCodes.Status400BadRequest)
                .ProducesProblem(statusCode: StatusCodes.Status404NotFound)
                .ProducesProblem(statusCode: StatusCodes.Status409Conflict);
        roles.MapPost(pattern: ApiRoutes.LibraryJobRoles, handler: AddAsync)
                .WithName(endpointName: AddOperationName);
```

The four typed handlers (68-178) stay per kind and call `LibraryAnswers.AnswerWithItemAsync` or `AnswerWithoutItemAsync`. Do
not check a session, a limit or a header there: `LibraryEndpoints.cs:25-54` gives authorization, `no-store`, 401, 500, the limit
and 429 to every route of the group. A kind adds one line to `MapChanges` (49-53).

Patterns of addresses: `API.Abstractions/ApiRoutes.cs:116-151`, each id with `:guid` and a name of its own.

### Contract types

- Add of a root kind: `AddContactRequestDto.cs:21-27`, with `libraryId` first and optional values `= null`.
- Enum: `API.Abstractions/Library/ContactType.cs:10-39`, `Unknown = 0` and `[JsonStringEnumMemberName]` on each member.
- Mapping of an enum by name, never by a cast: `LibraryResponses.cs:116-129` and `141-156`, and `LibraryMapping.cs:104-117`
  and `124-136`. The level needs all four directions.

### Tests of a kind

**Analog:** `IntegrationTests/Library/ContactTests.cs`. The walks prove the rest, so a class of a new kind needs only: values and
codes at their paths (148), the address that is none (175), the same values keep the version (387), null for an empty text, and
the order of the answer. Do not copy the tests of a deletion, of an older version or of a session per kind.

---

## Code written once per kind in the app (base of the general form, IN-10)

### What each form, question and list says now

| Member of the descriptor | contact | job (stored) | job (new) | role | bullet | profile |
|---|---|---|---|---|---|---|
| Form component | `contact-item.tsx:94-125` | `job-form.tsx:72-100` | `job-form.tsx:192-245` | `role-form.tsx:74-107` | `bullet-form.tsx:35-82` | `profile-part.tsx:84-114` |
| Refs and `inputs` | `contact-item.tsx:99-102` | `job-form.tsx:76-78` | `196-209` | `role-form.tsx:79-83` | `bullet-form.tsx:40-41`, `47` | `89-91` |
| `fields` | `item-values.ts:250` | `321` | `370` | `56` | `414` | `174` |
| `find` in the library | `contact-item.tsx:108` | `job-form.tsx:84` | `215-224` | `role-form.tsx:64-65`, `90` | `bullet-form.tsx:20-24`, `48` | `97` |
| `valuesOf` | `item-values.ts:292-300` | `350-353` | `job-form.tsx:116-117` | `item-values.ts:129-141` | `438-441` | `203-206` |
| `requestOf` | `item-values.ts:309-316` | `361-364` | `406-409` | `164-169` | `449-451`, and `bullet-form.tsx:51` | `214-217` |
| `isSame` | `contact-item.tsx:34-37` | `job-form.tsx:61-64` | `119-120` | `role-form.tsx:61-62`, `item-values.ts:151-156` | `bullet-form.tsx:17-18` | `44-47` |
| `check` | `library-field-checks.ts:146-150` | `95-99` | `107-116` | `64-75` | `166-184` | `83-87` |
| `errorText` | `contact-item.tsx:114` | `job-form.tsx:90` | `235` | `role-form.tsx:96` | `bullet-form.tsx:56` | `103` |
| `savedText` | `contact-item.tsx:46-66`, `112` | `job-form.tsx:52-59`, `88` | `228-233` | `role-form.tsx:52-59`, `94` | `bullet-form.tsx:52` | `55-76`, `101` |
| `savedPlace` | `117` the same place | `91` the same place | `237` the heading of the new job | `97` the heading of a new role | `57` the same place | `104` "Edit" |
| `add` and `edit` | `115-116` | `92`, no add | `139-182` two requests | `98-99` | `58-59` | `105-106` one call for both |
| Title, new or edit | `121` | `96` | `241` | `103` | `63` | `110` |
| Delete question | `contact-item.tsx:71-85` | `job-card.tsx:26-47` | — | `role-item.tsx:25-46` | `bullet-item.tsx:26-40` | none |
| List with its order | `contacts-part.tsx:20-44` | `work-part.tsx:18-37` | — | `job-card.tsx:68-90` | `bullets-list.tsx:25-51` | none |
| One item | `contact-item.tsx:133-154` | `job-card.tsx:52-63` | — | `role-item.tsx:56-70` | `bullet-item.tsx:50-75` | `profile-part.tsx:122-131` |
| Name for a move | `contacts-part.tsx:29` | `work-part.tsx:26` | — | `job-card.tsx:77` | `bullets-list.tsx:34`, place only | none |

Places outside the parts of a kind that know the kinds by name:

| File and lines | What is written by hand | With a table of descriptors |
|---|---|---|
| `lib/open-form.tsx:13-24` | `forms`, an exhaustive `Record` over `LibraryItemKind`; the switch between add and edit of a job at 16-21 (IN-03) | built from the table; the job names its own two forms |
| `lib/library-rows.ts:20-36` | `rowsOf`, every list and its headings | built from `listOf` and `parent` |
| `lib/library-rows.ts:41` | `parentKinds` | `parent` of the descriptor |
| `lib/use-library-focus.ts:7` | `LibraryItemKind` | stays a list |
| `lib/library-texts.ts:22` | `LibraryField`, the fields of all forms | each kind has its own table of error texts |

### The form to start from

`ContactForm`, `lib/contact-item.tsx:94-125`. All but the marked lines is the same in every form of a stored item:

```tsx
export const ContactForm = ({ page, part }: OpenItemProps) => {
  ...
  const inputs = { type: typeRef, label: labelRef, value: valueRef };           // per kind
  const { form, ...fields } = useItemSave({
    page,
    part,
    fields: contactFields,                                                      // per kind, as the next eight
    inputs,
    find: ({ contacts }) => contacts.find(({ id }) => id === part.id),
    valuesOf: contactFormValues,
    isSame: isSameContact,
    requestOf: toContactRequest,
    savedText: (contact) => <ContactText contact={contact} />,
    check: checkContact,
    errorText: fieldErrorText,
    add: (values) => addContact({ data: { libraryId: page.library.libraryId, ...toContactRequest(values) } }),
    edit: (values, { id, version }) => editContact({ contactId: id, data: { version, ...toContactRequest(values) } }),
    savedPlace: () => part,
  });

  return (
    <ItemForm title={t(part.spot === "add" ? "contacts.new" : "contacts.edit")} form={form}>
      <ContactFields inputs={inputs} {...fields} />
    </ItemForm>
  );
};
```

`ItemSaveOptions` (`lib/use-item-save.ts:38-97`) is the type the descriptor is cut from. It must not change its meaning: every
ending of a save is proved on it.

### What a general form has to keep

- **A form becomes another one.** After a save during which the user typed on, `useFormStage` calls
  `openPart.become({ spot: "edit", kind, id })` (`use-item-save.ts:267-273`). The component stays mounted: `OpenForm` keys it by
  `openings` (`open-form.tsx:38`), not by the kind or the spot. So `isNew` is read from `part.spot` at each drawing, and `find`
  from the same `part`. A general form that is keyed by the id, or that is another component for add and for edit, loses typed
  letters. The case "typed on while the save ran" (`item-form-cases.tsx:352-389`) fails then.
- **`part.id` has two meanings.** For a new child it is the id of the parent, else the id of the item
  (`library-page.ts:54-57`). `find` of a child answers nothing for an add (`role-form.tsx:90`, `bullet-form.tsx:48`).
- **The form is drawn by the page.** `PlacedForm` is a portal into `openPart.formHost`, and `FormPlace` stands where the form is
  seen (`form-place.tsx:70-99`). `ItemView` (`item-view.tsx:38-42`) and `AddItem` (`add-item.tsx:42-45`) hold the place. A new
  section draws no form itself: it uses these two, and its form is in the table.
- **Hooks.** The calls are hooks. The descriptor holds one hook that gives the calls, which the form runs at each drawing. That is
  sound because one mounted form never changes its kind.
- **Refs.** `useItemSave` takes the element of each field (`inputs`, `fields[0]` gets focus). The refs must be the same objects at
  every drawing. Two fields can share one: `runs` and `runs.link` (`bullet-form.tsx:47`).
- **A text** needs `settle` (`bullet-form.tsx:54`), `isLinkTyped` in the values and in `requestOf` (51), `isWide` (63) and
  `onEnter={form.onSubmit}` (76), which hold beside other fields too, and `enter` (53) when the text is the first field.
- **The same request is the same text.** `requestOf` decides with `JSON.stringify` whether the stored item says what the form says
  (`use-item-send.ts:87`, `98`, `111`), so the members always come in one order, and a missing optional text has one form.
- **Outside the descriptor:** the new job (two items, two requests, `job-form.tsx:139-182`) and the profile (one item, no id, no
  list). Default: both keep their own form component and stand in the table of `open-form.tsx`.

### List and row to start from

`lib/contacts-part.tsx:20-44` with `lib/contact-item.tsx:133-154` is the flat list. `lib/bullets-list.tsx:25-51` is the list inside
a card: its empty text stands in the list part, and `AddItem` gets the name of the owner:

```tsx
      <AddItem text={t("bullet.add")} page={page} part={addBullet} ownerName={role.title} />
```

`AddItem` takes `ownerName`, a text (`add-item.tsx:25`), not the id of an element. With it the button is compact and outlined, and
the form has no card of its own. The card of a parent: `job-card.tsx:99-108` and `HeadedItem` (`headed-item.tsx:29-46`). The
question that counts what goes with a parent: `job-card.tsx:26-47`.

Where a flat list says its empty text: `LibraryPart` in `library-screen.tsx:69-75`, from `empty` at line 114.

### Field groups, dates, checks and texts

- **Dates:** `role-fields.tsx:26-106`. `YearField` is always `required` (line 55). `DateFields` builds its labels from the name of the
  date, `` t(`field.${month}`) `` at 87 and 95; `issued` and `expires` have other labels, so the labels come from outside. The box:
  165-173. An unticked box brings the typed end back, because the values keep it.
- **`onChange` names the fields whose error lines leave**, `["end"]` for the box (line 168).
- **Checks to export:** `library-field-checks.ts:23-55` (`invalidError`, `checkLength`, `checkOptionalLine`, `checkRequiredLine`,
  `checkDate`, `errorsOf`), `checkWebLink` (121-128, required), and the text check (152-184).
- **Error texts:** `fieldTexts`, one table by field (`library-texts.ts:95-111`), and `keyOf` (142-152), which knows a bullet by
  `texts === fieldTexts.runs`. When each kind has its own table, that comparison is false for every other text: the table of a
  text has to say itself which key the mixed bounds have.
- **Dates in words:** `rangeText(start, end)` needs a start (`date-texts.ts:12`, `35-36`). An end alone and no date are new.

### Calls and mocks

`src/api/library-calls.ts:158-184` are the four calls of a kind: `libraryCall` for add, edit and delete, `sentCall` for the
order, which reads nothing after it. The four functions of a general list wrap them:

```ts
export const useAddContact = libraryCall(() => getAddContactMutationOptions<Error>());
export const useOrderContacts = sentCall(() => getOrderContactsMutationOptions<Error>());
```

Mock of a flat kind: `library-mock-scenarios.ts:285-290` and `360-379`. Of a parent: `387-399`, where the edit keeps the stored
children. Of a child: `299-301` and `408-428`.

### Component tests

A form calls `itemFormCases` once for the add and once for the edit: `contacts-part.test.tsx:74-120`. On the real page use
`formCases` of `library-test-page.tsx:290-292`. The members to give are `ItemFormKind` (`item-form-cases.tsx:74-104`); `kept` is
required. Before the section is on the page, `LibraryTestPage` (`library-test-page.tsx:232-236`) draws it.

---

## Pinned places: every list, count and test a new kind extends

"Breaks" says what happens without the change: **C** does not compile, **T** a test fails, **S** silent (nothing fails, and the
new kind is not covered or not handled). The silent ones need an acceptance criterion of their own.

### Backend, product code (22)

| # | File and lines | What | Breaks |
|---|---|---|---|
| 1 | `Domain/Library/LibraryItemKind.cs:9-18` | 4 members, 5 to 13 come | C |
| 2 | `Domain/Library/ChangeAction.cs:10-58` | 17 members, 50 to 133 come | C |
| 3 | `Domain/Library/LibraryField.cs:7-43` | 13 members, get general names | C |
| 4 | `Application/Library/LibraryFieldPaths.cs:44-60` | `PathOf`, 13 arms; the last arm throws | T, at run time |
| 5 | `DAL/ChangeLog/ChangedItemKind.cs:11-23` | 5 members | T |
| 6 | `DAL/ChangeLog/StateWriters.cs:57-64` | `_writers`, 5 | T |
| 7 | `DAL/Library/LibraryItemMapping.cs:22-26` | discriminator, 4 | T |
| 8 | `DAL/Library/LibraryKindMapping.cs:14-18` | the interfaces of the class, 4 | T |
| 9 | `DAL/Migrations/ResumeDbContextModelSnapshot.cs` | written by the tool | T, `MigrationChainTests.cs:64-71` |
| 10 | `Application.Abstractions/Library/LibraryDto.cs:14-39` | lists of the library | C after use |
| 11 | `Application/Library/LibraryMapping.cs:20-31` | `LibraryOf` | C with 10 |
| 12 | `Application/Library/LibraryMapping.cs:104-136` | pattern for the level, both ways | C |
| 13 | `Application/Library/LibraryRegistration.cs:18-23` | one line per port | T |
| 14 | `API.Abstractions/ApiRoutes.cs:116-151` | addresses, 12 of the four kinds | C |
| 15 | `API.Abstractions/Library/LibraryResponseDto.cs:17-44` | lists of the answer | C after use |
| 16 | `API/Library/LibraryResponses.cs:20-27` | `LibraryOf` | C with 15 |
| 17 | `API/Library/LibraryResponses.cs:116-156` | pattern for the level, both ways | C |
| 18 | `API/Library/LibraryEndpoints.cs:49-53` | one `Map` per kind | S until a test calls the route |
| 19 | `API/Protection/RequestBodyLimitMiddleware.cs:41` | `16 * 1024` | T with the new greatest body |
| 20 | `CompositionRoot/appsettings.json:33` | privacy version | T |
| 21 | `contract/api.json` | the committed document | T |
| 22 | `Domain/Library/UserLibrary.cs:94-196` | adds and edits by kind | C |

### Backend, tests (35)

| # | File and lines (`IntegrationTests/`) | What | Breaks |
|---|---|---|---|
| 1 | `Infrastructure/LibraryFiller.cs:131` | `ItemsOfAFullLibrary = 9` | T |
| 2 | `Infrastructure/LibraryFiller.cs:142-166` | `Fill` | T, by 5 and 6 below |
| 3 | `Infrastructure/LibraryFiller.cs:190-212` | `Filled`; `BulletIds = ids[7..]` at 196 takes every later id | T |
| 4 | `Protection/WrongUserTests.cs:298` | `library_item` count `18`, twice the number of 1. **Not in the research** | T |
| 5 | `Library/ChangeLogTests.cs:250-251` | all of `ChangedItemKind` after the fill | T |
| 6 | `Library/ChangeLogTests.cs:284-286` with `EditOneOfEveryKind`, 422-453 | one edit per kind that changes every column | T |
| 7 | `Library/ChangeLogTests.cs:304-325` | deletions by kind, 4, by hand | S |
| 8 | `Account/AccountStoreTests.cs:669` | `CountedEntities = 15` | T |
| 9 | `Account/AccountStoreTests.cs:836-853` | one count per entity, 15 | S: only 8 is compared |
| 10 | `Persistence/OwnedContextTests.cs:231`, `234`, and `ReadOwnersAsync` | `[1, 1, 7, 2, 1, 2, 2, 1, 8]` by kind, its own rows | S |
| 11 | `Persistence/OwnedContextTests.cs:397` | 8 entries, its own rows | none, unless its rows grow |
| 12 | `Persistence/OwnedSaveTests.cs` | a child of a foreign parent for the new parents | S |
| 13 | `Infrastructure/LibraryCalls.cs:28`, `33`, `91-199`, `216-227` | addresses and bodies | C |
| 14 | `Protection/RouteSamples.cs:33-55` | names of ids, 8 and the library | T |
| 15 | `Protection/RouteSamples.cs:74-88` | `IdsOf` | T |
| 16 | `Protection/RouteSamples.cs:157-260` | rows, 16 of items | T |
| 17 | `Protection/WrongUserTests.cs:428-438` | `_deletions`, 8, a parent before its children | T |
| 18 | `Protection/WrongUserTests.cs:364` | JSON of an empty library | T |
| 19 | `Protection/WrongUserTests.cs:366-373` | JSON of a library with a profile only | T |
| 20 | `Library/LibraryReadTests.cs:33` | JSON of an empty library, as exact text | T |
| 21 | `Library/LibraryReadTests.cs:176-182` | `TurnEveryList` | S |
| 22 | `Library/LibraryReadTests.cs:185-239` | `TurnedLibrary`, exact JSON | T |
| 23 | `Library/LibraryOrderTests.cs:28`, `56`, `83`, `109`, `155`, `190` | 6 theories with 4 lists each | S |
| 24 | `Library/LibraryOrderTests.cs:126`, `213-216`, `245`, `257`, `273-281`, `294`, `320-325` | names and switches by list; the name is address and JSON name at once | T, once 23 grows |
| 25 | `Library/WorkUseCaseTests.cs:370-372`, `390-392` | orders by kind, for the use cases. **Not in the research** | S |
| 26 | `Library/LibraryUseCaseStoreTests.cs:64` | `ChangesOfTheRun = 22` | T, once 27 grows |
| 27 | `Library/LibraryUseCaseStoreTests.cs:88-175` | the calls of every port | S |
| 28 | `Library/LibraryUseCaseTests.cs:205-240` | the library with every kind in its order | S |
| 29 | `Library/LibrarySecretLogTests.cs:224-227` with `337-349`, `392-568`, `577-583` | every changing route has steps | T |
| 30 | `Library/LibrarySecretLogTests.cs:188` | `_openMembers = ["start", "end"]`: `issued` and `expires` are short dates too. **Not in the research** | T, perhaps |
| 31 | `Library/LibrarySecretLogTests.cs:191` | the names of an enum that are no secret: the level needs the same. **Not in the research** | T, perhaps |
| 32 | `Protection/RequestBodyLimitTests.cs:80`, comment 18 | `16384` | T |
| 33 | `Library/BulletTests.cs:408` | `13_500` to `16_384`; holds still | none |
| 34 | `Hosting/HostSettingsTests.cs:338`, `Infrastructure/TestAccounts.cs:40` | privacy version | T |
| 35 | `Protection/WrongUserTests.cs:166-168` | a `Filled` of nine ids made by hand. **Not in the research** | T, once 3 reads bounded ranges |

What moves when the adds and edits of `UserLibrary` become general. Calls by file: `Domain/UserLibraryTests.cs` 26,
`Library/ChangeLogTests.cs` 8, `Infrastructure/LibraryFiller.cs` 5, `Library/LibraryUseCaseTests.cs` 4,
`Persistence/OwnedContextTests.cs` 4, `Library/ProfileAndContactUseCaseTests.cs` 3, `Library/ContactTests.cs` 2,
`Library/LibrarySaveTests.cs` 2, `Library/BulletTests.cs` 1, `Library/LibraryReadTests.cs` 1. `Domain/ItemRuleTests.cs` names
`LibraryField` in 35 lines.

Walks that need no change: `Library/ChangeLogRouteTests.cs`, `Protection/LibraryChangeLimitTests.cs`,
`Persistence/OwnedModelTests.cs` (tables, not kinds), `Infrastructure/StoredLibraryRows.cs`, `ContractTypeTests`.
`InMemoryLibraryStore` finds ports and DTOs by name (`IXService`, `XDto`, one constructor), so the names are part of the pattern.

### App, product code (17)

| # | File and lines | What | Breaks |
|---|---|---|---|
| 1 | `lib/use-library-focus.ts:7` | `LibraryItemKind`, 5 | C |
| 2 | `lib/open-form.tsx:13-24` | `Record` over every kind: with 1 it does not compile until each kind has a form. **Not in the research** | C |
| 3 | `lib/library-rows.ts:20-36` | `rowsOf` | S: a form or a question of a kind without rows closes at once, or counts as gone |
| 4 | `lib/library-rows.ts:41` | `parentKinds` | S: the form of a new child counts as gone |
| 5 | `lib/library-texts.ts:22` | `LibraryField` | C |
| 6 | `lib/library-texts.ts:34-53` | `FieldErrorKey` | C |
| 7 | `lib/library-texts.ts:95-111`, `145` | table by field, and the bullet by identity | C, and S for 145 |
| 8 | `lib/library-screen.tsx:99-131` | the parts of the page | S |
| 9 | `src/api/library-calls.ts:3-22`, `29-37` | imports of the client, types handed on | C |
| 10 | `src/api/index.ts:47-80` | exports, by name | C |
| 11 | `src/shared/i18n/locales/en/library.json`, `es/library.json` | texts; `gone.parent` at en:146, `format.hint` at en:95, `bulletTooMixed` at en:163 name a bullet, a job or a role | T |
| 12 | `src/shared/i18n/locales/{en,es}/legal.json` | the policy | T |
| 13 | `src/shared/legal/document-versions.ts:9` | privacy version | T |
| 14 | `tsconfig.app.json:32-33` | helpers of tests left out of the app | T |
| 15 | `tsconfig.test.json:11-12` | the same helpers taken in | T |
| 16 | `vitest.config.ts:54-55` | the same helpers left out of the coverage. **Not in the research** | S |
| 17 | `lib/answer-in-sight.ts`, `useAnswerInSight`, with `lib/item-form.tsx:103`, `lib/delete-question.tsx:79`, `lib/move-problem.tsx:35` | an answer comes into the window wherever focus is; the section links give the user a way to leave while a request runs. **Not in the research** | S |

### App, tests and mocks (36)

| # | File and lines | What | Breaks |
|---|---|---|---|
| 1 | `src/shared/i18n/locales.test.ts:110`, `333` | the list of keys and `toHaveLength(131)` | T |
| 2 | `src/shared/i18n/locales.test.ts:101`, `318` | `legalKeys`, 24, when the policy gets a key | T |
| 3 | `src/api/generated-mocks.test.ts:21-37` | one schema per mock of a body, 15 | T |
| 4 | `src/api/library-mock-scenarios.ts:53-70` | `LibraryOperationName`, 17 | C |
| 5 | `src/api/library-mock-scenarios.ts:104-109`, `120-161` | the two typed libraries | C with the new lists |
| 6 | `src/api/library-mock-scenarios.ts:173-191` | `defaultCallAnswers`, 17 | C with 4 |
| 7 | `src/api/library-mock-scenarios.ts:353-448` | `acceptedCalls`, 17 | C with 4 |
| 8 | `src/api/library-mock-scenarios.ts:458-462` | `rowsNow`: a kind that is missing is never answered `ItemChanged` | S |
| 9 | `src/api/library-mock-scenarios.ts:579-598` | handlers, the order of a list before its item | S: an unhandled request |
| 10 | `lib/library-test-page.tsx:109-114` | `withJobs`, a whole typed library. **Not in the research** | C with the new lists |
| 11 | `src/app/session-at-opening.test.tsx`, `libraryOfLin` by its name | a whole typed library. **Not in the research** | C with the new lists |
| 12 | `src/api/library-mock-scenarios.test.ts:72-74` | "has an item of every kind" | S |
| 13 | `src/api/library-calls.test.tsx:107`, `223`, `247`, `268` | the calls, one test per kind | S |
| 14 | `lib/library-rows.test.ts:35-72` | nearest heading, a row per kind | S |
| 15 | `lib/library-texts.test.ts:37-51` | all fields of all forms | S |
| 16 | `lib/library-screen.test.tsx:34-38`, `66-75` | headings in order, empty texts | T |
| 17 | `lib/library-screen.test.tsx:82` | one empty text left in a filled library | T, when the filled library lacks a kind |
| 18 | `lib/library-screen.test.tsx:100-115` | gaps `[8, 32, 16, 16, 24, 16, 48]`; the links stand between the sentence and "Profile" | T |
| 19 | `lib/library-test-page.tsx:268-269` | jobs by `[role='group'] h3` and roles by `h4`: a skill group, an own section and an own item match too | T, when the library has one |
| 20 | `lib/contacts-part.test.tsx:60`, `67`; `lib/delete-question.test.tsx:58`; `lib/item-actions.test.tsx:30` | contacts by `li:not([role='group'] li)`: section links in a list and every flat section match too | T |
| 21 | `lib/item-form-cases.tsx:106-111` | `goneTexts` | T with the changed text |
| 22 | `lib/use-item-save.test.tsx:45`, `lib/role-form.test.tsx:22`, `lib/bullet-form.test.tsx:13`, `e2e/library-two-tabs.spec.ts:26` | the same sentence, 4 more times | T |
| 23 | `lib/library-texts.test.ts:26` | the sentence of `bulletTooMixed` | T, if it changes |
| 24 | `src/features/legal/legal-screens.test.tsx:49-70`, `75` | facts of the policy and its version | T |
| 25 | `src/api/account-calls.test.ts:117`, `169`; `src/api/http-client.test.ts:21`; `e2e/sign-up.spec.ts:57` | privacy version | T |
| 26 | `e2e/library.ts:21-48` | texts of the specs | C after use |
| 27 | `e2e/library.ts:395-408`, `420-456` | `LibraryContent` and the filling by kind | C after use |
| 28 | `e2e/library-keyboard.spec.ts:182`, `231`, `285`, `329`, `381-397`, `446` | every stop of the Tab key, in order: each new add button and each section link is one | T |
| 29 | `e2e/library-keyboard.spec.ts:411-419`, `468-479` | the fields of each form, stored and new | S |
| 30 | `e2e/library-isolation.spec.ts:57-61`, `64` | empty texts by part, and `listitem` count 0 in the whole page: section links in a list break it | S, and T |
| 31 | `e2e/library-narrow.spec.ts:47-78` | the library with the longest texts | S |
| 32 | `lib/library-load.test.tsx:65-66`, `132`, `179`, `191`, `235`, `243`, `249` | three headings of the loaded page, by name and by number. **Not in the research** | T |
| 33 | `lib/library-screen.test.tsx:61-62`, `77-83` | every paragraph outside a group: the lines of a flat item are paragraphs in a list item. **Not in the research** | T, when the filled library shows an item of a flat kind |
| 34 | `lib/role-fields.test.tsx:11`, `59-60` | `fieldErrorText` of `useLibraryTexts()`, which goes when the table is cut by kind. **Not in the research** | C |
| 35 | `e2e/keyboard.spec.ts:299` | the headings of level 2 of the library page, two by name. **Not in the research** | T |
| 36 | `lib/contacts-part.test.tsx:405`, `466`, `593`; `lib/item-actions.test.tsx:32-37` | every move button of the whole page. **Not in the research** | T, when the filled library shows a second list with two items |

Privacy version, all places: 9 in 8 files of code (backend product 1, backend tests 2, app product 1, app tests 4, spec 1),
and one line of a document. `src/app/user-data-rule.test.tsx:46` and the header tests ask for a role or look inside the header, so
they hold.

### Facts for the order of the plans

- Numbers 5, 10 and 11 of the app tests break in **one** commit with the new lists of the answer. The plan that changes the
  contract owns all three files. The research names only the first.
- Number 2 of the app code breaks with the new kinds of number 1. Default: the plan of the page foundation adds a kind to
  `LibraryItemKind` only together with its entry in the table, or makes the table accept a kind without a form until its plan.
- Numbers 18, 20, 28 and 30 of the app tests break with the **section links**, before any new section exists.
- Numbers 16, 32 and 35 break with the **nine sections**, numbers 33 and 36 with the first items of a new kind that the page of the filled library shows.
- Backend tests 7, 9, 21, 23, 25, 27 and 28 stay green without a change. They are the ones a plan can forget.

---

## Shared Patterns

### Owner, version, limit, record of a change
**Source:** `DAL/Library/LibraryStore.cs:161-191`, `API/Library/LibraryEndpoints.cs:25-54`. **Apply to:** nothing new is written;
every kind goes through `LibraryChangeRunner` and the group of routes.

### Refusals
**Source:** `Application/Library/LibraryChangeRunner.cs:200-214`, `API/Library/LibraryAnswers.cs`. **Apply to:** all services and
endpoints. No new outcome and no new code.

### Refusals in the app
**Source:** `lib/use-item-send.ts:106-123`. **Apply to:** all forms. `goneKeyOf` (28-33) chooses the text from the spot and the id, so it
needs no kind: with one general sentence it stays as it is.

### One open thing
**Source:** `lib/use-open-part.ts:118-124`. **Apply to:** every button of the page, the section links apart. A link only moves view and
focus; it must not go through `press`, which closes the open form.

### The guard against leaving
**Source:** `lib/use-leaving-guard.ts:20-23`, `shouldBlockFn: () => isSignedIn() && openPart.hold()`. It asks at each move, also
at one that changes only the part after `#`. It has to compare the paths first.

### Ids of places
**Source:** `lib/use-library-focus.ts:101-105`. The id of a heading starts with `useId()`, so it is not stable and no address can use it. The
section gets a fixed id of its own in `LibraryPart`; the heading keeps its place for focus.

### Copied code in the app
`.jscpd.json` fails at 6 equal lines and 20 tokens in `src`, tests too. Import blocks count.

---

## Where the research and the code differ

| Research | Code now |
|---|---|
| `movesOf` builds the new order while drawing | Done already: the ids are built on the press, `lib/use-item-order.ts:93-106` |
| `MoveProblem` makes its texts before it knows there is a problem | Done already: `ProblemAlert`, `lib/move-problem.tsx:26-42`, `54-60` |
| The generated schema accepts `"Unknown"` for an enum | It does not: `src/api/generated/model/contact-type.zod.ts` lists the six names only. The level can use `LanguageLevel.options` as `contactKinds` does (`lib/item-values.ts:229`) |
| The library texts have 130 keys | 131 (`locales.test.ts:333`); CONTEXT has the right number |
| `ContactForm` and the form of each kind are drawn by their item | Drawn by `OpenForm` through a portal; the item holds only the place |
| The privacy version stands in eight places | 9 in code, in 8 files |
| Two fixtures stop compiling with the new lists | Four, in three files |

Where no proof exists by reading: whether the log test needs `issued` and `expires` among its open members depends on the values the
steps send. Long invented texts avoid it for names; for a date the plan adds the two members.

---

## No Analog Found

| File | Role | Data flow | Reason |
|---|---|---|---|
| `Domain/Library/{ItemValues,RootValues,ChildValues}.cs` | model base | transform | No values have a base class today. Use "Pattern 1" of the research, which was compiled in a trial |
| `lib/section-links.tsx` | component | event-driven | The app has no link to a place of a page. Use the UI contract, "The links to the sections", and pitfalls 7 and 8 of the research. `TextLink` of `@/shared/ui` gives the look only |
| `e2e/library-section-links.spec.ts` | test | event-driven | Follows from the last row; `e2e/library-keyboard.spec.ts` shows how focus is checked |
| The guard test with 2,000 items (in a test file of the page) | test | batch | No component test measures a time. The backend fills 2,000 items in `ContactTests.cs:292-312` |

Partial only: `DAL/Migrations/*_LibrarySections.cs`, because no migration of the chain has an `AddColumn` in it; and `KindRoutes.cs`,
because no helper maps routes for more than one class.

## Metadata

**Analog search scope:** `src/backend/resume-constructor-core` (Domain, DAL, Application, API, both Abstractions, tests),
`src/frontend/user-app/src`, `e2e`, and the settings files of the app
**Not read whole:** `UserLibraryTests.cs`, `LibrarySaveTests.cs`, `RoleTests.cs`, `JobTests.cs`, the specs of the browser tests; they
were searched for lists, counts and names of kinds
**Pattern extraction date:** 2027-01-01
