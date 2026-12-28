namespace LetsMeet.Services.App.Models.DTOs;

/// <summary>What the pages need before anybody has signed in.</summary>
public class AppInfoDTO
{
    /// <summary>What the pages call the application.</summary>
    public required string Name { get; init; }

    /// <summary>The address of the logo. Null: the frontend shows the one it brings.</summary>
    public required string? Logo { get; init; }

    public required AppLinksDTO Links { get; init; }

    /// <summary>Such as <c>2.0.0</c>. A page that was loaded from an older one can ask for a reload.</summary>
    public required string Version { get; init; }

    /// <summary>The application was filled with invented members, and the sign-in page tells the name of one to look around with.</summary>
    public required bool Demo { get; init; }

    /// <summary>The application can send mail. Without it, nobody hears about a change of an activity by mail.</summary>
    public required bool Mail { get; init; }

    public required CommentInfoDTO Comments { get; init; }

    public required PhotoInfoDTO Photos { get; init; }
}
