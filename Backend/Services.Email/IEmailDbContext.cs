using CommonLibraries;
using LetsMeet.Services.Email.Models;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Services.Email;

/// <summary>The table of the mails that wait.</summary>
public interface IEmailDbContext : IDbContext
{
    DbSet<OutgoingMail> OutgoingMails { get; }
}
