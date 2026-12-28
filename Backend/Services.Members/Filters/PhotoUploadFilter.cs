using LetsMeet.Common;
using LetsMeet.Common.Authorization;
using LetsMeet.Common.Settings;
using LetsMeet.Services.Members.Services.Photos;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;

namespace LetsMeet.Services.Members.Filters;

/// <summary>
/// Refuses an upload before its body is read, when the member has no room for it or when it is too large. An action gets its file only after
/// all of it has arrived.
/// </summary>
internal sealed class PhotoUploadFilter(IPhotoService photos, IOptionsMonitor<PhotoSettings> settings) : IAsyncResourceFilter
{
    // A form has some lines around the file.
    private const int FormBytes = 64 * 1024;

    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        var http = context.HttpContext;
        var limit = settings.CurrentValue.GetMaxUploadBytes() + FormBytes;

        await photos.CheckRoomAsync(http.User.GetAccountId(), http.RequestAborted);

        // Here and not with [RequestSizeLimit]: after that one, the server closes the connection while the browser still sends, and the person
        // reads that the network is broken and not that the file is too large.
        if (http.Request.ContentLength > limit)
            throw Errors.PhotoTooLarge();

        // A request that does not say how large it is can only be cut off. For all others this raises the limit of the server, which does not
        // know the setting.
        if (http.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } server)
            server.MaxRequestBodySize = limit;
        http.Features.Set<IFormFeature>(new FormFeature(http.Request, new FormOptions { MultipartBodyLengthLimit = limit }));

        if (http.Request.HasFormContentType)
            await readFormAsync(http);

        await next();
    }

    // MVC would do this next, but it turns every problem into the same "invalid input". It takes the form from here.
    private static async Task readFormAsync(HttpContext http)
    {
        try
        {
            await http.Request.ReadFormAsync(http.RequestAborted);
        }
        catch (BadHttpRequestException ex) when (ex.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            throw Errors.PhotoTooLarge();
        }
        catch (InvalidDataException)
        {
            throw Errors.InvalidInput("The form cannot be read.");
        }
    }
}
