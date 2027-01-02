using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.Library;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.Application.Library;

/// <summary>The use cases of the projects of a library.</summary>
internal sealed class ProjectService : IProjectService
{
    /// <summary>Initializes a new instance of the <see cref="ProjectService"/> class.</summary>
    /// <param name="runner">The way to the store for a change whose values are checked.</param>
    public ProjectService(LibraryChangeRunner runner)
    {
        _runner = runner;
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<ProjectDto>> AddAsync(
            Guid accountId,
            Guid libraryId,
            ProjectValuesDto values,
            CancellationToken cancellationToken)
    {
        return _runner.AddAsync<Project, ProjectValues, ProjectDto>(
                accountId: accountId,
                libraryId: libraryId,
                action: ChangeAction.ProjectAdded,
                values: Check(values: values),
                answer: (_, project) => FlatItemMapping.ProjectOf(project: project),
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<ProjectDto>> EditAsync(
            Guid accountId,
            Guid projectId,
            int version,
            ProjectValuesDto values,
            CancellationToken cancellationToken)
    {
        return _runner.EditAsync<Project, ProjectValues, ProjectDto>(
                accountId: accountId,
                id: projectId,
                version: version,
                action: ChangeAction.ProjectEdited,
                values: Check(values: values),
                answer: (_, project) => FlatItemMapping.ProjectOf(project: project),
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<ProjectDto>> DeleteAsync(
            Guid accountId,
            Guid projectId,
            int version,
            CancellationToken cancellationToken)
    {
        return _runner.DeleteAsync<Project, ProjectDto>(
                accountId: accountId,
                action: ChangeAction.ProjectDeleted,
                id: projectId,
                version: version,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<ProjectDto>> ReorderAsync(
            Guid accountId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken)
    {
        return _runner.ReorderAsync<Project, ProjectDto>(
                accountId: accountId,
                action: ChangeAction.ProjectsReordered,
                parentId: null,
                ids: ids,
                cancellationToken: cancellationToken);
    }

    private readonly LibraryChangeRunner _runner;

    private static Checked<ProjectValues> Check(ProjectValuesDto values)
    {
        return ProjectValues.Check(
                name: values.Name,
                link: values.Link,
                start: values.Start,
                end: values.End,
                runs: TextRunMapping.RunsOf(runs: values.Runs));
    }
}
