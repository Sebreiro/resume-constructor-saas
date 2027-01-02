namespace ResumeConstructor.Core.API.Abstractions;

/// <summary>The route templates of the HTTP endpoints the service exposes.</summary>
public static class ApiRoutes
{
    /// <summary>
    /// The route of the health endpoint, which reports whether the service and its dependencies are up.
    /// </summary>
    public const string Health = "/health";

    /// <summary>
    /// The route of the service status endpoint, which tells the web app whether the service can read its
    /// database: the database opens and every migration is applied.
    /// </summary>
    public const string ServiceStatus = "/api/service-status";

    /// <summary>
    /// The route of the sign-up endpoint, which makes an account from an e-mail address and a password.
    /// </summary>
    public const string AccountSignUp = "/api/account/sign-up";

    /// <summary>
    /// The route of the endpoint that verifies the e-mail address of an account with the token of a verification
    /// link.
    /// </summary>
    public const string AccountVerifyEmail = "/api/account/verify-email";

    /// <summary>The route of the endpoint that sends the verification e-mail of an account again.</summary>
    public const string AccountResendVerification = "/api/account/resend-verification";

    /// <summary>
    /// The route of the sign-in endpoint, which starts a session from an e-mail address and a password.
    /// </summary>
    public const string AccountSignIn = "/api/account/sign-in";

    /// <summary>The route of the sign-out endpoint, which ends the session of the browser that calls it.</summary>
    public const string AccountSignOut = "/api/account/sign-out";

    /// <summary>
    /// The route of the session endpoint, which tells whether the caller is signed in and, when signed in, the
    /// e-mail address and the language of the account.
    /// </summary>
    public const string AccountSession = "/api/account/session";

    /// <summary>
    /// The route of the endpoint that sends the e-mail with a reset link to a user who forgot the password.
    /// </summary>
    public const string AccountForgotPassword = "/api/account/forgot-password";

    /// <summary>
    /// The route of the endpoint that sets a new password of an account with the token of a reset link.
    /// </summary>
    public const string AccountResetPassword = "/api/account/reset-password";

    /// <summary>The route of the endpoint that changes the interface language of the signed-in account.</summary>
    public const string AccountLanguage = "/api/account/language";

    /// <summary>
    /// The route of the endpoint that starts a sign-in with Google: it answers the address of the identity
    /// provider the browser goes to.
    /// </summary>
    public const string AccountGoogleStart = "/api/account/google/start";

    /// <summary>
    /// The route of the callback of a sign-in with Google, the address the identity provider sends the browser
    /// back to. The redirect address that is registered at the provider is the public address of the app
    /// followed by this route.
    /// </summary>
    public const string AccountGoogleCallback = "/api/account/google/callback";

    /// <summary>
    /// The route of the endpoint that tells whose sign-up with Google is pending in the browser that asks: the
    /// e-mail address Google reported, or that there is none.
    /// </summary>
    public const string AccountGooglePendingSignUp = "/api/account/google/pending-sign-up";

    /// <summary>
    /// The route of the endpoint that finishes a sign-up with Google: it makes the account when the visitor
    /// accepts the terms of service and the privacy policy.
    /// </summary>
    public const string AccountGoogleSignUp = "/api/account/google/sign-up";

    /// <summary>
    /// The route of the endpoint that tells which ways to sign in the signed-in account has: a password, a
    /// Google link, or both.
    /// </summary>
    public const string AccountSignInMethods = "/api/account/sign-in-methods";

    /// <summary>
    /// The route of the endpoint that gives a password to the signed-in account, which has none.
    /// </summary>
    public const string AccountSetPassword = "/api/account/set-password";

    /// <summary>
    /// The route of the endpoint that removes the password of the signed-in account, which keeps another way to
    /// sign in.
    /// </summary>
    public const string AccountRemovePassword = "/api/account/remove-password";

    /// <summary>
    /// The route of the endpoint that disconnects the Google account of the signed-in account, which keeps its
    /// password as the way to sign in.
    /// </summary>
    public const string AccountGoogleUnlink = "/api/account/google/unlink";

    /// <summary>
    /// The route of the endpoint that answers the whole library of the signed-in account: the profile and every kind of
    /// item, each in its list.
    /// </summary>
    public const string Library = "/api/library";

    /// <summary>The route of the endpoint that saves the profile of the signed-in account.</summary>
    public const string LibraryProfile = "/api/library/profile";

    /// <summary>The route of the endpoint that adds a contact at the end of the contacts.</summary>
    public const string LibraryContacts = "/api/library/contacts";

    /// <summary>The route of the endpoints that edit and delete one contact.</summary>
    public const string LibraryContact = "/api/library/contacts/{contactId:guid}";

    /// <summary>The route of the endpoint that puts the contacts into another order.</summary>
    public const string LibraryContactsOrder = "/api/library/contacts/order";

    /// <summary>
    /// The route of the endpoint that adds a job, together with its first role, at the end of the jobs.
    /// </summary>
    public const string LibraryJobs = "/api/library/jobs";

    /// <summary>The route of the endpoints that edit and delete one job.</summary>
    public const string LibraryJob = "/api/library/jobs/{jobId:guid}";

    /// <summary>The route of the endpoint that puts the jobs into another order.</summary>
    public const string LibraryJobsOrder = "/api/library/jobs/order";

    /// <summary>The route of the endpoint that adds a role at the end of the roles of a job.</summary>
    public const string LibraryJobRoles = "/api/library/jobs/{jobId:guid}/roles";

    /// <summary>The route of the endpoint that puts the roles of a job into another order.</summary>
    public const string LibraryJobRolesOrder = "/api/library/jobs/{jobId:guid}/roles/order";

    /// <summary>The route of the endpoints that edit and delete one role.</summary>
    public const string LibraryRole = "/api/library/roles/{roleId:guid}";

    /// <summary>The route of the endpoint that adds a bullet at the end of the bullets of a role.</summary>
    public const string LibraryRoleBullets = "/api/library/roles/{roleId:guid}/bullets";

    /// <summary>The route of the endpoint that puts the bullets of a role into another order.</summary>
    public const string LibraryRoleBulletsOrder = "/api/library/roles/{roleId:guid}/bullets/order";

    /// <summary>The route of the endpoints that edit and delete one bullet.</summary>
    public const string LibraryBullet = "/api/library/bullets/{bulletId:guid}";

    /// <summary>The route of the endpoint that adds a summary at the end of the summaries.</summary>
    public const string LibrarySummaries = "/api/library/summaries";

    /// <summary>The route of the endpoints that edit and delete one summary.</summary>
    public const string LibrarySummary = "/api/library/summaries/{summaryId:guid}";

    /// <summary>The route of the endpoint that puts the summaries into another order.</summary>
    public const string LibrarySummariesOrder = "/api/library/summaries/order";

    /// <summary>The route of the endpoint that adds an education entry at the end of the education entries.</summary>
    public const string LibraryEducation = "/api/library/education";

    /// <summary>The route of the endpoints that edit and delete one education entry.</summary>
    public const string LibraryEducationEntry = "/api/library/education/{educationId:guid}";

    /// <summary>The route of the endpoint that puts the education entries into another order.</summary>
    public const string LibraryEducationOrder = "/api/library/education/order";

    /// <summary>The route of the endpoint that adds a spoken language at the end of the spoken languages.</summary>
    public const string LibrarySpokenLanguages = "/api/library/spoken-languages";

    /// <summary>The route of the endpoints that edit and delete one spoken language.</summary>
    public const string LibrarySpokenLanguage = "/api/library/spoken-languages/{spokenLanguageId:guid}";

    /// <summary>The route of the endpoint that puts the spoken languages into another order.</summary>
    public const string LibrarySpokenLanguagesOrder = "/api/library/spoken-languages/order";

    /// <summary>The route of the endpoint that adds a project at the end of the projects.</summary>
    public const string LibraryProjects = "/api/library/projects";

    /// <summary>The route of the endpoints that edit and delete one project.</summary>
    public const string LibraryProject = "/api/library/projects/{projectId:guid}";

    /// <summary>The route of the endpoint that puts the projects into another order.</summary>
    public const string LibraryProjectsOrder = "/api/library/projects/order";

    /// <summary>The route of the endpoint that adds a certification at the end of the certifications.</summary>
    public const string LibraryCertifications = "/api/library/certifications";

    /// <summary>The route of the endpoints that edit and delete one certification.</summary>
    public const string LibraryCertification = "/api/library/certifications/{certificationId:guid}";

    /// <summary>The route of the endpoint that puts the certifications into another order.</summary>
    public const string LibraryCertificationsOrder = "/api/library/certifications/order";

    /// <summary>The route of the endpoint that adds a skill group at the end of the skill groups.</summary>
    public const string LibrarySkillGroups = "/api/library/skill-groups";

    /// <summary>The route of the endpoints that edit and delete one skill group.</summary>
    public const string LibrarySkillGroup = "/api/library/skill-groups/{skillGroupId:guid}";

    /// <summary>The route of the endpoint that puts the skill groups into another order.</summary>
    public const string LibrarySkillGroupsOrder = "/api/library/skill-groups/order";

    /// <summary>The route of the endpoint that adds a skill at the end of the skills of a skill group.</summary>
    public const string LibrarySkillGroupSkills = "/api/library/skill-groups/{skillGroupId:guid}/skills";

    /// <summary>The route of the endpoint that puts the skills of a skill group into another order.</summary>
    public const string LibrarySkillGroupSkillsOrder = "/api/library/skill-groups/{skillGroupId:guid}/skills/order";

    /// <summary>The route of the endpoints that edit and delete one skill.</summary>
    public const string LibrarySkill = "/api/library/skills/{skillId:guid}";

    /// <summary>The route of the endpoint that adds a custom section at the end of the custom sections.</summary>
    public const string LibraryCustomSections = "/api/library/custom-sections";

    /// <summary>The route of the endpoints that edit and delete one custom section.</summary>
    public const string LibraryCustomSection = "/api/library/custom-sections/{customSectionId:guid}";

    /// <summary>The route of the endpoint that puts the custom sections into another order.</summary>
    public const string LibraryCustomSectionsOrder = "/api/library/custom-sections/order";

    /// <summary>
    /// The route of the endpoint that adds a custom item at the end of the items of a custom section.
    /// </summary>
    public const string LibraryCustomSectionItems = "/api/library/custom-sections/{customSectionId:guid}/items";

    /// <summary>The route of the endpoint that puts the items of a custom section into another order.</summary>
    public const string LibraryCustomSectionItemsOrder =
            "/api/library/custom-sections/{customSectionId:guid}/items/order";

    /// <summary>The route of the endpoints that edit and delete one custom item.</summary>
    public const string LibraryCustomItem = "/api/library/custom-items/{customItemId:guid}";

    /// <summary>
    /// The route of the endpoints that list the resumes of the signed-in account and make a new one, which takes a
    /// <see cref="Abstractions.Resumes.CreateResumeRequestDto"/>.
    /// </summary>
    public const string Resumes = "/api/resumes";

    /// <summary>
    /// The route of the endpoints that answer, rename and delete one resume. The rename takes a
    /// <see cref="Abstractions.Resumes.RenameResumeRequestDto"/>, and the deletion the version as a query value.
    /// </summary>
    public const string Resume = "/api/resumes/{resumeId:guid}";

    /// <summary>
    /// The route of the endpoint that lets a resume show items of the library or leave them out. It takes a
    /// <see cref="Abstractions.Resumes.ShowItemsRequestDto"/>.
    /// </summary>
    public const string ResumeItemsShown = "/api/resumes/{resumeId:guid}/items/shown";

    /// <summary>
    /// The route of the endpoint that gives one list of the library an order of its own in a resume. It takes an
    /// <see cref="Abstractions.Resumes.OrderResumeItemsRequestDto"/>.
    /// </summary>
    public const string ResumeItemsOrder = "/api/resumes/{resumeId:guid}/items/order";

    /// <summary>
    /// The route of the endpoint that puts the sections of a resume, the fixed and the custom ones, into another
    /// order. It takes an <see cref="Abstractions.Resumes.OrderSectionsRequestDto"/>.
    /// </summary>
    public const string ResumeSectionsOrder = "/api/resumes/{resumeId:guid}/sections/order";
}
