using LetsMeet.Services.Moderation.Models;
using LetsMeet.Services.Moderation.Models.DTOs;

namespace LetsMeet.Services.Moderation.Services.Targets;

/// <summary>One kind of thing that can be reported. A new kind needs a class like this, its registration and a name in <see cref="ReportKind"/>.</summary>
internal interface IReportTarget
{
    ReportKind Kind { get; }

    /// <summary>The member whom a report concerns: the host, author or owner. Null when members see no such thing.</summary>
    Task<Guid?> FindOwnerAsync(Guid id, CancellationToken cancelToken);

    /// <summary>
    /// What the thing says now. Moderators see it also while the account of its owner is disabled, but then without what a page could not
    /// open. Null when it does not exist any more.
    /// </summary>
    Task<ReportTargetDTO?> DescribeAsync(Guid id, CancellationToken cancelToken);

    /// <summary>Removes the thing in the transaction of the context. Call it only when there is one.</summary>
    /// <returns>What to do after the commit. Null when somebody else has removed it before.</returns>
    Task<Func<Task>?> RemoveAsync(Guid id, Guid moderatorId, CancellationToken cancelToken);
}
