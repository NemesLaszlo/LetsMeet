# Architecture

LetsMeet is one application. It serves the pages, answers the requests of the browser, sends the live comments and does the work in the background. It
needs no other program to start: the data goes into a file, the photos into a folder. For more people you give it a database server, Redis and a file
store, and let several copies of it run side by side.

- [The parts](#the-parts)
- [The data](#the-data)
- [What is stored where](#what-is-stored-where)
- [When something is away](#when-something-is-away)
- [In detail](#in-detail)

## The parts

![The parts of LetsMeet and what they use](diagrams/architecture.png)

The pages are a React application that runs in the browser. They talk to the backend, which is built with ASP.NET Core on .NET 10. The backend is one
program made of parts, and each part has its own folder below `Backend/`:

| Part | What it does | Folder |
|---|---|---|
| Members | the page of a member, followers, photos, the download of one's own data | `Services.Members` |
| Activities | activities, who goes, time zones | `Services.Activities` |
| Comments | comments and the live connection | `Services.Comments` |
| Moderation | reports, and what moderators do | `Services.Moderation` |
| Email | the mails, and the job that sends them | `Services.Email` |
| File storage | the way to the store for photos and the logo | `Services.FileStorage` |
| App | health checks, version, the claims of the jobs | `Services.App` |
| Demo data | invented people and activities | `Services.DemoData` |
| Database | the tables of all parts, and how they are created | `Database` |
| Common | what all parts share: errors, settings, rules | `Common` |
| Host | puts the parts together and starts them | `LetsMeet` |

Accounts and administration come from [CommonLibraries](https://github.com/NemesLaszlo/CommonLibraries), a set of libraries that LetsMeet shares with
other applications. They bring the sign-in, the users, the audit, the log files, the status and the settings page. The stores in the cloud are reached
through [Cloud.File.Storage.Manager](https://github.com/NemesLaszlo/Cloud.File.Storage.Manager).

**Who uses whom.** The arrows go one way: Moderation uses Comments, Comments uses Activities, Activities uses Members. The members know nothing about
reports. This keeps a change in one part from spreading to the others.

**One rule for who is visible.** Whether a member can be seen is decided in one place, and every list, page, photo and live connection asks there. So
a disabled account cannot disappear in one list and stay in another.

## The data

![The tables and how they belong together](diagrams/data-model.png)

The fork of a line is at the side that can have many. An activity has many comments, and a comment belongs to one activity. Two lines to one table
mean two people: who follows and who is followed, who reports and who is reported.

The account is in the middle, and it is all a member needs. The row in `Member` appears only when somebody writes a text, chooses a main photo or
switches the mails off. So somebody who comes in from the company directory for the first time is a full member at once.

## What is stored where

| What | Where | Without a setting |
|---|---|---|
| Activities, comments, members, accounts, sessions, mails that wait | database | SQLite, the file `database.db` in the data folder |
| Photos and the logo | file store | the folder `FileStorage` in the data folder |
| Copies for speed | cache | the memory of the server |
| Log files | log folder | the folder `Logs` in the data folder |
| Settings | `appsettings.json` and environment variables. Some can be changed on the settings page and are then in the database | the values in the file |

Files are never in the database, and nobody reads the store directly. Every file goes through the application, which checks who is asking.

A backup needs the database and the file store, see [Databases](Databases.md#what-to-save), and your settings. The cache fills itself again.

## When something is away

| Away | What still works | What does not |
|---|---|---|
| Live connection of a browser | everything. The page asks for new comments every 5 seconds | comments at once |
| Redis | everything. Comments on other servers come up to half a minute late | the cache, news between the servers |
| File store | everything without photos | photos |
| Mail server | everything else. Mails about activities wait | mails |
| Company directory, or a provider | everybody who is signed in, and the other ways to sign in | new sign-ins that way |
| Database | nothing | everything |

`/health/ready` says whether a proxy should send requests to a server. It answers 200 as long as the database answers. When the cache or the file
store is away, the answer says so but stays 200. All servers would report it at the same time, and then none would be left. `/health/live` only says
that the program runs.

What changes with more than one server is on [Several servers](Several-Servers.md).

## In detail

### Start

The host reads the settings, checks them, updates the tables, adds the settings that were changed on the page, and only then takes requests. When a
setting is wrong or two contradict each other, it stops with a sentence that names the setting.

When several servers start at once, one of them takes a lock and updates the tables. The others wait and then find nothing to do.

### Tables

| Table | Holds |
|---|---|
| `Member` | the text about oneself, the mail switch, the main photo |
| `Activity` | title, description, category, city, venue, start and time zone, canceled or not, the number of the last comment event |
| `Attendance` | who goes to which activity. The host has a row too |
| `Follow` | who follows whom |
| `Photo` | size and date. The files are in the store |
| `Comment` | text, author and number. A removed one stays as an empty row, so that browsers can learn that it is gone |
| `Report` | what was reported, why, open or closed, and how it ended |
| `OutgoingMail` | mails about activities that are not sent yet |
| `FileCleanup` | folders in the file store that have to be deleted |
| `JobRun` | when each job was last claimed |

CommonLibraries adds tables for accounts (`Account`, `AccountLogin`, `AccountPermission`, `AccountSession`, `AccountToken`, `AccountState`,
`AccountProtectionKey`, `AccountAttempt`) and for administration (`AuditEntries`, `ApiErrors`, `StoredSettings`).

Ids are version 7 UUIDs, which sort by the time they were made. The id of a comment is made by the browser, see
[Why no comment is there twice](Live-Comments.md#why-no-comment-is-there-twice). Times are UTC. How many people go to an
activity is counted when somebody asks and never stored, so the number is never wrong.

### Rules for four databases

SQLite, PostgreSQL, SQL Server and MySQL behave differently in small things. These rules keep LetsMeet the same on all of them:

- Two things at the same moment are decided by the database, with unique keys and with updates that have a condition ("cancel it, if it has not
  started"). The code never reads a value, thinks about it and writes it back.
- No rule depends on upper and lower case or on accents in the database. LetsMeet compares names itself.
- Every sorted list ends with the id, so its order is the same each time.
- Each table change comes with a migration for all four.

### Pages

The pages are built with React, TypeScript and Mantine. The part that talks to the API is generated from the description of the API and not written by
hand, so the two cannot drift apart without notice.
