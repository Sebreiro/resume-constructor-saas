using System;
using System.Collections.Generic;
using System.Linq;
using ResumeConstructor.Core.API.Abstractions.Library;
using ResumeConstructor.Core.Application.Abstractions.Library;
using ContactType = ResumeConstructor.Core.API.Abstractions.Library.ContactType;
using StoredContactType = ResumeConstructor.Core.Application.Abstractions.Library.ContactType;

namespace ResumeConstructor.Core.API.Library;

/// <summary>
/// The mapping between the types of the published contract and those of the library use cases: what a use case
/// answers becomes a response, and a value of a request becomes the one of a use case. Every list keeps its order. The
/// sections beside the contacts and the jobs are mapped by <see cref="FlatItemResponses"/> and
/// <see cref="GroupedItemResponses"/>.
/// </summary>
internal static class LibraryResponses
{
    /// <summary>Maps a whole library.</summary>
    /// <param name="library">The library.</param>
    /// <returns>The body of the answer.</returns>
    internal static LibraryResponseDto LibraryOf(LibraryDto library)
    {
        return new LibraryResponseDto(
                libraryId: library.LibraryId,
                profile: library.Profile is null ? null : ProfileOf(profile: library.Profile),
                contacts: [.. library.Contacts.Select(selector: ContactOf)],
                jobs: [.. library.Jobs.Select(selector: JobOf)],
                summaries: [.. library.Summaries.Select(selector: FlatItemResponses.SummaryOf)],
                education: [.. library.Education.Select(selector: FlatItemResponses.EducationOf)],
                skillGroups: [.. library.SkillGroups.Select(selector: GroupedItemResponses.SkillGroupOf)],
                spokenLanguages: [.. library.SpokenLanguages.Select(selector: FlatItemResponses.SpokenLanguageOf)],
                projects: [.. library.Projects.Select(selector: FlatItemResponses.ProjectOf)],
                certifications: [.. library.Certifications.Select(selector: FlatItemResponses.CertificationOf)],
                customSections: [.. library.CustomSections.Select(selector: GroupedItemResponses.CustomSectionOf)]);
    }

    /// <summary>Maps a profile.</summary>
    /// <param name="profile">The stored profile.</param>
    /// <returns>The profile of the contract.</returns>
    internal static ProfileResponseDto ProfileOf(ProfileDto profile)
    {
        return new ProfileResponseDto(
                version: profile.Version,
                fullName: profile.FullName,
                location: profile.Location);
    }

    /// <summary>Maps a contact.</summary>
    /// <param name="contact">The stored contact.</param>
    /// <returns>The contact of the contract.</returns>
    internal static ContactResponseDto ContactOf(ContactDto contact)
    {
        return new ContactResponseDto(
                id: contact.Id,
                version: contact.Version,
                createdAt: contact.CreatedAt,
                type: TypeOf(type: contact.Type),
                value: contact.Value,
                label: contact.Label);
    }

    /// <summary>Maps a job with its roles and their bullets.</summary>
    /// <param name="job">The stored job.</param>
    /// <returns>The job of the contract.</returns>
    internal static JobResponseDto JobOf(JobDto job)
    {
        return new JobResponseDto(
                id: job.Id,
                version: job.Version,
                createdAt: job.CreatedAt,
                company: job.Company,
                description: job.Description,
                roles: [.. job.Roles.Select(selector: RoleOf)]);
    }

    /// <summary>Maps a role with its bullets.</summary>
    /// <param name="role">The stored role.</param>
    /// <returns>The role of the contract.</returns>
    internal static RoleResponseDto RoleOf(RoleDto role)
    {
        return new RoleResponseDto(
                id: role.Id,
                version: role.Version,
                createdAt: role.CreatedAt,
                title: role.Title,
                start: role.Start,
                end: role.End,
                location: role.Location,
                bullets: [.. role.Bullets.Select(selector: BulletOf)]);
    }

    /// <summary>Maps a bullet.</summary>
    /// <param name="bullet">The stored bullet.</param>
    /// <returns>The bullet of the contract.</returns>
    internal static BulletResponseDto BulletOf(BulletDto bullet)
    {
        return new BulletResponseDto(
                id: bullet.Id,
                version: bullet.Version,
                createdAt: bullet.CreatedAt,
                runs: AnswerRunsOf(runs: bullet.Runs));
    }

    /// <summary>Maps the runs of a stored text.</summary>
    /// <param name="runs">The stored runs.</param>
    /// <returns>The runs of the contract.</returns>
    internal static IReadOnlyList<TextRunResponseDto> AnswerRunsOf(IReadOnlyList<TextRunDto> runs)
    {
        return [.. runs.Select(selector: RunOf)];
    }

    /// <summary>Maps the values of a role that a request holds.</summary>
    /// <param name="role">The role of the contract.</param>
    /// <returns>The values of the use cases, not checked yet.</returns>
    internal static RoleValuesDto RoleValuesOf(RoleRequestDto role)
    {
        return new RoleValuesDto(title: role.Title, start: role.Start, end: role.End, location: role.Location);
    }

    /// <summary>
    /// Maps the runs of a text that a request holds. The JSON contract does not look at the elements of a list, so a
    /// run can be nothing here. It stays nothing, and the use case refuses it.
    /// </summary>
    /// <param name="runs">The runs of the contract, or nothing for a body without them.</param>
    /// <returns>The runs of the use cases, not checked yet, or nothing.</returns>
    internal static IReadOnlyList<TextRunDto?>? RunsOf(IReadOnlyList<TextRunRequestDto?>? runs)
    {
        return runs is null ? null : [.. runs.Select(selector: TypedRunOf)];
    }

    /// <summary>Maps the type of a contact that a request names.</summary>
    /// <param name="type">The type of the contract.</param>
    /// <returns>
    /// The type of the use cases. A type that is none becomes the unknown one, which the rules of a contact refuse.
    /// </returns>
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

    private static TextRunResponseDto RunOf(TextRunDto run)
    {
        return new TextRunResponseDto(text: run.Text, bold: run.IsBold, link: run.Link);
    }

    private static TextRunDto? TypedRunOf(TextRunRequestDto? run)
    {
        return run is null ? null : new TextRunDto(text: run.Text, isBold: run.Bold, link: run.Link);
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
            _ => throw new ArgumentOutOfRangeException(
                    paramName: nameof(type),
                    actualValue: type,
                    message: "No stored contact has this type."),
        };
    }
}
