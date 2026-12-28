# Activities and time zones

An activity is something people do together: a concert, a dinner, a trip. It has a title, a description, a category, a place and a time. This page
explains what the host and the others can do with it, and how LetsMeet handles the time when people live in different time zones.

- [The life of an activity](#the-life-of-an-activity)
- [Join and leave](#join-and-leave)
- [Find activities](#find-activities)
- [Which time is shown](#which-time-is-shown)
- [When the clocks change](#when-the-clocks-change)
- [Settings](#settings)
- [Check that it works](#check-that-it-works)
- [In detail](#in-detail)

## The life of an activity

![An activity is planned, can be canceled and reactivated, and starts at its time](diagrams/activity-states.png)

Whoever creates an activity is its host, and goes to it from the beginning.

| | Before the start | When it is canceled | After the start |
|---|---|---|---|
| Change it (host) | yes | no, reactivate it first | no |
| Cancel or reactivate it (host) | yes | yes, until the start | no |
| Delete it (host, moderator) | yes | yes | yes |
| Join | yes | no | no |
| Leave | yes | yes | no |
| Write comments | yes | yes | yes |

**Cancel or delete?** Cancel it when it does not take place. The activity stays visible, everybody sees that it is off, and you can take it back.
Deleting removes it for good, with all comments. In both cases the others get a mail, when LetsMeet has a [mail server](Email.md).

A start in the past is refused.

## Join and leave

Click "Join" on the page of the activity, and you are on the list for everybody to see. "Leave" takes you off again. The host cannot leave. If the
host cannot come, they can cancel the activity, or say so in a comment.

There is no limit on how many people can join. If there are only ten seats, write it into the description.

People stay on the list when an activity is canceled. If the host reactivates it, nobody has to join again.

## Find activities

The list shows what is coming, grouped by day. Two things narrow it down:

| | Shows |
|---|---|
| All | every activity |
| Going | those you go to, your own included |
| Hosting | your own |
| A day in the calendar | everything from this day on, also a day in the past |

There are six categories: culture, drinks, film, food, music and travel.

## Which time is shown

Ben creates a walk in New York at 6 pm. Anna in Budapest opens the page. When does it begin for her?

The page shows both:

- **the time where the activity takes place**, 6 pm in New York, because this is what the clock on the wall there says,
- **below it Anna's own time**, midnight in Budapest, when it is another one.

So the host has to say in which time zone the activity takes place. The form suggests that of the browser. Change it when you plan something for a
trip.

In the list, activities are grouped by the day of the person who reads. For Anna, the walk is on the next day.

## When the clocks change

In many countries the clocks go forward in spring and back in autumn. This leads to two strange times:

| | Example, Budapest | What LetsMeet does |
|---|---|---|
| A time that does not exist | On the last Sunday in March, the clocks jump from 2:00 to 3:00. There is no 2:30 | refuses it, and the form says so |
| A time that exists twice | On the last Sunday in October, 2:30 comes twice | takes the first one, and the page says so |

An activity next month at 6 pm is at 6 pm, even if the clocks change in between.

## Settings

| Setting | Type | Default | Description |
|---|---|---|---|
| `ActivitySettings:MaxPerDay` | number | `10` | How many activities one person can create in a day, 1 to 100. Administrators can change it on the settings page, and it then applies within seconds |

```
ActivitySettings__MaxPerDay=20
```

## Check that it works

1. Create an activity for tomorrow and choose a time zone that is not yours. The page shows two times.
2. Look at it with a second account and join. Both people are on the list.
3. Cancel it. The second account cannot join any more, and sees that it is canceled.

## In detail

### What is stored

The start is stored in UTC, the time without a zone and without clock changes, together with the name of the zone, for example `America/New_York`. The
form sends the local time and the zone, and the server calculates the UTC time. It also sends the local time back, so the browser never has to
calculate it.

The names of the zones are those of the IANA time zone database, which is on nearly every computer. The server needs it: without it, the start stops
with a sentence. The list in the form comes from the server.

A government can change the rules of a time zone. When this happens after an activity was created, the stored moment stays the same, and the time on
the clock moves. The host has to correct it.

### Lengths and limits

| | |
|---|---|
| Title | 1 to 100 characters |
| Description | up to 4000 |
| City | up to 100 |
| Venue | up to 200 |
| Activities on one page of the list | 20 at a time |
| Activities in a day for one person | `ActivitySettings:MaxPerDay`. After that the answer is 429 `TooManyActivities` |

### Two things at the same moment

- The host edits the activity in one window and cancels it in another. The result is never an activity that is canceled and edited afterwards.
- Two edits: the later one stays.
- "Cancel" or "Join" is clicked twice. The second click changes nothing, and nobody gets two mails.
- Somebody joins while the host deletes the activity. They see that it is gone.

"Started" is decided by the clock of the server and not by that of the browser.

### Activities of somebody who is gone

When the account of the host is disabled, the activity is hidden and says "This activity is no longer available". When the account is deleted, the
activity is deleted too, and the others get a mail if it was still to come. See [Privacy](Privacy.md#when-an-account-is-deleted).
