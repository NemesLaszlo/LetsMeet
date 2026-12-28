using LetsMeet.Common.Services.Members;
using LetsMeet.Services.Activities.Models;

namespace LetsMeet.Services.Activities.Services;

internal sealed class ActivityVisibility(IActivitiesDbContext db, IMemberVisibility members) : IActivityVisibility
{
    public IQueryable<Activity> VisibleActivities =>
        db.Activities.Join(members.VisibleMembers, activity => activity.HostId, host => host.Id, (activity, _) => activity);
}
