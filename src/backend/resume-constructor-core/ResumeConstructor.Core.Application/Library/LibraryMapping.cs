using System;
using System.Linq;
using ResumeConstructor.Core.Application.Abstractions.Library;
using ResumeConstructor.Core.Domain.Library;
using ContactType = ResumeConstructor.Core.Application.Abstractions.Library.ContactType;
using StoredContactType = ResumeConstructor.Core.Domain.Library.ContactType;

namespace ResumeConstructor.Core.Application.Library;

/// <summary>
/// The one mapping between the library of the domain and the DTOs of the use cases, so no type of the domain leaves
/// the layer.
/// </summary>
internal static class LibraryMapping
{
    /// <summary>Gives a whole library, each list in its order. A list without items is an empty one.</summary>
    /// <param name="library">The library.</param>
    /// <returns>The library with its profile and the items of every kind.</returns>
    internal static LibraryDto LibraryOf(UserLibrary library)
    {
        return new LibraryDto(
                libraryId: library.AccountId,
                profile: ProfileOf(library: library),
                contacts: [.. library.ListOf<Contact>(parentId: null).Select(selector: ContactOf)],
                jobs:
                [
                    .. library.ListOf<Job>(parentId: null)
                            .Select(selector: job => JobOf(library: library, job: job)),
                ],
                summaries: [.. library.ListOf<Summary>(parentId: null).Select(selector: FlatItemMapping.SummaryOf)],
                education:
                [
                    .. library.ListOf<Education>(parentId: null).Select(selector: FlatItemMapping.EducationOf),
                ],
                skillGroups:
                [
                    .. library.ListOf<SkillGroup>(parentId: null).Select(
                            selector: group => GroupedItemMapping.SkillGroupOf(library: library, skillGroup: group)),
                ],
                spokenLanguages:
                [
                    .. library.ListOf<SpokenLanguage>(parentId: null)
                            .Select(selector: FlatItemMapping.SpokenLanguageOf),
                ],
                projects: [.. library.ListOf<Project>(parentId: null).Select(selector: FlatItemMapping.ProjectOf)],
                certifications:
                [
                    .. library.ListOf<Certification>(parentId: null)
                            .Select(selector: FlatItemMapping.CertificationOf),
                ],
                customSections:
                [
                    .. library.ListOf<CustomSection>(parentId: null).Select(
                            selector: section => GroupedItemMapping.CustomSectionOf(
                                    library: library,
                                    customSection: section)),
                ]);
    }

    /// <summary>Gives the profile of a library.</summary>
    /// <param name="library">The library.</param>
    /// <returns>The profile, or nothing when none was saved yet.</returns>
    internal static ProfileDto? ProfileOf(UserLibrary library)
    {
        return library.Profile is Profile profile
                ? new ProfileDto(fullName: profile.FullName, location: profile.Location, version: profile.Version)
                : null;
    }

    /// <summary>Gives a contact.</summary>
    /// <param name="contact">The contact.</param>
    /// <returns>The contact.</returns>
    internal static ContactDto ContactOf(Contact contact)
    {
        return new ContactDto(
                id: contact.Id,
                version: contact.Version,
                createdAt: contact.CreatedAt,
                type: TypeOf(type: contact.Type),
                value: contact.Value,
                label: contact.Label);
    }

    /// <summary>Gives a job with what stands under it.</summary>
    /// <param name="library">The library that holds the job.</param>
    /// <param name="job">The job.</param>
    /// <returns>The job with its roles and their bullets.</returns>
    internal static JobDto JobOf(UserLibrary library, Job job)
    {
        return new JobDto(
                id: job.Id,
                version: job.Version,
                createdAt: job.CreatedAt,
                company: job.Company,
                description: job.Description,
                roles:
                [
                    .. library.ListOf<Role>(parentId: job.Id)
                            .Select(selector: role => RoleOf(library: library, role: role)),
                ]);
    }

    /// <summary>Gives a role with what stands under it.</summary>
    /// <param name="library">The library that holds the role.</param>
    /// <param name="role">The role.</param>
    /// <returns>The role with its bullets.</returns>
    internal static RoleDto RoleOf(UserLibrary library, Role role)
    {
        return new RoleDto(
                id: role.Id,
                version: role.Version,
                createdAt: role.CreatedAt,
                title: role.Title,
                start: role.Start.ToString(),
                end: role.End?.ToString(),
                location: role.Location,
                bullets: [.. library.ListOf<Bullet>(parentId: role.Id).Select(selector: BulletOf)]);
    }

    /// <summary>Gives a bullet.</summary>
    /// <param name="bullet">The bullet.</param>
    /// <returns>The bullet.</returns>
    internal static BulletDto BulletOf(Bullet bullet)
    {
        return new BulletDto(
                id: bullet.Id,
                version: bullet.Version,
                createdAt: bullet.CreatedAt,
                runs: TextRunMapping.RunsOf(text: bullet.Text));
    }

    /// <summary>Gives the type of a contact as the domain knows it.</summary>
    /// <param name="type">The type a caller named.</param>
    /// <returns>The type, or the unknown one for a type that is none, which the rules of a contact refuse.</returns>
    internal static StoredContactType StoredTypeOf(ContactType type)
    {
        return type switch
        {
            ContactType.Email => StoredContactType.Email,
            ContactType.Phone => StoredContactType.Phone,
            ContactType.LinkedIn => StoredContactType.LinkedIn,
            ContactType.GitHub => StoredContactType.GitHub,
            ContactType.Website => StoredContactType.Website,
            ContactType.Other => StoredContactType.Other,
            ContactType.Unknown => StoredContactType.Unknown,
            _ => StoredContactType.Unknown,
        };
    }

    private static ContactType TypeOf(StoredContactType type)
    {
        return type switch
        {
            StoredContactType.Email => ContactType.Email,
            StoredContactType.Phone => ContactType.Phone,
            StoredContactType.LinkedIn => ContactType.LinkedIn,
            StoredContactType.GitHub => ContactType.GitHub,
            StoredContactType.Website => ContactType.Website,
            StoredContactType.Other => ContactType.Other,
            StoredContactType.Unknown => throw new ArgumentOutOfRangeException(paramName: nameof(type)),
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(type)),
        };
    }
}
