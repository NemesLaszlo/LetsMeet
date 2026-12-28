using CommonLibraries;
using LetsMeet.Services.Moderation.Models;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Services.Moderation;

/// <summary>The table of the reports.</summary>
public interface IModerationDbContext : IDbContext
{
    DbSet<Report> Reports { get; }
}
