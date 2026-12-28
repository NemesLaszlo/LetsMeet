namespace LetsMeet.Common.Settings;

/// <summary>The section <c>DemoData</c>.</summary>
public class DemoDataSettings
{
    public const string Section = "DemoData";

    /// <summary>
    /// Fills the application with invented members and activities at the start. Only in the environments Development and Demo, because
    /// everybody can read the password of those members. Default: false.
    /// </summary>
    public bool Enabled { get; set; }
}
