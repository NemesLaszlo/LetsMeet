namespace LetsMeet.Services.Activities.Models;

/// <summary>Which activities the page of a member shows.</summary>
public enum MemberActivityKind
{
    /// <summary>Those that the member attends and that have not started, the next one first.</summary>
    Upcoming,

    /// <summary>Those that the member attended, the last one first.</summary>
    Past,

    /// <summary>Those of the member, whenever they are, the last one first.</summary>
    Hosting
}
