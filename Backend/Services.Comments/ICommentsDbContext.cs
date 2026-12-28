using CommonLibraries;
using LetsMeet.Services.Comments.Models;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Services.Comments;

/// <summary>The table of the comments.</summary>
public interface ICommentsDbContext : IDbContext
{
    DbSet<Comment> Comments { get; }
}
