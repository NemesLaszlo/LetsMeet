namespace LetsMeet.Services.DemoData.Services;

/// <summary>Fills the application with invented members and activities.</summary>
public interface IDemoDataService
{
    /// <summary>Makes what is missing. A second start, a second server and a start that died half way do no harm.</summary>
    Task CreateAsync();
}
