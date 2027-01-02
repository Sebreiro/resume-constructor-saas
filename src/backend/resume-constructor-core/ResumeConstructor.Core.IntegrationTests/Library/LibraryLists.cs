using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;

namespace ResumeConstructor.Core.IntegrationTests.Library;

/// <summary>
/// The table with one entry for each list of the library whose order a user can change. <see cref="LibraryOrderTests"/>
/// and <see cref="CreationMomentTests"/> run every proof for each entry, so a new list joins them by its entry here.
/// </summary>
internal static class LibraryLists
{
    /// <summary>Gets the entries.</summary>
    internal static IReadOnlyList<Entry> All
    {
        get { return _all; }
    }

    /// <summary>Finds the entry of a list.</summary>
    /// <param name="name">The name of the list.</param>
    /// <returns>The entry.</returns>
    internal static Entry Find(string name)
    {
        return _all.Single(predicate: list => string.Equals(
                a: list.Name,
                b: name,
                comparisonType: StringComparison.Ordinal));
    }

    /// <summary>
    /// Finds the name of the list that stands in every item of a list, such as the skills in a skill group.
    /// </summary>
    /// <param name="list">The entry of the outer list.</param>
    /// <returns>The JSON name of the inner list; nothing when the items of the list hold none.</returns>
    internal static string? NameOfTheListIn(Entry list)
    {
        return _all.SingleOrDefault(predicate: inner => inner.PathInAnswer.SkipLast(count: 1)
                .SequenceEqual(second: list.PathInAnswer, comparer: StringComparer.Ordinal))?.PathInAnswer[^1];
    }

    private static readonly Entry[] _all =
    [
        new Entry
        {
            Name = "contacts",
            AddressOf = _ => ApiRoutes.LibraryContacts,
            AddressOfItems = ApiRoutes.LibraryContacts,
            PathInAnswer = ["contacts"],
            IdsOf = filled => filled.ContactIds,
            IdsOfOtherListsOf = filled => [filled.RoleIds[0]],
            NewItemOf = libraryId => LibraryCalls.AddContactBody(
                    libraryId: libraryId,
                    type: "Phone",
                    value: "+34 600 000 000"),
            EditOfTheNewItem = () => LibraryCalls.EditContactBody(version: 1, type: "Phone", value: "+34 600 000 001"),
        },
        new Entry
        {
            Name = "jobs",
            AddressOf = _ => ApiRoutes.LibraryJobs,
            AddressOfItems = ApiRoutes.LibraryJobs,
            PathInAnswer = ["jobs"],
            IdsOf = filled => filled.JobIds,
            IdsOfOtherListsOf = filled => [filled.RoleIds[0]],
            NewItemOf = libraryId => LibraryCalls.AddJobBody(
                    libraryId: libraryId,
                    company: "Third Ltd",
                    role: LibraryCalls.RoleBody(title: "Engineer", start: "2022")),
            EditOfTheNewItem = () => LibraryCalls.EditJobBody(version: 1, company: "Changed Ltd"),
        },
        new Entry
        {
            Name = "roles",
            AddressOf = filled => LibraryCalls.RolesOf(jobId: filled.JobIds[0]),
            AddressOfItems = LibraryCalls.Roles,
            PathInAnswer = ["jobs", "roles"],
            IdsOf = filled => [.. filled.RoleIds.Take(count: 2)],
            IdsOfOtherListsOf = filled => [filled.RoleIds[2], filled.BulletIds[0]],
            NewItemOf = _ => LibraryCalls.RoleBody(title: "Architect", start: "2022"),
            EditOfTheNewItem = () => LibraryCalls.EditRoleBody(
                    version: 1,
                    role: LibraryCalls.RoleBody(title: "Changed", start: "2022")),
        },
        new Entry
        {
            Name = "bullets",
            AddressOf = filled => LibraryCalls.BulletsOf(roleId: filled.RoleIds[0]),
            AddressOfItems = LibraryCalls.Bullets,
            PathInAnswer = ["jobs", "roles", "bullets"],
            IdsOf = filled => filled.BulletIds,
            IdsOfOtherListsOf = filled => [filled.RoleIds[0]],
            EmptyListOfTheSameKindOf = filled => LibraryCalls.BulletsOf(roleId: filled.RoleIds[1]),
            NewItemOf = _ => LibraryCalls.AddBulletBody(runs: LibraryCalls.Run(text: "Added it")),
            EditOfTheNewItem = () => LibraryCalls.EditBulletBody(
                    version: 1,
                    runs: LibraryCalls.Run(text: "Changed it")),
        },
        new Entry
        {
            Name = "spokenLanguages",
            AddressOf = _ => ApiRoutes.LibrarySpokenLanguages,
            AddressOfItems = ApiRoutes.LibrarySpokenLanguages,
            PathInAnswer = ["spokenLanguages"],
            IdsOf = filled => filled.SpokenLanguageIds,
            IdsOfOtherListsOf = filled => [filled.EducationIds[0]],
            NewItemOf = libraryId => LibraryBodies.Add(
                    libraryId: libraryId,
                    values: LibraryBodies.SpokenLanguage(name: "Basque", level: "B1")),
            EditOfTheNewItem = () => LibraryBodies.Edit(
                    version: 1,
                    values: LibraryBodies.SpokenLanguage(name: "Basque", level: "B2")),
        },
        new Entry
        {
            Name = "summaries",
            AddressOf = _ => ApiRoutes.LibrarySummaries,
            AddressOfItems = ApiRoutes.LibrarySummaries,
            PathInAnswer = ["summaries"],
            IdsOf = filled => filled.SummaryIds,
            IdsOfOtherListsOf = filled => [filled.ProjectIds[0]],
            NewItemOf = libraryId => LibraryBodies.Add(
                    libraryId: libraryId,
                    values: LibraryBodies.Summary(label: null, runs: LibraryCalls.Run(text: "Keeps bees"))),
            EditOfTheNewItem = () => LibraryBodies.Edit(
                    version: 1,
                    values: LibraryBodies.Summary(label: "For a farm", runs: LibraryCalls.Run(text: "Keeps goats"))),
        },
        new Entry
        {
            Name = "education",
            AddressOf = _ => ApiRoutes.LibraryEducation,
            AddressOfItems = ApiRoutes.LibraryEducation,
            PathInAnswer = ["education"],
            IdsOf = filled => filled.EducationIds,
            IdsOfOtherListsOf = filled => [filled.ProjectIds[0]],
            NewItemOf = libraryId => LibraryBodies.Add(
                    libraryId: libraryId,
                    values: LibraryBodies.Education(qualification: "Course in weaving", institution: "Example Mill")),
            EditOfTheNewItem = () => LibraryBodies.Edit(
                    version: 1,
                    values: LibraryBodies.Education(qualification: "Course in dyeing", institution: "Example Mill")),
        },
        new Entry
        {
            Name = "projects",
            AddressOf = _ => ApiRoutes.LibraryProjects,
            AddressOfItems = ApiRoutes.LibraryProjects,
            PathInAnswer = ["projects"],
            IdsOf = filled => filled.ProjectIds,
            IdsOfOtherListsOf = filled => [filled.CertificationIds[0]],
            NewItemOf = libraryId => LibraryBodies.Add(
                    libraryId: libraryId,
                    values: LibraryBodies.Project(name: "Kite", start: "2023")),
            EditOfTheNewItem = () => LibraryBodies.Edit(
                    version: 1,
                    values: LibraryBodies.Project(name: "Box kite", start: "2023")),
        },
        new Entry
        {
            Name = "certifications",
            AddressOf = _ => ApiRoutes.LibraryCertifications,
            AddressOfItems = ApiRoutes.LibraryCertifications,
            PathInAnswer = ["certifications"],
            IdsOf = filled => filled.CertificationIds,
            IdsOfOtherListsOf = filled => [filled.EducationIds[0]],
            NewItemOf = libraryId => LibraryBodies.Add(
                    libraryId: libraryId,
                    values: LibraryBodies.Certification(name: "Forklift licence", issued: "2023")),
            EditOfTheNewItem = () => LibraryBodies.Edit(
                    version: 1,
                    values: LibraryBodies.Certification(name: "Crane licence", issued: "2023")),
        },
        new Entry
        {
            Name = "skillGroups",
            AddressOf = _ => ApiRoutes.LibrarySkillGroups,
            AddressOfItems = ApiRoutes.LibrarySkillGroups,
            PathInAnswer = ["skillGroups"],
            IdsOf = filled => filled.SkillGroupIds,
            IdsOfOtherListsOf = filled => [filled.SkillIds[0], filled.CustomSectionIds[0]],
            NewItemOf = libraryId => LibraryBodies.Add(
                    libraryId: libraryId,
                    values: LibraryBodies.SkillGroup(name: "Power tools")),
            EditOfTheNewItem = () => LibraryBodies.Edit(
                    version: 1,
                    values: LibraryBodies.SkillGroup(name: "Garden tools")),
        },
        new Entry
        {
            Name = "skills",
            AddressOf = filled => LibraryCalls.SkillsOf(skillGroupId: filled.SkillGroupIds[0]),
            AddressOfItems = LibraryCalls.Skills,
            PathInAnswer = ["skillGroups", "skills"],
            IdsOf = filled => filled.SkillIds,
            IdsOfOtherListsOf = filled => [filled.SkillGroupIds[0]],
            EmptyListOfTheSameKindOf = filled => LibraryCalls.SkillsOf(skillGroupId: filled.SkillGroupIds[1]),
            NewItemOf = _ => LibraryBodies.Skill(name: "Spoke shave"),
            EditOfTheNewItem = () => LibraryBodies.Edit(
                    version: 1,
                    values: LibraryBodies.Skill(name: "Draw knife")),
        },
        new Entry
        {
            Name = "customSections",
            AddressOf = _ => ApiRoutes.LibraryCustomSections,
            AddressOfItems = ApiRoutes.LibraryCustomSections,
            PathInAnswer = ["customSections"],
            IdsOf = filled => filled.CustomSectionIds,
            IdsOfOtherListsOf = filled => [filled.CustomItemIds[0], filled.SkillGroupIds[0]],
            NewItemOf = libraryId => LibraryBodies.Add(
                    libraryId: libraryId,
                    values: LibraryBodies.CustomSection(title: "Talks")),
            EditOfTheNewItem = () => LibraryBodies.Edit(
                    version: 1,
                    values: LibraryBodies.CustomSection(title: "Lectures")),
        },
        new Entry
        {
            Name = "customItems",
            AddressOf = filled => LibraryCalls.CustomItemsOf(customSectionId: filled.CustomSectionIds[0]),
            AddressOfItems = LibraryCalls.CustomItems,
            PathInAnswer = ["customSections", "items"],
            IdsOf = filled => filled.CustomItemIds,
            IdsOfOtherListsOf = filled => [filled.CustomSectionIds[0]],
            EmptyListOfTheSameKindOf = filled => LibraryCalls.CustomItemsOf(
                    customSectionId: filled.CustomSectionIds[1]),
            NewItemOf = _ => LibraryBodies.CustomItem(title: "Award", start: "2023"),
            EditOfTheNewItem = () => LibraryBodies.Edit(
                    version: 1,
                    values: LibraryBodies.CustomItem(title: "Prize", start: "2023")),
        },
    ];

    /// <summary>
    /// One list of the library. The ids are those of a library that <see cref="LibraryFiller"/> filled. A list under a
    /// parent is the one of the first parent.
    /// </summary>
    internal sealed record Entry
    {
        /// <summary>Gets the name of the list, by which a test case calls it. No address is made from it.</summary>
        internal required string Name { get; init; }

        /// <summary>Gets what gives the address of the list, under which an item is added.</summary>
        internal required Func<LibraryFiller.Filled, string> AddressOf { get; init; }

        /// <summary>
        /// Gets the address under which an item of the list is edited and deleted, without the id of the item.
        /// </summary>
        internal required string AddressOfItems { get; init; }

        /// <summary>
        /// Gets the names of the lists in the answer of the library that lead to this one, its own name last. Each
        /// list before it is entered at its first item.
        /// </summary>
        internal required IReadOnlyList<string> PathInAnswer { get; init; }

        /// <summary>Gets what gives the ids of the two items of the list, in their order.</summary>
        internal required Func<LibraryFiller.Filled, IReadOnlyList<Guid>> IdsOf { get; init; }

        /// <summary>
        /// Gets what gives the ids of stored items of the same library that do not stand in the list: one of another
        /// kind, and for a list under a parent one of the same kind under another parent, when there is one.
        /// </summary>
        internal required Func<LibraryFiller.Filled, IReadOnlyList<Guid>> IdsOfOtherListsOf { get; init; }

        /// <summary>
        /// Gets what gives the address of the list under another parent, for a kind that has no item there. The test
        /// then adds one, so an item of the same kind under another parent is tried for this list too.
        /// </summary>
        internal Func<LibraryFiller.Filled, string>? EmptyListOfTheSameKindOf { get; init; }

        /// <summary>Gets what makes the body that adds an item, from the id of the library.</summary>
        internal required Func<Guid, JsonObject> NewItemOf { get; init; }

        /// <summary>
        /// Gets what makes the body that edits the item of <see cref="NewItemOf"/>, whose version is 1, to other
        /// values.
        /// </summary>
        internal required Func<JsonObject> EditOfTheNewItem { get; init; }

        /// <summary>
        /// Gets a value indicating whether the list stands under another item. Its add then names that item in the
        /// address, and no library in the body.
        /// </summary>
        internal bool IsUnderAnItem
        {
            get { return PathInAnswer.Count > 1; }
        }

        /// <summary>Finds the items of the list in the answer of the library.</summary>
        /// <param name="library">The body of the answer.</param>
        /// <returns>The items.</returns>
        internal JsonArray ReadFrom(JsonNode library)
        {
            JsonNode? found = library[PathInAnswer[0]];
            foreach (string name in PathInAnswer.Skip(count: 1))
            {
                found = found?[0]?[name];
            }

            return found.ShouldNotBeNull(customMessage: $"The library does not show the list {Name}.").AsArray();
        }
    }
}
