using CommonLibraries;
using LetsMeet.Services.Activities.Models;
using Microsoft.EntityFrameworkCore;

namespace LetsMeet.Services.Activities;

/// <summary>The tables of the activities and of those who attend them.</summary>
public interface IActivitiesDbContext : IDbContext
{
    DbSet<Activity> Activities { get; }

    DbSet<Attendance> Attendances { get; }
}
