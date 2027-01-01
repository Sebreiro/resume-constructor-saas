using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.Library;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.Application.Library;

/// <summary>The use cases of the jobs of a library.</summary>
internal sealed class JobService : IJobService
{
    /// <summary>Initializes a new instance of the <see cref="JobService"/> class.</summary>
    /// <param name="runner">The way to the store for a change whose values are checked.</param>
    public JobService(LibraryChangeRunner runner)
    {
        _runner = runner;
    }

    /// <inheritdoc />
    public async Task<LibraryResultDto<JobDto>> AddAsync(
            Guid accountId,
            Guid libraryId,
            JobValuesDto job,
            RoleValuesDto role,
            CancellationToken cancellationToken)
    {
        Checked<JobValues> checkedJob = JobValues.Check(company: job.Company, description: job.Description);
        Checked<RoleValues> checkedRole = RoleValues.Check(
                title: role.Title,
                start: role.Start,
                end: role.End,
                location: role.Location);
        if (checkedJob.Values is not JobValues jobValues || checkedRole.Values is not RoleValues roleValues)
        {
            return LibraryChangeRunner.Invalid<JobDto>(errors:
            [
                .. LibraryFieldPaths.ErrorsOf(violations: checkedJob.Violations),
                .. LibraryFieldPaths.ErrorsOf(
                        violations: checkedRole.Violations,
                        parent: LibraryFieldPaths.FirstRole),
            ]);
        }

        if (libraryId != accountId)
        {
            return LibraryChangeRunner.Ended<JobDto>(outcome: LibraryOutcome.NotFound);
        }

        ItemSeed jobSeed = _runner.NewSeed();
        ItemSeed roleSeed = _runner.NewSeed();
        return await _runner.ChangeItemAsync<Job, JobDto>(
                accountId: accountId,
                action: ChangeAction.JobAdded,
                change: library => library.AddJob(
                        jobSeed: jobSeed,
                        jobValues: jobValues,
                        roleSeed: roleSeed,
                        roleValues: roleValues),
                answer: LibraryMapping.JobOf,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task<LibraryResultDto<JobDto>> EditAsync(
            Guid accountId,
            Guid jobId,
            int version,
            JobValuesDto values,
            CancellationToken cancellationToken)
    {
        Checked<JobValues> job = JobValues.Check(company: values.Company, description: values.Description);
        if (job.Values is not JobValues jobValues)
        {
            return LibraryChangeRunner.Invalid<JobDto>(
                    errors: LibraryFieldPaths.ErrorsOf(violations: job.Violations));
        }

        return await _runner.ChangeItemAsync<Job, JobDto>(
                accountId: accountId,
                action: ChangeAction.JobEdited,
                change: library => library.EditJob(id: jobId, version: version, values: jobValues),
                answer: LibraryMapping.JobOf,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<JobDto>> DeleteAsync(
            Guid accountId,
            Guid jobId,
            int version,
            CancellationToken cancellationToken)
    {
        return _runner.DeleteAsync<Job, JobDto>(
                accountId: accountId,
                action: ChangeAction.JobDeleted,
                id: jobId,
                version: version,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LibraryResultDto<JobDto>> ReorderAsync(
            Guid accountId,
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken)
    {
        return _runner.ReorderAsync<Job, JobDto>(
                accountId: accountId,
                action: ChangeAction.JobsReordered,
                parentId: null,
                ids: ids,
                cancellationToken: cancellationToken);
    }

    private readonly LibraryChangeRunner _runner;
}
