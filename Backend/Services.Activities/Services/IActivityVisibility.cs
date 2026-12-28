using LetsMeet.Services.Activities.Models;

namespace LetsMeet.Services.Activities.Services;

/// <summary>The one rule for which activities members see. Everything that belongs to an activity asks here too.</summary>
public interface IActivityVisibility
{
    /// <summary>The activities whose host is visible. For every other one the answer is <see cref="Common.Errors.ActivityNotFound"/>.</summary>
    IQueryable<Activity> VisibleActivities { get; }
}
