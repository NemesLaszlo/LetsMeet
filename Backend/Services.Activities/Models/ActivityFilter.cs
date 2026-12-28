namespace LetsMeet.Services.Activities.Models;

/// <summary>Which activities the list shows.</summary>
public enum ActivityFilter
{
    All,

    /// <summary>Those that the reader attends, one's own included.</summary>
    Going,

    /// <summary>Those of the reader.</summary>
    Hosting
}
