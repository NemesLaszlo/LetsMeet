using System.Text.Json.Serialization;
using LetsMeet.Common.Services.OwnData;
using LetsMeet.Common.Settings;
using LetsMeet.Services.Comments.Hubs;
using LetsMeet.Services.Comments.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace LetsMeet.Services.Comments;

public static class StartupExtensions
{
    /// <summary>Registers the comments and the hub that sends new ones to the browsers. Needs the activities.</summary>
    /// <typeparam name="TDb">The context of the application.</typeparam>
    /// <param name="services">The services.</param>
    /// <param name="configuration">With the section <c>CacheSettings</c>: servers that share a Redis also send through it.</param>
    public static IServiceCollection AddComments<TDb>(this IServiceCollection services, IConfiguration configuration) where TDb : ICommentsDbContext
    {
        // The tables
        services.AddScoped<ICommentsDbContext>(s => s.GetRequiredService<TDb>());

        // The comments, and what tells the open pages about them
        services.AddScoped<ICommentService, CommentService>();
        services.AddScoped<ICommentRemoval, CommentRemoval>();
        services.AddSingleton<ICommentSender, CommentSender>();

        // The part of the comments in the download of one's own data
        services.AddScoped<IOwnDataPart, OwnDataPart>();

        // The hub
        var signalR = services.AddSignalR()
            .AddHubOptions<CommentsHub>(options => options.MaximumReceiveMessageSize = CommentLimits.MaxHubMessageSize)
            .AddJsonProtocol(json => json.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter(null, allowIntegerValues: false)));

        // A comment that arrives at one server has to reach the browsers of all others.
        if (string.Equals(configuration["CacheSettings:Type"], "Redis", StringComparison.OrdinalIgnoreCase))
        {
            var redis = configuration.GetSection("CacheSettings:RedisCacheSettings");
            signalR.AddStackExchangeRedis(redis["Configuration"]!, options =>
            {
                // Installations that share a Redis would otherwise hear each other.
                options.Configuration.ChannelPrefix = RedisChannel.Literal($"{redis["InstanceName"]}signalr");
                // Without this a server that starts while Redis is away would never connect to it.
                options.Configuration.AbortOnConnectFail = false;
            });
        }

        return services;
    }

    /// <summary>Opens <see cref="CommentsHub"/> for the transports that are on in the settings.</summary>
    public static void MapCommentsHub(this IEndpointRouteBuilder app)
    {
        var enabled = app.ServiceProvider.GetRequiredService<IOptions<CommentSettings>>().Value.Transports.GetEnabled();
        app.MapHub<CommentsHub>(CommentsHub.Path, options => options.Transports = enabled.Aggregate(HttpTransportType.None, (all, one) => all | typeOf(one)));
    }

    private static HttpTransportType typeOf(CommentTransport transport) => transport switch
    {
        CommentTransport.WebSockets => HttpTransportType.WebSockets,
        CommentTransport.ServerSentEvents => HttpTransportType.ServerSentEvents,
        CommentTransport.LongPolling => HttpTransportType.LongPolling,
        _ => throw new ArgumentOutOfRangeException(nameof(transport), transport, null)
    };
}
