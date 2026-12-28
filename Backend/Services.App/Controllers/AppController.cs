using System.Reflection;
using LetsMeet.Common.Settings;
using LetsMeet.Services.App.Models.DTOs;
using LetsMeet.Services.Email.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace LetsMeet.Services.App.Controllers;

/// <summary>What the frontend asks before anybody has logged in.</summary>
[ApiController]
[Route("api/app")]
public class AppController(IOptionsMonitor<CommentSettings> comments, IOptionsMonitor<PhotoSettings> photos, IOptionsMonitor<DemoDataSettings> demoData,
    IEmailSender mail) : ControllerBase
{
    // "2.0.0+<commit>" as the build writes it.
    private static readonly string version = typeof(AppController).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[0];

    /// <summary>The name and the version of the application, and what the server allows.</summary>
    [HttpGet, AllowAnonymous]
    public AppInfoDTO GetInfo() => new()
    {
        Name = ApplicationInfo.Name,
        Logo = ApplicationInfo.LogoUrl,
        Links = new() { Privacy = ApplicationInfo.PrivacyUrl, Terms = ApplicationInfo.TermsUrl, Contact = ApplicationInfo.ContactUrl },
        Version = version,
        Demo = demoData.CurrentValue.Enabled,
        Mail = mail.IsEnabled,
        Comments = new() { Transports = comments.CurrentValue.Transports.GetEnabled() },
        Photos = new() { MaxUploadBytes = photos.CurrentValue.GetMaxUploadBytes(), MaxPhotos = photos.CurrentValue.MaxPhotosPerMember }
    };
}
