using LetsMeet.Common.Settings;
using LetsMeet.Models.DTOs;
using LetsMeet.Services.App.Services.App;
using LetsMeet.Services.Email.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace LetsMeet.Controllers;

/// <summary>What the frontend asks before anybody has logged in.</summary>
[ApiController]
[Route("api/app")]
public class AppController(IAppService app, IOptionsMonitor<CommentSettings> comments, IOptionsMonitor<PhotoSettings> photos,
    IOptionsMonitor<DemoDataSettings> demoData, IEmailSender mail) : ControllerBase
{
    /// <summary>The name and the version of the application, and what the server allows.</summary>
    [HttpGet, AllowAnonymous]
    public AppInfoDTO GetInfo() => new()
    {
        Name = ApplicationInfo.Name,
        Logo = ApplicationInfo.LogoUrl,
        Links = new() { Privacy = ApplicationInfo.PrivacyUrl, Terms = ApplicationInfo.TermsUrl, Contact = ApplicationInfo.ContactUrl },
        Version = app.Version,
        Demo = demoData.CurrentValue.Enabled,
        Mail = mail.IsEnabled,
        Comments = new() { Transports = comments.CurrentValue.Transports.GetEnabled() },
        Photos = new() { MaxUploadBytes = photos.CurrentValue.GetMaxUploadBytes(), MaxPhotos = photos.CurrentValue.MaxPhotosPerMember }
    };
}
