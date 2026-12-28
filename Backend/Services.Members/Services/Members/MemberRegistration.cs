using LetsMeet.Common.Services.Members;
using Microsoft.Extensions.DependencyInjection;

namespace LetsMeet.Services.Members.Services.Members;

internal static class MemberRegistration
{
    /// <summary>Registers the pages of the members, and the rules for who sees whom and who gets mails.</summary>
    public static IServiceCollection AddMemberPages(this IServiceCollection services) =>
        services.AddScoped<IMemberVisibility, MemberVisibility>()
            .AddScoped<IMailAddressQuery, MailAddressQuery>()
            .AddScoped<IMemberService, MemberService>();
}
