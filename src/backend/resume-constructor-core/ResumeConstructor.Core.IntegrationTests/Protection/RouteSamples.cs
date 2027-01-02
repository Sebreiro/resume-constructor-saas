using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json.Nodes;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.DAL.ChangeLog;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;

namespace ResumeConstructor.Core.IntegrationTests.Protection;

/// <summary>
/// The table with one row for each mapped route that needs a session. A new route gets its row here, with the ids it
/// takes by name and, when it changes the library or a resume, the action of its change set. A route without a row
/// fails <see cref="WrongUserTests"/>.
/// </summary>
internal static class RouteSamples
{
    /// <summary>What a failed walk says about a route without a row.</summary>
    internal const string HowToAddARow =
            "Each route named here needs a session and has no row. Add one to RouteSamples: the ids it takes by name, "
                    + "or the reason why it takes none, its body, and the action of its change set when it changes "
                    + "the library or a resume.";

    /// <summary>What a failed walk says about a changing route of user data without an action.</summary>
    internal const string HowToAddAnAction =
            "Each route named here changes user data, and its row in RouteSamples names no action. Add the "
                    + "ChangeAction of the change set that it writes. When the route holds nothing a user wrote or "
                    + "chose, its address joins the list of those addresses in RouteSamples, with the reason.";

    /// <summary>The name of the id of the library, which is the id of its account.</summary>
    internal const string LibraryId = "libraryId";

    /// <summary>The name of the id of the first contact.</summary>
    internal const string ContactId = "contactId";

    /// <summary>The name of the id of the second contact.</summary>
    internal const string SecondContactId = "secondContactId";

    /// <summary>The name of the id of the first job, which has two roles.</summary>
    internal const string JobId = "jobId";

    /// <summary>The name of the id of the second job.</summary>
    internal const string SecondJobId = "secondJobId";

    /// <summary>The name of the id of the first role of the first job, which has two bullets.</summary>
    internal const string RoleId = "roleId";

    /// <summary>The name of the id of the second role of the first job.</summary>
    internal const string SecondRoleId = "secondRoleId";

    /// <summary>The name of the id of the first bullet of the first role.</summary>
    internal const string BulletId = "bulletId";

    /// <summary>The name of the id of the second bullet of the first role.</summary>
    internal const string SecondBulletId = "secondBulletId";

    /// <summary>The name of the id of the first summary.</summary>
    internal const string SummaryId = "summaryId";

    /// <summary>The name of the id of the second summary.</summary>
    internal const string SecondSummaryId = "secondSummaryId";

    /// <summary>The name of the id of the first education entry.</summary>
    internal const string EducationId = "educationId";

    /// <summary>The name of the id of the second education entry.</summary>
    internal const string SecondEducationId = "secondEducationId";

    /// <summary>The name of the id of the first project.</summary>
    internal const string ProjectId = "projectId";

    /// <summary>The name of the id of the second project.</summary>
    internal const string SecondProjectId = "secondProjectId";

    /// <summary>The name of the id of the first certification.</summary>
    internal const string CertificationId = "certificationId";

    /// <summary>The name of the id of the second certification.</summary>
    internal const string SecondCertificationId = "secondCertificationId";

    /// <summary>The name of the id of the first spoken language.</summary>
    internal const string SpokenLanguageId = "spokenLanguageId";

    /// <summary>The name of the id of the second spoken language.</summary>
    internal const string SecondSpokenLanguageId = "secondSpokenLanguageId";

    /// <summary>The name of the id of the first skill group, which has two skills.</summary>
    internal const string SkillGroupId = "skillGroupId";

    /// <summary>The name of the id of the second skill group, which has none.</summary>
    internal const string SecondSkillGroupId = "secondSkillGroupId";

    /// <summary>The name of the id of the first skill of the first skill group.</summary>
    internal const string SkillId = "skillId";

    /// <summary>The name of the id of the second skill of the first skill group.</summary>
    internal const string SecondSkillId = "secondSkillId";

    /// <summary>The name of the id of the first custom section, which has two items.</summary>
    internal const string CustomSectionId = "customSectionId";

    /// <summary>The name of the id of the second custom section, which has none.</summary>
    internal const string SecondCustomSectionId = "secondCustomSectionId";

    /// <summary>The name of the id of the first item of the first custom section.</summary>
    internal const string CustomItemId = "customItemId";

    /// <summary>The name of the id of the second item of the first custom section.</summary>
    internal const string SecondCustomItemId = "secondCustomItemId";

    /// <summary>The name of the id of the resume, which selects from the library.</summary>
    internal const string ResumeId = "resumeId";

    /// <summary>Gets the rows.</summary>
    internal static IReadOnlyList<RouteSample> All
    {
        get { return _all; }
    }

    /// <summary>Finds the row of a route.</summary>
    /// <param name="route">The name of the route, its method and its pattern.</param>
    /// <returns>The row.</returns>
    internal static RouteSample Find(string route)
    {
        return _all.Single(predicate: sample => IsOf(sample: sample, route: route));
    }

    /// <summary>Gives the ids of a filled resume and of its full library by the names that the rows use.</summary>
    /// <param name="resume">The resume, which names its library.</param>
    /// <returns>The ids.</returns>
    internal static IReadOnlyDictionary<string, Guid> IdsOf(ResumeFiller.Filled resume)
    {
        LibraryFiller.Filled filled = resume.Library;
        return new Dictionary<string, Guid>(comparer: StringComparer.Ordinal)
        {
            [ResumeId] = resume.ResumeId,
            [LibraryId] = filled.LibraryId,
            [ContactId] = filled.ContactIds[0],
            [SecondContactId] = filled.ContactIds[1],
            [JobId] = filled.JobIds[0],
            [SecondJobId] = filled.JobIds[1],
            [RoleId] = filled.RoleIds[0],
            [SecondRoleId] = filled.RoleIds[1],
            [BulletId] = filled.BulletIds[0],
            [SecondBulletId] = filled.BulletIds[1],
            [SummaryId] = filled.SummaryIds[0],
            [SecondSummaryId] = filled.SummaryIds[1],
            [EducationId] = filled.EducationIds[0],
            [SecondEducationId] = filled.EducationIds[1],
            [ProjectId] = filled.ProjectIds[0],
            [SecondProjectId] = filled.ProjectIds[1],
            [CertificationId] = filled.CertificationIds[0],
            [SecondCertificationId] = filled.CertificationIds[1],
            [SpokenLanguageId] = filled.SpokenLanguageIds[0],
            [SecondSpokenLanguageId] = filled.SpokenLanguageIds[1],
            [SkillGroupId] = filled.SkillGroupIds[0],
            [SecondSkillGroupId] = filled.SkillGroupIds[1],
            [SkillId] = filled.SkillIds[0],
            [SecondSkillId] = filled.SkillIds[1],
            [CustomSectionId] = filled.CustomSectionIds[0],
            [SecondCustomSectionId] = filled.CustomSectionIds[1],
            [CustomItemId] = filled.CustomItemIds[0],
            [SecondCustomItemId] = filled.CustomItemIds[1],
        };
    }

    /// <summary>Finds the routes that need a session and have no row.</summary>
    /// <param name="routes">The mapped routes of a host.</param>
    /// <returns>The names of the routes.</returns>
    internal static IReadOnlyList<string> RoutesWithoutARow(IReadOnlyList<MappedRoutes.MappedRoute> routes)
    {
        return
        [
            .. routes.Where(predicate: route => route.NeedsSession)
                    .Select(selector: route => route.ToString())
                    .Where(predicate: route => !_all.Any(predicate: sample => IsOf(sample: sample, route: route))),
        ];
    }

    /// <summary>
    /// Tells whether a route reads or changes what a user wrote or chose, such as the library or a resume. Every route
    /// of the API counts as one until its address is on the list of the others, so a new kind of user data is walked
    /// over without a change here.
    /// </summary>
    /// <param name="route">A mapped route.</param>
    /// <returns>Whether it is a route of the API and under none of the other addresses.</returns>
    internal static bool IsOfUserData(MappedRoutes.MappedRoute route)
    {
        return route.IsUnder(address: ApiAddress)
                && !_addressesWithoutUserData.Keys.Any(predicate: address => route.IsUnder(address: address));
    }

    /// <summary>Finds the routes that change user data and have no row with an action.</summary>
    /// <param name="routes">The mapped routes of a host.</param>
    /// <returns>The names of the routes.</returns>
    internal static IReadOnlyList<string> ChangesWithoutAnAction(IReadOnlyList<MappedRoutes.MappedRoute> routes)
    {
        return
        [
            .. routes.Where(predicate: route => route.ChangesSomething && IsOfUserData(route: route))
                    .Select(selector: route => route.ToString())
                    .Where(predicate: route => !_all.Any(predicate: sample =>
                            sample.Action is not null && IsOf(sample: sample, route: route))),
        ];
    }

    private const string ApiAddress = "/api";
    private const string AccountAddress = "/api/account";
    private const string SeenVersion = "version=1";
    private const string OnlyTheSession = "It works on the account of the session and names nothing else.";

    /// <summary>The addresses of the API that hold nothing a user wrote or chose, each with its reason.</summary>
    private static readonly Dictionary<string, string> _addressesWithoutUserData = new(comparer: StringComparer.Ordinal)
    {
        [ApiRoutes.ServiceStatus] = "It tells whether the service can read its database.",
        [AccountAddress] = "It is about who signs in and how, which has tests of its own and no change log.",
    };

    private static readonly RouteSample[] _all =
    [
        new RouteSample(method: HttpMethod.Put, pattern: ApiRoutes.AccountLanguage)
        {
            ReasonWithoutIds = OnlyTheSession,
            Body = _ => new JsonObject { ["language"] = "es" },
        },
        new RouteSample(method: HttpMethod.Get, pattern: ApiRoutes.AccountSignInMethods)
        {
            ReasonWithoutIds = OnlyTheSession,
        },
        new RouteSample(method: HttpMethod.Post, pattern: ApiRoutes.AccountSetPassword)
        {
            ReasonWithoutIds = OnlyTheSession,
            Body = _ => new JsonObject { ["newPassword"] = "Another-Password-No-002" },
        },
        new RouteSample(method: HttpMethod.Post, pattern: ApiRoutes.AccountRemovePassword)
        {
            ReasonWithoutIds = OnlyTheSession,
        },
        new RouteSample(method: HttpMethod.Post, pattern: ApiRoutes.AccountGoogleUnlink)
        {
            ReasonWithoutIds = OnlyTheSession,
        },
        new RouteSample(method: HttpMethod.Get, pattern: ApiRoutes.Library)
        {
            ReasonWithoutIds = "It answers the whole library of the account of the session.",
        },
        new RouteSample(method: HttpMethod.Put, pattern: ApiRoutes.LibraryProfile)
        {
            Ids = [LibraryId],
            Action = ChangeAction.ProfileSaved,
            Body = ids => LibraryCalls.ProfileBody(
                    libraryId: ids[LibraryId],
                    fullName: "Ada Changed",
                    version: 1),
        },
        .. RowsOfAList(
                parentId: null,
                firstId: ContactId,
                secondId: SecondContactId,
                listPattern: ApiRoutes.LibraryContacts,
                itemPattern: ApiRoutes.LibraryContact,
                orderPattern: ApiRoutes.LibraryContactsOrder,
                added: ChangeAction.ContactAdded,
                edited: ChangeAction.ContactEdited,
                deleted: ChangeAction.ContactDeleted,
                reordered: ChangeAction.ContactsReordered,
                addBody: ids => LibraryCalls.AddContactBody(
                        libraryId: ids[LibraryId],
                        type: "Phone",
                        value: "+34 600 000 000"),
                editBody: _ => LibraryCalls.EditContactBody(
                        version: 1,
                        type: "Email",
                        value: "changed@example.test")),
        .. RowsOfAList(
                parentId: null,
                firstId: JobId,
                secondId: SecondJobId,
                listPattern: ApiRoutes.LibraryJobs,
                itemPattern: ApiRoutes.LibraryJob,
                orderPattern: ApiRoutes.LibraryJobsOrder,
                added: ChangeAction.JobAdded,
                edited: ChangeAction.JobEdited,
                deleted: ChangeAction.JobDeleted,
                reordered: ChangeAction.JobsReordered,
                addBody: ids => LibraryCalls.AddJobBody(
                        libraryId: ids[LibraryId],
                        company: "Third Ltd",
                        role: LibraryCalls.RoleBody(title: "Engineer", start: "2022")),
                editBody: _ => LibraryCalls.EditJobBody(version: 1, company: "Changed Ltd")),
        .. RowsOfAList(
                parentId: JobId,
                firstId: RoleId,
                secondId: SecondRoleId,
                listPattern: ApiRoutes.LibraryJobRoles,
                itemPattern: ApiRoutes.LibraryRole,
                orderPattern: ApiRoutes.LibraryJobRolesOrder,
                added: ChangeAction.RoleAdded,
                edited: ChangeAction.RoleEdited,
                deleted: ChangeAction.RoleDeleted,
                reordered: ChangeAction.RolesReordered,
                addBody: _ => LibraryCalls.RoleBody(title: "Architect", start: "2022"),
                editBody: _ => LibraryCalls.EditRoleBody(
                        version: 1,
                        role: LibraryCalls.RoleBody(title: "Architect", start: "2022"))),
        .. RowsOfAList(
                parentId: RoleId,
                firstId: BulletId,
                secondId: SecondBulletId,
                listPattern: ApiRoutes.LibraryRoleBullets,
                itemPattern: ApiRoutes.LibraryBullet,
                orderPattern: ApiRoutes.LibraryRoleBulletsOrder,
                added: ChangeAction.BulletAdded,
                edited: ChangeAction.BulletEdited,
                deleted: ChangeAction.BulletDeleted,
                reordered: ChangeAction.BulletsReordered,
                addBody: _ => LibraryCalls.AddBulletBody(runs: LibraryCalls.Run(text: "Added it")),
                editBody: _ => LibraryCalls.EditBulletBody(
                        version: 1,
                        runs: LibraryCalls.Run(text: "Changed it"))),
        .. RowsOfAList(
                parentId: null,
                firstId: SpokenLanguageId,
                secondId: SecondSpokenLanguageId,
                listPattern: ApiRoutes.LibrarySpokenLanguages,
                itemPattern: ApiRoutes.LibrarySpokenLanguage,
                orderPattern: ApiRoutes.LibrarySpokenLanguagesOrder,
                added: ChangeAction.SpokenLanguageAdded,
                edited: ChangeAction.SpokenLanguageEdited,
                deleted: ChangeAction.SpokenLanguageDeleted,
                reordered: ChangeAction.SpokenLanguagesReordered,
                addBody: ids => LibraryBodies.Add(
                        libraryId: ids[LibraryId],
                        values: LibraryBodies.SpokenLanguage(name: "Basque", level: "B1")),
                editBody: _ => LibraryBodies.Edit(
                        version: 1,
                        values: LibraryBodies.SpokenLanguage(name: "Basque", level: "B2"))),
        .. RowsOfAList(
                parentId: null,
                firstId: SummaryId,
                secondId: SecondSummaryId,
                listPattern: ApiRoutes.LibrarySummaries,
                itemPattern: ApiRoutes.LibrarySummary,
                orderPattern: ApiRoutes.LibrarySummariesOrder,
                added: ChangeAction.SummaryAdded,
                edited: ChangeAction.SummaryEdited,
                deleted: ChangeAction.SummaryDeleted,
                reordered: ChangeAction.SummariesReordered,
                addBody: ids => LibraryBodies.Add(
                        libraryId: ids[LibraryId],
                        values: LibraryBodies.Summary(label: null, runs: LibraryCalls.Run(text: "Keeps bees"))),
                editBody: _ => LibraryBodies.Edit(
                        version: 1,
                        values: LibraryBodies.Summary(
                                label: "For a farm",
                                runs: LibraryCalls.Run(text: "Keeps goats")))),
        .. RowsOfAList(
                parentId: null,
                firstId: EducationId,
                secondId: SecondEducationId,
                listPattern: ApiRoutes.LibraryEducation,
                itemPattern: ApiRoutes.LibraryEducationEntry,
                orderPattern: ApiRoutes.LibraryEducationOrder,
                added: ChangeAction.EducationAdded,
                edited: ChangeAction.EducationEdited,
                deleted: ChangeAction.EducationDeleted,
                reordered: ChangeAction.EducationReordered,
                addBody: ids => LibraryBodies.Add(
                        libraryId: ids[LibraryId],
                        values: LibraryBodies.Education(
                                qualification: "Course in weaving",
                                institution: "Example Mill")),
                editBody: _ => LibraryBodies.Edit(
                        version: 1,
                        values: LibraryBodies.Education(
                                qualification: "Course in dyeing",
                                institution: "Example Mill"))),
        .. RowsOfAList(
                parentId: null,
                firstId: ProjectId,
                secondId: SecondProjectId,
                listPattern: ApiRoutes.LibraryProjects,
                itemPattern: ApiRoutes.LibraryProject,
                orderPattern: ApiRoutes.LibraryProjectsOrder,
                added: ChangeAction.ProjectAdded,
                edited: ChangeAction.ProjectEdited,
                deleted: ChangeAction.ProjectDeleted,
                reordered: ChangeAction.ProjectsReordered,
                addBody: ids => LibraryBodies.Add(
                        libraryId: ids[LibraryId],
                        values: LibraryBodies.Project(name: "Kite", start: "2023")),
                editBody: _ => LibraryBodies.Edit(
                        version: 1,
                        values: LibraryBodies.Project(name: "Box kite", start: "2023"))),
        .. RowsOfAList(
                parentId: null,
                firstId: CertificationId,
                secondId: SecondCertificationId,
                listPattern: ApiRoutes.LibraryCertifications,
                itemPattern: ApiRoutes.LibraryCertification,
                orderPattern: ApiRoutes.LibraryCertificationsOrder,
                added: ChangeAction.CertificationAdded,
                edited: ChangeAction.CertificationEdited,
                deleted: ChangeAction.CertificationDeleted,
                reordered: ChangeAction.CertificationsReordered,
                addBody: ids => LibraryBodies.Add(
                        libraryId: ids[LibraryId],
                        values: LibraryBodies.Certification(name: "Forklift licence", issued: "2023")),
                editBody: _ => LibraryBodies.Edit(
                        version: 1,
                        values: LibraryBodies.Certification(name: "Crane licence", issued: "2023"))),
        .. RowsOfAList(
                parentId: null,
                firstId: SkillGroupId,
                secondId: SecondSkillGroupId,
                listPattern: ApiRoutes.LibrarySkillGroups,
                itemPattern: ApiRoutes.LibrarySkillGroup,
                orderPattern: ApiRoutes.LibrarySkillGroupsOrder,
                added: ChangeAction.SkillGroupAdded,
                edited: ChangeAction.SkillGroupEdited,
                deleted: ChangeAction.SkillGroupDeleted,
                reordered: ChangeAction.SkillGroupsReordered,
                addBody: ids => LibraryBodies.Add(
                        libraryId: ids[LibraryId],
                        values: LibraryBodies.SkillGroup(name: "Power tools")),
                editBody: _ => LibraryBodies.Edit(
                        version: 1,
                        values: LibraryBodies.SkillGroup(name: "Garden tools"))),
        .. RowsOfAList(
                parentId: SkillGroupId,
                firstId: SkillId,
                secondId: SecondSkillId,
                listPattern: ApiRoutes.LibrarySkillGroupSkills,
                itemPattern: ApiRoutes.LibrarySkill,
                orderPattern: ApiRoutes.LibrarySkillGroupSkillsOrder,
                added: ChangeAction.SkillAdded,
                edited: ChangeAction.SkillEdited,
                deleted: ChangeAction.SkillDeleted,
                reordered: ChangeAction.SkillsReordered,
                addBody: _ => LibraryBodies.Skill(name: "Spoke shave"),
                editBody: _ => LibraryBodies.Edit(version: 1, values: LibraryBodies.Skill(name: "Draw knife"))),
        .. RowsOfAList(
                parentId: null,
                firstId: CustomSectionId,
                secondId: SecondCustomSectionId,
                listPattern: ApiRoutes.LibraryCustomSections,
                itemPattern: ApiRoutes.LibraryCustomSection,
                orderPattern: ApiRoutes.LibraryCustomSectionsOrder,
                added: ChangeAction.CustomSectionAdded,
                edited: ChangeAction.CustomSectionEdited,
                deleted: ChangeAction.CustomSectionDeleted,
                reordered: ChangeAction.CustomSectionsReordered,
                addBody: ids => LibraryBodies.Add(
                        libraryId: ids[LibraryId],
                        values: LibraryBodies.CustomSection(title: "Talks")),
                editBody: _ => LibraryBodies.Edit(
                        version: 1,
                        values: LibraryBodies.CustomSection(title: "Lectures"))),
        .. RowsOfAList(
                parentId: CustomSectionId,
                firstId: CustomItemId,
                secondId: SecondCustomItemId,
                listPattern: ApiRoutes.LibraryCustomSectionItems,
                itemPattern: ApiRoutes.LibraryCustomItem,
                orderPattern: ApiRoutes.LibraryCustomSectionItemsOrder,
                added: ChangeAction.CustomItemAdded,
                edited: ChangeAction.CustomItemEdited,
                deleted: ChangeAction.CustomItemDeleted,
                reordered: ChangeAction.CustomItemsReordered,
                addBody: _ => LibraryBodies.CustomItem(title: "Award", start: "2023"),
                editBody: _ => LibraryBodies.Edit(
                        version: 1,
                        values: LibraryBodies.CustomItem(title: "Prize", start: "2023"))),
        new RouteSample(method: HttpMethod.Get, pattern: ApiRoutes.Resumes)
        {
            ReasonWithoutIds = "It answers the list of the resumes of the account of the session.",
        },
        new RouteSample(method: HttpMethod.Post, pattern: ApiRoutes.Resumes)
        {
            Ids = [LibraryId],
            Action = ChangeAction.ResumeCreated,
            Scope = ChangeScope.Resume,
            Body = ids => ResumeCalls.CreateBody(libraryId: ids[LibraryId], name: "Night shift lead"),
        },
        new RouteSample(method: HttpMethod.Get, pattern: ApiRoutes.Resume)
        {
            Ids = [ResumeId],
        },
        new RouteSample(method: HttpMethod.Delete, pattern: ApiRoutes.Resume)
        {
            Ids = [ResumeId],
            Action = ChangeAction.ResumeDeleted,
            Scope = ChangeScope.Resume,
            Query = SeenVersion,
        },
        new RouteSample(method: HttpMethod.Put, pattern: ApiRoutes.Resume)
        {
            Ids = [ResumeId],
            Action = ChangeAction.ResumeRenamed,
            Scope = ChangeScope.Resume,
            Body = _ => ResumeCalls.RenameBody(version: 1, name: "Night shift lead"),
        },
        new RouteSample(method: HttpMethod.Put, pattern: ApiRoutes.ResumeItemsShown)
        {
            Ids = [ResumeId, SecondContactId, RoleId],
            Action = ChangeAction.ResumeItemsTicked,
            Scope = ChangeScope.Resume,
            Body = ids => ResumeCalls.ShowBody(isShown: true, itemIds: [ids[SecondContactId], ids[RoleId]]),
        },
        new RouteSample(method: HttpMethod.Put, pattern: ApiRoutes.ResumeItemsOrder)
        {
            Ids = [ResumeId, JobId, SecondJobId],
            Action = ChangeAction.ResumeItemsOrdered,
            Scope = ChangeScope.Resume,
            Body = ids => ResumeCalls.OrderBody(itemIds: [ids[SecondJobId], ids[JobId]]),
        },
        new RouteSample(method: HttpMethod.Put, pattern: ApiRoutes.ResumeSectionsOrder)
        {
            Ids = [ResumeId, CustomSectionId, SecondCustomSectionId],
            Action = ChangeAction.ResumeSectionsOrdered,
            Scope = ChangeScope.Resume,
            Body = ids => ResumeCalls.OrderSectionsBody(places:
            [
                ResumeCalls.OwnPlace(itemId: ids[SecondCustomSectionId]),
                .. ResumeCalls.FixedSections.Select(selector: ResumeCalls.FixedPlace),
                ResumeCalls.OwnPlace(itemId: ids[CustomSectionId]),
            ]),
        },
    ];

    /// <summary>
    /// Makes the four rows of a list: the add, the edit, the deletion and the order of its two items, which it turns
    /// round. The add and the order of a list under a parent carry the id of the parent. A list without one belongs to
    /// the library itself, so its add carries the id of the library.
    /// </summary>
    private static RouteSample[] RowsOfAList(
            string? parentId,
            string firstId,
            string secondId,
            string listPattern,
            string itemPattern,
            string orderPattern,
            ChangeAction added,
            ChangeAction edited,
            ChangeAction deleted,
            ChangeAction reordered,
            Func<IReadOnlyDictionary<string, Guid>, JsonObject> addBody,
            Func<IReadOnlyDictionary<string, Guid>, JsonObject> editBody)
    {
        return
        [
            new RouteSample(method: HttpMethod.Post, pattern: listPattern)
            {
                Ids = [parentId ?? LibraryId],
                Action = added,
                Body = addBody,
            },
            new RouteSample(method: HttpMethod.Put, pattern: itemPattern)
            {
                Ids = [firstId],
                Action = edited,
                Body = editBody,
            },
            new RouteSample(method: HttpMethod.Delete, pattern: itemPattern)
            {
                Ids = [firstId],
                Action = deleted,
                Query = SeenVersion,
            },
            new RouteSample(method: HttpMethod.Put, pattern: orderPattern)
            {
                Ids = parentId is null ? [firstId, secondId] : [parentId, firstId, secondId],
                Action = reordered,
                Body = ids => LibraryCalls.OrderBody(ids: [ids[secondId], ids[firstId]]),
            },
        ];
    }

    private static bool IsOf(RouteSample sample, string route)
    {
        return string.Equals(a: sample.ToString(), b: route, comparisonType: StringComparison.Ordinal);
    }
}
