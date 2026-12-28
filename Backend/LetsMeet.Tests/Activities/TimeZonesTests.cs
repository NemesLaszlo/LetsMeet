using CommonLibraries;
using LetsMeet.Common;
using LetsMeet.Services.Activities.Services;

namespace LetsMeet.Tests.Activities;

[Parallelizable(ParallelScope.All)]
public sealed class TimeZonesTests
{
    [TestCase("2027-06-18T18:00", "Europe/Budapest", "2027-06-18T16:00:00Z")]
    [TestCase("2027-01-18T18:00", "Europe/Budapest", "2027-01-18T17:00:00Z")]
    [TestCase("2027-06-18T18:00", "UTC", "2027-06-18T18:00:00Z")]
    [TestCase("2027-06-18T00:15", "Asia/Kolkata", "2027-06-17T18:45:00Z")]
    // The hour before and after the clocks go forward.
    [TestCase("2027-03-28T01:59", "Europe/Budapest", "2027-03-28T00:59:00Z")]
    [TestCase("2027-03-28T03:00", "Europe/Budapest", "2027-03-28T01:00:00Z")]
    // The hour that comes twice is the first one.
    [TestCase("2027-10-31T02:30", "Europe/Budapest", "2027-10-31T00:30:00Z")]
    [TestCase("2027-11-07T01:30", "America/New_York", "2027-11-07T05:30:00Z")]
    // Here they go back by half an hour only.
    [TestCase("2027-04-04T01:45", "Australia/Lord_Howe", "2027-04-03T14:45:00Z")]
    public void A_local_time_is_a_moment_and_reads_the_same_again(string local, string timeZone, string utc)
    {
        var moment = TimeZones.ToUtc(local, timeZone);
        Assert.That((moment, moment.Kind), Is.EqualTo((DateTimeOffset.Parse(utc).UtcDateTime, DateTimeKind.Utc)));
        Assert.That(TimeZones.ToLocal(moment, timeZone), Is.EqualTo(local));
    }

    [TestCase("2027-03-28T02:00", "Europe/Budapest")]
    [TestCase("2027-03-28T02:30", "Europe/Budapest")]
    [TestCase("2027-03-14T02:30", "America/New_York")]
    [TestCase("2027-02-30T12:00", "Europe/Budapest")]
    [TestCase("2027-06-18T24:00", "Europe/Budapest")]
    public void A_time_that_no_clock_shows_is_refused(string local, string timeZone) =>
        Assert.That(codeOf(local, timeZone), Is.EqualTo(ErrorCode.InvalidLocalTime));

    [TestCase("Nowhere/City")]
    [TestCase("europe/budapest")]
    [TestCase("Central Europe Standard Time")] // the name on Windows, which no browser knows
    [TestCase("../zoneinfo/Europe/Budapest")]
    [TestCase("/etc/localtime")]
    [TestCase(" ")]
    public void A_name_that_is_not_in_the_list_is_refused(string timeZone) =>
        Assert.That(codeOf("2027-06-18T18:00", timeZone), Is.EqualTo(ErrorCode.InvalidTimeZone));

    [Test]
    public void The_ends_of_the_calendar_break_nothing() => Assert.Multiple(() =>
    {
        Assert.That(() => TimeZones.ToUtc("0001-01-01T00:00", "Asia/Tokyo"), Throws.Nothing);
        Assert.That(() => TimeZones.ToUtc("9999-12-31T23:59", "America/New_York"), Throws.Nothing);
    });

    [Test]
    public void Every_name_that_can_be_chosen_is_taken()
    {
        Assert.That(TimeZones.Names, Has.Count.GreaterThan(100).And.Ordered.Using((IComparer<string>)StringComparer.Ordinal).And.Unique);
        Assert.That(TimeZones.Names, Does.Contain("Europe/Budapest").And.Contain("America/New_York"));
        Assert.That(TimeZones.Names.Where(name => TimeZones.ToLocal(TimeZones.ToUtc("2027-06-18T18:00", name), name) != "2027-06-18T18:00"), Is.Empty);
    }

    private static object? codeOf(string local, string timeZone) =>
        ((AppException<ErrorCode>)Assert.Catch<AppException>(() => TimeZones.ToUtc(local, timeZone))!).Error;
}
