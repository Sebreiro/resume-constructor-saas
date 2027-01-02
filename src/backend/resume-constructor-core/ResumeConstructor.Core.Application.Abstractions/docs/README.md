# ResumeConstructor.Core.Application.Abstractions

## Responsibility

The ports of the application layer: the interfaces of the use cases, with the DTOs and the enums they take and
return. It is what the HTTP layer depends on to reach a use case. A port sits in the folder of its feature.

| Folder | What it holds |
|--------|---------------|
| `ServiceStatus/` | The port `IServiceStatusService` and its enum `ServiceState` |
| `Account/` | The nine ports of the account use cases, each with its result DTOs and the enums of its outcomes, and the types of a broken field rule that they share |
| `Library/` | The fourteen ports of the library use cases, the DTOs of what a library holds, the DTOs of the values a user typed, the enums of the type of a contact (`ContactType`) and of the level of a spoken language (`LanguageLevel`), and the result with its outcomes |
| `Resumes/` | The port `IResumeService` of the resumes of an account, the DTOs of a resume and of the list of resumes, the place in an order of the sections (`SectionPlaceDto`) and the enum of the seven fixed sections (`FixedSection`) |

The ports of `Account/`:

| Port | Use cases | Result |
|------|-----------|--------|
| `ISignUpService` | `SignUpAsync` takes a `SignUpCommandDto` and makes an account | `SignUpResultDto` with `SignUpOutcome`: `Accepted`, `Invalid`, `DocumentsChanged` |
| `IEmailVerificationService` | `VerifyAsync` verifies an address with the id and the token of a verification link; `ResendAsync` takes the request for the verification e-mail again | `EmailVerificationResultDto` with `EmailVerificationOutcome`: `Done`, `Invalid`, `LinkInvalid` |
| `ISignInService` | `SignInAsync` checks an address and a password | `SignInResultDto` with `SignInOutcome`: `SignedIn`, `Invalid`, `InvalidCredentials`, `EmailNotVerified` |
| `ISessionService` | `GetAsync` tells what a session shows of its account, as a `SessionAccountDto`; `SetLanguageAsync` changes the language of the account; `IsStampCurrentAsync` tells whether the security stamp of a session is still the stamp of its account | `SetLanguageResultDto` with `SetLanguageOutcome`: `Changed`, `Invalid`, `AccountMissing` |
| `IPasswordResetService` | `RequestAsync` takes the request for the e-mail with a reset link; `ResetAsync` sets a new password with the id and the token of that link | `PasswordResetResultDto` with `PasswordResetOutcome`: `Done`, `Invalid`, `LinkInvalid` |
| `IGoogleSignInService` | `StartAsync` starts a trip to Google and gives the address the browser goes to, with the values the caller keeps until the callback; `CompleteAsync` takes a `GoogleCompletionDto`, the code of the callback with those values, and applies the [linking rule](../../../docs/code-architecture.md#the-linking-rule) | `GoogleStartResultDto` with `GoogleStartOutcome`: `Started`, `ProviderUnavailable`; and `GoogleCallbackResultDto` with `GoogleCallbackOutcome`: `SignedIn`, `SignUpPending`, `EmailNotVerified`, `AccountExists`, `Failed` |
| `IGoogleSignUpService` | `SignUpAsync` takes a `GoogleSignUpCommandDto`, the pending sign-up with the acceptance of the two documents, and makes an account that is linked to the Google account | `GoogleSignUpResultDto` with `GoogleSignUpOutcome`: `Created`, `Invalid`, `DocumentsChanged`, `Expired` |
| `IGoogleConnectService` | `CheckAsync` tells whether a signed-in account may start a connect; `ConnectAsync` links the Google account of the callback to it | `GoogleConnectOutcome`, alone from `CheckAsync` and in a `GoogleConnectResultDto` from `ConnectAsync`: `Allowed`, `Connected`, `AlreadyConnected`, `GoogleInUse`, `AccountMissing`, `Failed`, `SessionOutdated` |
| `ISignInMethodsService` | `GetAsync` tells which ways to sign in an account has; `SetPasswordAsync` adds a password, `RemovePasswordAsync` removes it and `DisconnectGoogleAsync` removes the Google link | `SignInMethodsResultDto`, or nothing for an account that is gone; and `WayInChangeResultDto` with `WayInChangeOutcome`: `Done`, `Invalid`, `AccountMissing`, `LastWayIn`, `PasswordAlreadySet`, `NothingToRemove`, `SessionOutdated` |

A result that is `Invalid` carries the broken rules as a list of `FieldErrorDto`: the field (`AccountField`), the
rule (`FieldErrorKind`) and, for a length rule, its limit. It holds no sentence and never the value of the
field. `SignInResultDto` also carries the id and the security stamp of the account for `SignedIn`. A locked
account ends as `InvalidCredentials`, like an address without an account and a wrong password, so no outcome
tells that an account is locked.

A Google sign-in that ends as `SignedIn` and a Google sign-up that ends as `Created` carry the id and the
security stamp too, for the session the HTTP layer makes. A change that stored something, a connect or a
`WayInChangeOutcome.Done`, carries the new security stamp, with which the HTTP layer issues the session cookie
again. `SessionOutdated` says that the stamp of the session is no longer the one of the account, so nothing was
changed.

The ports of `Library/`. Each use case takes the id of the account first. "Library id" says that it also takes the
id of the library the form was opened for:

| Port | Use cases | Item of the result |
|------|-----------|--------------------|
| `ILibraryService` | `ReadAsync` reads the whole library; `SaveProfileAsync` (library id) makes or changes the profile | `LibraryDto` with the profile and a list of each kind; `ProfileDto` |
| `IContactService` | `AddAsync` (library id), `EditAsync`, `DeleteAsync`, `ReorderAsync` | `ContactDto` |
| `IJobService` | `AddAsync` (library id) makes a job with its first role; `EditAsync`, `DeleteAsync`, `ReorderAsync` | `JobDto` with its roles and their bullets |
| `IRoleService` | `AddAsync` under a job, `EditAsync`, `DeleteAsync`, `ReorderAsync` under a job | `RoleDto` with its bullets |
| `IBulletService` | `AddAsync` under a role, `EditAsync`, `DeleteAsync`, `ReorderAsync` under a role | `BulletDto` |
| `ISummaryService` | `AddAsync` (library id), `EditAsync`, `DeleteAsync`, `ReorderAsync` | `SummaryDto` |
| `IEducationService` | `AddAsync` (library id), `EditAsync`, `DeleteAsync`, `ReorderAsync` | `EducationDto` |
| `ISpokenLanguageService` | `AddAsync` (library id), `EditAsync`, `DeleteAsync`, `ReorderAsync` | `SpokenLanguageDto` |
| `IProjectService` | `AddAsync` (library id), `EditAsync`, `DeleteAsync`, `ReorderAsync` | `ProjectDto` |
| `ICertificationService` | `AddAsync` (library id), `EditAsync`, `DeleteAsync`, `ReorderAsync` | `CertificationDto` |
| `ISkillGroupService` | `AddAsync` (library id), `EditAsync`, `DeleteAsync`, `ReorderAsync` | `SkillGroupDto` with its skills |
| `ISkillService` | `AddAsync` under a skill group, `EditAsync`, `DeleteAsync`, `ReorderAsync` under a skill group | `SkillDto` |
| `ICustomSectionService` | `AddAsync` (library id), `EditAsync`, `DeleteAsync`, `ReorderAsync` | `CustomSectionDto` with its items |
| `ICustomItemService` | `AddAsync` under a custom section, `EditAsync`, `DeleteAsync`, `ReorderAsync` under a custom section | `CustomItemDto` |

`LibraryDto` holds the lists `Contacts`, `Jobs`, `Summaries`, `Education`, `SkillGroups`, `SpokenLanguages`,
`Projects`, `Certifications` and `CustomSections`, each in the order the user gave it. A list without items is an empty
one, also the skills of a skill group and the items of a custom section.

The values of an add and of an edit are a `…ValuesDto` of the kind. A kind with one value takes the value
itself: a bullet the list of its runs, a skill group and a skill a name, and a custom section a title. A value
that is missing is nothing there, also the level of a spoken language, and the use case refuses the ones the
kind needs. In an answer a text, a date, a link or a label that the item has not is nothing. The DTO of every
item carries `CreatedAt`, the moment the item was made, which no edit changes.

Every one answers a `LibraryResultDto<T>`. It holds an item only when a read, an addition or an edit is `Done`; a
deletion and an order hold none. `LibraryOutcome` says how the use case ended:

| Outcome | Meaning |
|---------|---------|
| `Done` | The library is as the caller asked for, also when it was so before |
| `AccountGone` | No account has the id |
| `Invalid` | A value breaks a rule; nothing was looked up |
| `NotFound` | The account has no such item or parent, or the named library is another one |
| `ItemChanged` | The item or the profile has another version than the one the user saw |
| `OrderChanged` | The new order leaves out an item of the list |
| `LastRole` | The role is the only one of its job |
| `ListFull`, `LibraryFull` | The list, or the whole library, takes no more items |

An `Invalid` result carries a `LibraryFieldErrorDto` for each broken rule: the path of the field in the request,
such as `value`, `role.start` or `runs.link`, the `FieldErrorKind` it shares with `Account/`, and the limit of a
length rule. It never holds the value of the field.

The port of `Resumes/` is `IResumeService`. Each use case takes the id of the account first, and the ones that name a
resume take its id next:

| Use case | What it does | Item of the result |
|----------|--------------|--------------------|
| `ListAsync` | Reads the resumes of the account, the newest first | `ResumeListDto` with the id of the library |
| `ReadAsync` | Reads one resume | `ResumeDto` |
| `CreateAsync` | Makes a resume from a name; it takes the id of the library the form was opened for | `ResumeDto` |
| `RenameAsync` | Gives it another name; it takes the version the user saw | `ResumeDto` |
| `DeleteAsync` | Deletes it; it takes the version the user saw | none |
| `ShowItemsAsync` | Puts items of the library in, or leaves them out | `ResumeDto` |
| `OrderItemsAsync` | Puts one list of the library into another order, for this resume only | `ResumeDto` |
| `OrderSectionsAsync` | Puts all sections into another order | `ResumeDto` |

A `ResumeDto` is the whole resume as it is stored: its name, its version, its revision, and a row for each item and
each fixed section it says something about. What the resume shows in the end is not worked out, so an item that is
put in under one that is not is answered as it was sent. `IsShown` and `Position` are nothing when nobody decided them.

The results are the ones of the library: a `LibraryResultDto<T>` with a `LibraryOutcome`, which speaks here of a
change of user data. The outcomes of a resume are `Done`, `AccountGone`, `Invalid`, `NotFound`, `ItemChanged` (the
resume has another version), `OrderChanged` (the order does not name one whole list, or not every section) and
`ListFull` (the account has 200 resumes). The paths of an `Invalid` result are `name`, `itemIds` and `sections`.

The bounds are 200 resumes of an account, 500 items in one tick, 200 items in one order and 207 places in one order of
the sections.

## Allowed dependencies

None. The project references no other project and no package.

## Rules

- It holds no behaviour: only interfaces, DTOs, enums and constants.
- Its types name nothing of HTTP and nothing of the database. A port says what a use case answers, not how the
  answer is carried or stored.
- An enum here never reaches a client: the HTTP layer maps it to an enum of `API.Abstractions`, as the service
  status endpoint maps `ServiceState` to `ServiceReadiness`, and as the account endpoints map an outcome to a
  status with a `ProblemCode` and a `FieldErrorKind` to a `FieldErrorCode`.
- A port of the account makes no session and ends none, and none signs anybody in. It answers what happened;
  the HTTP layer sets or deletes the session cookie.
- A port takes the account id and the token of a link as the texts that came with the request. A text that is
  no id is a wrong link like any other, so the answer does not tell what was wrong with a link.
- A result tells nothing that the answer of its route must not tell: the request for an e-mail ends the same
  way for an address with an account and for one without.
- It never references `API.Abstractions`, an implementation project or an EF Core package. `PackageReferenceTests`
  fails on an EF Core package in its project file.
- Every rule in [code style](../../../docs/code-style.md) and
  [code architecture](../../../docs/code-architecture.md) applies.
