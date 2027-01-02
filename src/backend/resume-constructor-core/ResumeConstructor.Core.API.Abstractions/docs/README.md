# ResumeConstructor.Core.API.Abstractions

## Responsibility

The HTTP contract of the service: the request and response DTOs, their enums, the route constants in `ApiRoutes`,
the request header constants in `ApiHeaders` and the result codes of the Google callback in `GoogleResultCodes`.
It is what a client of the API depends on, and the source the frontend's generated client follows.

| Route constant | Route | Contract types |
|----------------|-------|----------------|
| `ApiRoutes.Health` | `GET /health` | `HealthResponseDto`, `HealthCheckEntryResponseDto` and the enum `HealthCheckStatus`, in `Health/` |
| `ApiRoutes.ServiceStatus` | `GET /api/service-status` | `ServiceStatusResponseDto` and the enum `ServiceReadiness`, in `ServiceStatus/` |

The folder `Account/` holds the types of the seventeen account routes: one request DTO for each route that takes
a body, and one response DTO, with its enum where it has one, for each route whose answer has a body. The
operation name is the name of the route in the published contract and in the generated client. The published
contract holds sixteen of them: the callback is left out, because the identity provider sends the browser to it
and the app never calls it.

| Route constant | Route | Operation | Contract types |
|----------------|-------|-----------|----------------|
| `ApiRoutes.AccountSignUp` | `POST /api/account/sign-up` | `signUp` | `SignUpRequestDto` |
| `ApiRoutes.AccountVerifyEmail` | `POST /api/account/verify-email` | `verifyEmail` | `VerifyEmailRequestDto` |
| `ApiRoutes.AccountResendVerification` | `POST /api/account/resend-verification` | `resendVerification` | `ResendVerificationRequestDto` |
| `ApiRoutes.AccountSignIn` | `POST /api/account/sign-in` | `signIn` | `SignInRequestDto` |
| `ApiRoutes.AccountSignOut` | `POST /api/account/sign-out` | `signOut` | None: no body in the request or the answer |
| `ApiRoutes.AccountSession` | `GET /api/account/session` | `getSession` | `SessionResponseDto` and the enum `SessionState` |
| `ApiRoutes.AccountForgotPassword` | `POST /api/account/forgot-password` | `forgotPassword` | `ForgotPasswordRequestDto` |
| `ApiRoutes.AccountResetPassword` | `POST /api/account/reset-password` | `resetPassword` | `ResetPasswordRequestDto` |
| `ApiRoutes.AccountLanguage` | `PUT /api/account/language` | `setLanguage` | `SetLanguageRequestDto` |
| `ApiRoutes.AccountGoogleStart` | `POST /api/account/google/start` | `googleStart` | `GoogleStartRequestDto` with the enum `GooglePurpose`, and `GoogleStartResponseDto` |
| `ApiRoutes.AccountGoogleCallback` | `GET /api/account/google/callback` | None: not in the published contract | None: the answer is a redirect with a code of `GoogleResultCodes` |
| `ApiRoutes.AccountGooglePendingSignUp` | `GET /api/account/google/pending-sign-up` | `getGooglePendingSignUp` | `GooglePendingSignUpResponseDto` and the enum `GooglePendingSignUpState` |
| `ApiRoutes.AccountGoogleSignUp` | `POST /api/account/google/sign-up` | `googleSignUp` | `GoogleSignUpRequestDto` |
| `ApiRoutes.AccountGoogleUnlink` | `POST /api/account/google/unlink` | `googleUnlink` | None: no body in the request or the answer |
| `ApiRoutes.AccountSignInMethods` | `GET /api/account/sign-in-methods` | `getSignInMethods` | `SignInMethodsResponseDto` |
| `ApiRoutes.AccountSetPassword` | `POST /api/account/set-password` | `setPassword` | `SetPasswordRequestDto` |
| `ApiRoutes.AccountRemovePassword` | `POST /api/account/remove-password` | `removePassword` | None: no body in the request or the answer |

Four account routes answer `200` with a body when they succeed: `getSession`, `googleStart`,
`getGooglePendingSignUp` and `getSignInMethods`. The callback answers `302`. Every other account route answers
`204` with no body, so the contract has no response DTO for it.
[Account routes](../../ResumeConstructor.Core.API/docs/README.md#account-routes) in the API project's document
states what each route answers.

`GooglePurpose` says what a trip to Google is for: `SignIn`, which needs no session, or `Connect`, which links a
Google account to the account of the session.

The folder `Library/` holds the types of the library routes:

| Route constant | Route | Operation | Contract types |
|----------------|-------|-----------|----------------|
| `ApiRoutes.Library` | `GET /api/library` | `getLibrary` | `LibraryResponseDto` with `ProfileResponseDto`, `ContactResponseDto` and the enum `ContactType`, `JobResponseDto`, `RoleResponseDto`, `BulletResponseDto` and `TextRunResponseDto`, and the response DTO of each further section |
| `ApiRoutes.LibraryProfile` | `PUT /api/library/profile` | `saveProfile` | `SaveProfileRequestDto` and `ProfileResponseDto` |
| `ApiRoutes.LibraryContacts` | `POST /api/library/contacts` | `addContact` | `AddContactRequestDto` and `ContactResponseDto` |
| `ApiRoutes.LibraryContact` | `PUT /api/library/contacts/{contactId}` | `editContact` | `EditContactRequestDto` and `ContactResponseDto` |
| `ApiRoutes.LibraryContact` | `DELETE /api/library/contacts/{contactId}` | `deleteContact` | The query value `version`; no body |
| `ApiRoutes.LibraryContactsOrder` | `PUT /api/library/contacts/order` | `orderContacts` | `OrderRequestDto` |
| `ApiRoutes.LibraryJobs` | `POST /api/library/jobs` | `addJob` | `AddJobRequestDto` with `RoleRequestDto`, and `JobResponseDto` |
| `ApiRoutes.LibraryJob` | `PUT /api/library/jobs/{jobId}` | `editJob` | `EditJobRequestDto` and `JobResponseDto` |
| `ApiRoutes.LibraryJob` | `DELETE /api/library/jobs/{jobId}` | `deleteJob` | The query value `version`; no body |
| `ApiRoutes.LibraryJobsOrder` | `PUT /api/library/jobs/order` | `orderJobs` | `OrderRequestDto` |
| `ApiRoutes.LibraryJobRoles` | `POST /api/library/jobs/{jobId}/roles` | `addRole` | `RoleRequestDto` and `RoleResponseDto` |
| `ApiRoutes.LibraryRole` | `PUT /api/library/roles/{roleId}` | `editRole` | `EditRoleRequestDto` and `RoleResponseDto` |
| `ApiRoutes.LibraryRole` | `DELETE /api/library/roles/{roleId}` | `deleteRole` | The query value `version`; no body |
| `ApiRoutes.LibraryJobRolesOrder` | `PUT /api/library/jobs/{jobId}/roles/order` | `orderRoles` | `OrderRequestDto` |
| `ApiRoutes.LibraryRoleBullets` | `POST /api/library/roles/{roleId}/bullets` | `addBullet` | `AddBulletRequestDto` with `TextRunRequestDto`, and `BulletResponseDto` |
| `ApiRoutes.LibraryBullet` | `PUT /api/library/bullets/{bulletId}` | `editBullet` | `EditBulletRequestDto` with `TextRunRequestDto`, and `BulletResponseDto` |
| `ApiRoutes.LibraryBullet` | `DELETE /api/library/bullets/{bulletId}` | `deleteBullet` | The query value `version`; no body |
| `ApiRoutes.LibraryRoleBulletsOrder` | `PUT /api/library/roles/{roleId}/bullets/order` | `orderBullets` | `OrderRequestDto` |
| `ApiRoutes.LibrarySummaries` | `POST /api/library/summaries` | `addSummary` | `AddSummaryRequestDto` with `TextRunRequestDto`, and `SummaryResponseDto` |
| `ApiRoutes.LibrarySummary` | `PUT /api/library/summaries/{summaryId}` | `editSummary` | `EditSummaryRequestDto` with `TextRunRequestDto`, and `SummaryResponseDto` |
| `ApiRoutes.LibrarySummary` | `DELETE /api/library/summaries/{summaryId}` | `deleteSummary` | The query value `version`; no body |
| `ApiRoutes.LibrarySummariesOrder` | `PUT /api/library/summaries/order` | `orderSummaries` | `OrderRequestDto` |
| `ApiRoutes.LibraryEducation` | `POST /api/library/education` | `addEducation` | `AddEducationRequestDto` with `TextRunRequestDto`, and `EducationResponseDto` |
| `ApiRoutes.LibraryEducationEntry` | `PUT /api/library/education/{educationId}` | `editEducation` | `EditEducationRequestDto` with `TextRunRequestDto`, and `EducationResponseDto` |
| `ApiRoutes.LibraryEducationEntry` | `DELETE /api/library/education/{educationId}` | `deleteEducation` | The query value `version`; no body |
| `ApiRoutes.LibraryEducationOrder` | `PUT /api/library/education/order` | `orderEducation` | `OrderRequestDto` |
| `ApiRoutes.LibrarySpokenLanguages` | `POST /api/library/spoken-languages` | `addSpokenLanguage` | `AddSpokenLanguageRequestDto` with the enum `LanguageLevel`, and `SpokenLanguageResponseDto` |
| `ApiRoutes.LibrarySpokenLanguage` | `PUT /api/library/spoken-languages/{spokenLanguageId}` | `editSpokenLanguage` | `EditSpokenLanguageRequestDto` with the enum `LanguageLevel`, and `SpokenLanguageResponseDto` |
| `ApiRoutes.LibrarySpokenLanguage` | `DELETE /api/library/spoken-languages/{spokenLanguageId}` | `deleteSpokenLanguage` | The query value `version`; no body |
| `ApiRoutes.LibrarySpokenLanguagesOrder` | `PUT /api/library/spoken-languages/order` | `orderSpokenLanguages` | `OrderRequestDto` |
| `ApiRoutes.LibraryProjects` | `POST /api/library/projects` | `addProject` | `AddProjectRequestDto` with `TextRunRequestDto`, and `ProjectResponseDto` |
| `ApiRoutes.LibraryProject` | `PUT /api/library/projects/{projectId}` | `editProject` | `EditProjectRequestDto` with `TextRunRequestDto`, and `ProjectResponseDto` |
| `ApiRoutes.LibraryProject` | `DELETE /api/library/projects/{projectId}` | `deleteProject` | The query value `version`; no body |
| `ApiRoutes.LibraryProjectsOrder` | `PUT /api/library/projects/order` | `orderProjects` | `OrderRequestDto` |
| `ApiRoutes.LibraryCertifications` | `POST /api/library/certifications` | `addCertification` | `AddCertificationRequestDto` and `CertificationResponseDto` |
| `ApiRoutes.LibraryCertification` | `PUT /api/library/certifications/{certificationId}` | `editCertification` | `EditCertificationRequestDto` and `CertificationResponseDto` |
| `ApiRoutes.LibraryCertification` | `DELETE /api/library/certifications/{certificationId}` | `deleteCertification` | The query value `version`; no body |
| `ApiRoutes.LibraryCertificationsOrder` | `PUT /api/library/certifications/order` | `orderCertifications` | `OrderRequestDto` |
| `ApiRoutes.LibrarySkillGroups` | `POST /api/library/skill-groups` | `addSkillGroup` | `AddSkillGroupRequestDto`, and `SkillGroupResponseDto` with its `SkillResponseDto` |
| `ApiRoutes.LibrarySkillGroup` | `PUT /api/library/skill-groups/{skillGroupId}` | `editSkillGroup` | `EditSkillGroupRequestDto` and `SkillGroupResponseDto` |
| `ApiRoutes.LibrarySkillGroup` | `DELETE /api/library/skill-groups/{skillGroupId}` | `deleteSkillGroup` | The query value `version`; no body |
| `ApiRoutes.LibrarySkillGroupsOrder` | `PUT /api/library/skill-groups/order` | `orderSkillGroups` | `OrderRequestDto` |
| `ApiRoutes.LibrarySkillGroupSkills` | `POST /api/library/skill-groups/{skillGroupId}/skills` | `addSkill` | `AddSkillRequestDto` and `SkillResponseDto` |
| `ApiRoutes.LibrarySkill` | `PUT /api/library/skills/{skillId}` | `editSkill` | `EditSkillRequestDto` and `SkillResponseDto` |
| `ApiRoutes.LibrarySkill` | `DELETE /api/library/skills/{skillId}` | `deleteSkill` | The query value `version`; no body |
| `ApiRoutes.LibrarySkillGroupSkillsOrder` | `PUT /api/library/skill-groups/{skillGroupId}/skills/order` | `orderSkills` | `OrderRequestDto` |
| `ApiRoutes.LibraryCustomSections` | `POST /api/library/custom-sections` | `addCustomSection` | `AddCustomSectionRequestDto`, and `CustomSectionResponseDto` with its `CustomItemResponseDto` |
| `ApiRoutes.LibraryCustomSection` | `PUT /api/library/custom-sections/{customSectionId}` | `editCustomSection` | `EditCustomSectionRequestDto` and `CustomSectionResponseDto` |
| `ApiRoutes.LibraryCustomSection` | `DELETE /api/library/custom-sections/{customSectionId}` | `deleteCustomSection` | The query value `version`; no body |
| `ApiRoutes.LibraryCustomSectionsOrder` | `PUT /api/library/custom-sections/order` | `orderCustomSections` | `OrderRequestDto` |
| `ApiRoutes.LibraryCustomSectionItems` | `POST /api/library/custom-sections/{customSectionId}/items` | `addCustomItem` | `AddCustomItemRequestDto` with `TextRunRequestDto`, and `CustomItemResponseDto` |
| `ApiRoutes.LibraryCustomItem` | `PUT /api/library/custom-items/{customItemId}` | `editCustomItem` | `EditCustomItemRequestDto` with `TextRunRequestDto`, and `CustomItemResponseDto` |
| `ApiRoutes.LibraryCustomItem` | `DELETE /api/library/custom-items/{customItemId}` | `deleteCustomItem` | The query value `version`; no body |
| `ApiRoutes.LibraryCustomSectionItemsOrder` | `PUT /api/library/custom-sections/{customSectionId}/items/order` | `orderCustomItems` | `OrderRequestDto` |

A skill group and a custom section may be empty: `skills` and `items` are then
empty lists and never missing. A text that may be missing is left out of an answer and is never an empty list. A
skill has a name only, and nothing that rates it. A request holds the level of a spoken language as a value that may
be `null`, so a body without one is answered with a field error. A name that is no level, `Unknown` included, is
refused with a `400` without a code.

Every stored item has an `id`, which never changes, a `version`, which the next change of the item names, and
`createdAt`, the moment it was made, which no edit changes and no request holds; the profile has a version only,
because an account has one. A list is in the order its user gave it. A formatted text is a list of runs, each with its
marks: `text` is plain and holds no markup. A request that names no stored item carries the `libraryId` of the
answer it was made from. A value that a rule requires, such as `fullName`, `value`, `company`, `title`, `start` or
`runs`, is not in the required list of its request, so a body without it is answered with a field error and not with a
`400` without a code. A `TextRunRequestDto` is made by the editor and not typed, so its `text` and `bold` are
required. `OrderRequestDto` is the one request of every order: the ids of the whole list.
[Library routes](../../ResumeConstructor.Core.API/docs/README.md#library-routes) in the API project's document states
what each route answers.

| Enum | Values after `Unknown` |
|------|------------------------|
| `ContactType` | `Email`, `Phone`, `LinkedIn`, `GitHub`, `Website`, `Other` |
| `LanguageLevel` | `A1`, `A2`, `B1`, `B2`, `C1`, `C2`, `Native` |

The folder `Resumes/` holds the types of the resume routes:

| Route constant | Route | Operation | Contract types |
|----------------|-------|-----------|----------------|
| `ApiRoutes.Resumes` | `GET /api/resumes` | `listResumes` | `ResumesResponseDto` with `ResumeListItemResponseDto` |
| `ApiRoutes.Resumes` | `POST /api/resumes` | `createResume` | `CreateResumeRequestDto` and `ResumeResponseDto` |
| `ApiRoutes.Resume` | `GET /api/resumes/{resumeId}` | `getResume` | `ResumeResponseDto` with `ResumeItemResponseDto`, and `ResumeSectionResponseDto` with the enum `FixedSection` |
| `ApiRoutes.Resume` | `PUT /api/resumes/{resumeId}` | `renameResume` | `RenameResumeRequestDto` and `ResumeResponseDto` |
| `ApiRoutes.Resume` | `DELETE /api/resumes/{resumeId}` | `deleteResume` | The query value `version`; no body |
| `ApiRoutes.ResumeItemsShown` | `PUT /api/resumes/{resumeId}/items/shown` | `showResumeItems` | `ShowItemsRequestDto` and `ResumeResponseDto` |
| `ApiRoutes.ResumeItemsOrder` | `PUT /api/resumes/{resumeId}/items/order` | `orderResumeItems` | `OrderResumeItemsRequestDto` and `ResumeResponseDto` |
| `ApiRoutes.ResumeSectionsOrder` | `PUT /api/resumes/{resumeId}/sections/order` | `orderResumeSections` | `OrderSectionsRequestDto` with `SectionPlaceRequestDto` and the enum `FixedSection`, and `ResumeResponseDto` |

`getResume` and every change but the deletion answer the whole stored resume: its `id`, `name`, `version`,
`createdAt` and `revision`, and two lists of rows. A row of `items` says what the resume holds about one item of the
library: `isShown` is `true` for an item it shows and `false` for one the user left out, and `position` is the place of
the item in its list, or of a custom section among all sections. A row of `sections` names a fixed section and its
`position`. An empty value is left out: a row with a `position` and no `isShown` belongs to an item that only has a
place, and an item or a fixed section without a row is one the resume says nothing about. Both lists may be empty and
are never missing. The `version` rises with a rename only, and the `revision` with every change, so the newer of two
answers is the one with the higher `revision`.

An answer about a resume never holds a text of a library item, a title, the order that follows from the places or a
word that is worked out, such as one for a new item. The web app works these out from the stored resume and the
library. `listResumes` answers the `libraryId` and the values of each resume without its rows and its `revision`.

`createResume` carries the `libraryId`, which is only compared with the library of the session. `name` is not in the
required list of its two requests, so a body without it is answered with a field error. An order names its whole list
and carries no version. A `SectionPlaceRequestDto` names a fixed section with `section` or a custom section with
`itemId`; exactly one of the two is there. A name that is no section, `Unknown` included, is refused with a `400`
without a code. No request holds an owner, a time, a position or a revision.

| Enum | Values after `Unknown` |
|------|------------------------|
| `FixedSection` | `Summaries`, `WorkExperience`, `Education`, `Skills`, `Languages`, `Projects`, `Certifications` |

The folder `Problems/` holds the types that the error answer of every route shares: the enum `ProblemCode`, the
value of the member `code` of a problem body; and `FieldErrorResponseDto` with the enum `FieldErrorCode`, an item
of its member `errors`. [Errors](../../../docs/code-architecture.md#errors) in the code architecture states the
rules of an error answer.

| Enum | Values after `Unknown` |
|------|------------------------|
| `ProblemCode` | `ValidationFailed`, `InvalidCredentials`, `NotSignedIn`, `EmailNotVerified`, `DocumentsChanged`, `LinkInvalid`, `RateLimited`, `RequestHeaderMissing`, `LastSignInMethod`, `PasswordAlreadySet`, `GoogleAlreadyConnected`, `GoogleSignUpExpired`, `NotFound`, `ItemChanged`, `OrderChanged`, `LastRole`, `ListFull`, `LibraryFull` |
| `FieldErrorCode` | `Required`, `InvalidEmail`, `TooShort`, `TooLong`, `Invalid` |

A `FieldErrorResponseDto` names the field as the request body names it, a nested one by its path with dots, the code
of the broken rule and, for a length rule, its limit. The web app knows both enums and shows a text of its own for
each value, so no sentence of the service reaches a user.

Four problem codes belong to the ways to sign in, and each answers `409`: `LastSignInMethod` when the
password or the Google link is the last way in and cannot be removed, `PasswordAlreadySet` when a password is
added to an account that has one, `GoogleAlreadyConnected` when a Google account is connected to an account that
has a Google link, and `GoogleSignUpExpired` when a Google sign-up is finished without a pending sign-up, with
one that is too old, or after the address or the Google account was taken by an account meanwhile.

The last six problem codes belong to the library of a user. `NotFound` answers `404`, for an item that does not
exist, that is deleted or that belongs to another account. The answer is the same in the three cases, and no code
says that an item belongs to somebody else. An address that matches no route answers `404` without a code. The
other five answer `409` and nothing is saved: `ItemChanged` when the item was changed after the caller read it,
`OrderChanged` when a new order leaves out an item that the list has, `LastRole` when the role to delete is the
last one of its job, `ListFull` when a list holds as many items as it may have, and `LibraryFull` when the whole
library does.

`GoogleResultCodes` in `Account/` holds the result codes of the Google callback. The callback answers with a
redirect to a page of the web app and adds one code to that address as the query value
`GoogleResultCodes.QueryName` (`google`): `Cancelled` (`cancelled`), `Failed` (`failed`), `EmailNotVerified`
(`email-not-verified`), `AccountExists` (`account-exists`), `GoogleInUse` (`google-in-use`) and `Connected`
(`connected`). The web app holds the same names in one place of its own. `GoogleResultCodeTests` of the
integration tests pins the list, so both sides change together.
[0007 Google sign-in through an identity port](../../../docs/decisions/0007-google-sign-in-through-an-identity-port.md)
records the callback.

`ApiHeaders` holds the name and the value of the request header that every request under `/api` carries unless
its method is `GET`, `HEAD` or `OPTIONS`: `ApiHeaders.Request` and `ApiHeaders.RequestValue`.
[Request protection](../../../docs/code-architecture.md#request-protection) states the rule.

## Allowed dependencies

None. The project references no other project and no package.

## Rules

- It holds no behaviour: only DTOs, enums and constants.
- A class is a DTO named `*RequestDto` or `*ResponseDto`, sealed, with private setters and a constructor that sets
  every property. `ContractTypeTests` check the names and the setters.
- An enum starts with `Unknown = 0`, which is never sent and never accepted, and pins the wire name of every member
  with `[JsonStringEnumMemberName]`. Values are only added. `ContractTypeTests` check the first value and the pins.
- A domain enum is never used here: the contract has its own enums.
- Every rule in [code style](../../../docs/code-style.md) and
  [code architecture](../../../docs/code-architecture.md) applies.
