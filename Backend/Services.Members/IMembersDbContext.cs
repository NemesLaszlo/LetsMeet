using CommonLibraries;
using LetsMeet.Services.Members.Models.Follows;
using LetsMeet.Services.Members.Models.Members;
using LetsMeet.Services.Members.Models.Photos;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Services.Members;

/// <summary>The tables of the members, their followers and their photos.</summary>
public interface IMembersDbContext : IDbContext
{
    DbSet<Member> Members { get; }

    DbSet<Follow> Follows { get; }

    DbSet<Photo> Photos { get; }

    DbSet<FileCleanup> FileCleanups { get; }
}
