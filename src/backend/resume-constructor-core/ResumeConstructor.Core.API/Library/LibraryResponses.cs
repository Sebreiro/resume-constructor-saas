using System;
using System.Linq;
using ResumeConstructor.Core.API.Abstractions.Library;
using ResumeConstructor.Core.Application.Abstractions.Library;
using ContactType = ResumeConstructor.Core.API.Abstractions.Library.ContactType;
using StoredContactType = ResumeConstructor.Core.Application.Abstractions.Library.ContactType;

namespace ResumeConstructor.Core.API.Library;

/// <summary>
/// Maps what the library use cases answer to the types of the published contract. Every list keeps its order.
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
                jobs: [.. library.Jobs.Select(selector: JobOf)]);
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

    private static ContactResponseDto ContactOf(ContactDto contact)
    {
        return new ContactResponseDto(
                id: contact.Id,
                version: contact.Version,
                type: TypeOf(type: contact.Type),
                value: contact.Value,
                label: contact.Label);
    }

    private static JobResponseDto JobOf(JobDto job)
    {
        return new JobResponseDto(
                id: job.Id,
                version: job.Version,
                company: job.Company,
                description: job.Description,
                roles: [.. job.Roles.Select(selector: RoleOf)]);
    }

    private static RoleResponseDto RoleOf(RoleDto role)
    {
        return new RoleResponseDto(
                id: role.Id,
                version: role.Version,
                title: role.Title,
                start: role.Start,
                end: role.End,
                location: role.Location,
                bullets: [.. role.Bullets.Select(selector: BulletOf)]);
    }

    private static BulletResponseDto BulletOf(BulletDto bullet)
    {
        return new BulletResponseDto(
                id: bullet.Id,
                version: bullet.Version,
                runs: [.. bullet.Runs.Select(selector: RunOf)]);
    }

    private static TextRunResponseDto RunOf(TextRunDto run)
    {
        return new TextRunResponseDto(text: run.Text, bold: run.IsBold, link: run.Link);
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
