# Permissions

Everybody in LetsMeet can create activities, join them and write comments. A few people do more, because somebody has to look after the reports, the
accounts and the installation. This page says who can do what, and how to give somebody a permission.

- [How it works](#how-it-works)
- [The permissions](#the-permissions)
- [Who can do what](#who-can-do-what)
- [Common setups](#common-setups)
- [Give and take permissions](#give-and-take-permissions)
- [The first administrator, and the last one](#the-first-administrator-and-the-last-one)
- [Disable or delete an account](#disable-or-delete-an-account)
- [Help with a forgotten password](#help-with-a-forgotten-password)
- [Check that it works](#check-that-it-works)
- [In detail](#in-detail)

## How it works

![What each permission of LetsMeet includes](diagrams/permissions.png)

A permission is the right to do one kind of work, for example to read the audit, the list of who changed what. An account can hold several of them.
An administrator gives them on the page Administration > Users.

**A permission can include others.** An arrow in the picture means "includes". "Manage users" includes "See users", so whoever can disable an
account also sees the list of accounts, and nobody has to give both.

**Everybody who is signed in has "Basic access".** Nobody gives it, and nobody can take it away. It is enough for activities, comments, photos and
following people.

**"Administrator" includes all others,** also those that a later version brings. When this wiki says "an administrator", it means somebody who holds
this permission.

**The host is something else.** Whoever creates an activity is its host and decides about this activity only. Nobody gives this, and it is not on
the page Users.

## The permissions

Each permission has two names. People see the first one on the page Users. The second one, such as `AuditReader`, is for the settings, the API, the
database and the source code.

| Name on the page Users | Permission | Includes | What it allows | Opens in the menu |
|---|---|---|---|---|
| Basic access | `Public` | | sign in, use every page that needs nothing else | Activities, My page, Account |
| See users | `UserReader` | Basic access | see all accounts with user name and email address, what they may do, and whether they are disabled | Administration > Users |
| Manage users | `UserAdmin` | See users | disable, enable and delete accounts, and make links for a new password. Only for accounts that hold nothing but "Basic access" | buttons on the page Users |
| Audit | `AuditReader` | Basic access | read and export who changed what | Administration > Audit |
| API errors | `ErrorAuditReader` | Basic access | read and export the requests that failed | Administration > API errors |
| Log files | `LogFilesReader` | Basic access | read, search and download the log files | Administration > Log files |
| Status | `StatusReader` | Basic access | see whether the server and what it needs are working | Administration > Status |
| Moderator | `Moderator` | Basic access | settle reports, delete activities, comments and photos, clear the text on a member's page | Moderation |
| Administrator | `SuperAdmin` | all | everything. Only this one gives and takes permissions and changes the settings | everything, and Administration > Settings |

The menu shows only what you can open. If you have the address of another page, it says "You may not open this". The addresses of the API are
[below](#what-the-addresses-need).

**API errors and log files belong together.** An entry on the page API errors can show the log lines of the same request. They come from the log
files, so they need the permission "Log files" as well.

## Who can do what

Activities and people:

| | Basic access | Host of the activity | Moderator | Administrator |
|---|---|---|---|---|
| See activities, members, photos and comments | yes | yes | yes | yes |
| Create an activity, join, write comments, follow | yes | yes | yes | yes |
| Report something | yes | yes | yes | yes |
| Change, cancel or reactivate an activity | | yes | | |
| Delete an activity | | yes | yes | yes |
| Remove a comment | their own | all on this activity | yes | yes |
| Delete a photo | their own | their own | yes | yes |
| Clear the text on somebody's page | their own | their own | yes | yes |
| See reports and close them | | | yes | yes |

Not even an administrator can change somebody else's activity, only delete it. And "Moderator" alone cannot disable an account. If somebody should
go, a moderator tells a person with "Manage users".

Accounts and servers:

| | See users | Manage users | Audit | API errors | Log files | Status | Administrator |
|---|---|---|---|---|---|---|---|
| See accounts and their permissions | yes | yes | | | | | yes |
| Disable, enable or delete the account of a member | | yes | | | | | yes |
| Make a link for a new password of a member | | yes | | | | | yes |
| Do this to somebody who holds more than "Basic access" | | | | | | | yes |
| Give and take permissions | | | | | | | yes |
| Read and export the audit | | | yes | | | | yes |
| Read and export API errors | | | | yes | | | yes |
| Read and download log files | | | | | yes | | yes |
| See the status | | | | | | yes | yes |
| Change the settings, the name and the logo | | | | | | | yes |

What these people see of a person is on [Privacy](Privacy.md#what-administrators-see).

## Common setups

| You want somebody to | Give |
|---|---|
| Look after reports, and nothing else | Moderator |
| Help people who cannot sign in, and disable the accounts of people who left | Manage users |
| Do both | Moderator and Manage users |
| Only read the audit, for example for a yearly check | Audit |
| Find out why something fails | API errors, Log files and Status |
| Stand in for you | Administrator |

With a few people, one or two administrators are enough, and nobody else needs a permission.

## Give and take permissions

1. The person needs an account first. They sign in once, whichever way they take.
2. Open **Administration > Users**, look for them by name and choose "Permissions".
3. Tick what they need, and save.

Every permission has a row with its name and a sentence about what it allows. When you tick one, those that it includes are ticked too. When you
untick one, those that include it are unticked, because they would give it back.

Only administrators can do this. It counts from the next click of the person, without a new sign-in. The menu may show the old state until they load
the page again.

Give people only what they need. If a password is stolen one day, less can happen with it.

**With a company directory,** a group can decide instead. Everybody in the group "LetsMeet Moderators" is a moderator then, and nobody has to do
anything in LetsMeet. See [Company directory](Sign-In.md#company-directory-active-directory-or-ldap).

## The first administrator, and the last one

**The first account** of a new installation gets "Administrator", because somebody has to be able to give the first permissions. See
[First start](First-Start.md).

**The last administrator stays.** LetsMeet refuses to take the permission from them, to disable them or to delete them. Otherwise nobody could give
permissions any more. Have at least two administrators, so that one is left when the other is ill or has forgotten the password.

**If nobody can sign in as administrator any more,** somebody with access to the server runs the command
[`accounts make-admin`](Command-Line.md#a-lost-administrator) with the user name of an account. This account is an administrator from then on.

When two administrators remove each other at the same moment, on two servers, one of them stays.

## Disable or delete an account

This needs "Manage users", and "Administrator" when the account holds more than "Basic access".

| | Disable | Delete |
|---|---|---|
| The person can sign in | no | no. They can create a new, empty account, if registration is open |
| Their page, photos, activities and comments | hidden from everybody, and kept | deleted |
| People who wanted to go to their activities | get no mail; the activity says that it is no longer available | get a mail for each activity that was still to come |
| Can be undone | yes, everything is back | no |

Disable an account when you need time to decide. If this person hosts activities that others look forward to, think of telling them.

What exactly is deleted is on [Privacy](Privacy.md#when-an-account-is-deleted).

## Help with a forgotten password

With a [mail server](Email.md), people help themselves with "Forgot your password?" on the sign-in page.

Without one, open **Administration > Users**, choose the person and create a reset link. This needs "Manage users". Give the link to them in a safe
way, best in person or by phone: whoever has it can set the password. It works once and for one hour. You do not see the old password, and nobody
does.

For accounts from the company directory, Microsoft, Google or Okta, the password is changed there.

## Check that it works

Sign in as the person, or ask them. A moderator sees "Moderation" at the top of the page, on a phone in the menu behind their picture. Whoever can
open a page of the administration sees "Administration" in that menu, with only the pages from the table above.

## In detail

### How a request is checked

![A request needs a session and the permission of its address; some have a rule of their own](diagrams/permission-check.png)

Each address names the one permission that it needs. Who holds it, directly or through another one, gets in. The menu only hides what somebody
cannot open. The server decides, and it decides again at every request.

| Answer | Meaning |
|---|---|
| 401 | There is no session, or it has ended. The page asks for a sign-in |
| 403 | You are signed in, and you may not do this |

**Rules of their own.** Some addresses also look at the person or the thing: only the host can change an activity, and only an administrator can
disable somebody who holds more than "Basic access". That is a 403 too. What belongs to a disabled account answers 404, as if it did not exist.

A request that changes something also gets 403 when it comes from a page of another website, whatever the person may do.

### What the addresses need

| Method and path | Permission |
|---|---|
| Activities, comments, members, photos, POST `/api/reports`, and the live connection at `/hubs/comments` | `Public` |
| DELETE `/api/activities/{id}` | `Public` for the host, `Moderator` for others |
| DELETE `/api/activities/{id}/comments/{commentId}` | `Public` for the author and the host, `Moderator` for others |
| DELETE `/api/photos/{id}` | `Public` for the owner, `Moderator` for others |
| GET `/api/moderation/summary`, `/api/moderation/reports`, `/api/moderation/reports/{id}` | `Moderator` |
| POST `/api/moderation/reports/{id}/close`, DELETE `/api/moderation/members/{id}/bio` | `Moderator` |
| GET `/api/account/users`, `/api/account/permissions` | `UserReader` |
| PUT `/api/account/users/{id}/disabled`, POST `/api/account/users/{id}/reset-link`, DELETE `/api/account/users/{id}` | `UserAdmin` |
| PUT `/api/account/users/{id}/permissions` | `SuperAdmin` |
| GET `/api/administration/audit`, and everything below it | `AuditReader` |
| GET `/api/administration/api-errors`, and everything below it | `ErrorAuditReader` |
| GET `/api/administration/log-files`, and everything below it | `LogFilesReader` |
| GET `/api/administration/status` | `StatusReader` |
| GET, PUT `/api/administration/settings`; PUT, DELETE `/api/administration/settings/logo` | `SuperAdmin` |

GET `/api/account/me` tells the pages what the person holds, with everything that is included. GET `/api/account/permissions` lists all permissions,
each with what it includes. PUT `/api/account/users/{id}/permissions` replaces the whole list of an account. What another one of the list includes
is not stored. All addresses with their input are on [API](API.md).

### Whose accounts "Manage users" reaches

Only those that hold nothing but "Basic access". For all others it takes an administrator. Whoever makes a link for a new password can use it and
sign in as that person. With a link for an administrator, somebody with "Manage users" could become one.

### How fast a change applies

The server reads the permissions from the database at every request, so a change counts at the next one, on every server. An open live connection
keeps the permissions from its start. When its person loses one, LetsMeet closes it within 30 seconds (`LoginSettings:SessionCheckInterval`), and
the browser connects again. Disabling an account and a new password end the sessions on every server within the same time.

### What is written down

The audit has an entry for each new, disabled, enabled and deleted account, for each permission that was given or taken, and for each reset link,
with the account that did it. Ordinary sign-ins are not in it. The entries of moderators are on [Moderation](Moderation.md#what-is-written-down).

### Where a permission comes from

LetsMeet remembers for each permission who gave it: an administrator, the settings (`AdminUsers`) or a group of the company directory
(`PermissionGroups`). When somebody leaves the group, only the permission from the group goes. One that an administrator gave stays until an
administrator takes it.

### Disabled in the directory only

When a person leaves the company and is disabled in the directory, they can no longer sign in, and open pages end within 15 minutes
(`LoginSettings:Directory:RecheckInterval`). Their account in LetsMeet is not disabled by this. Their page and their activities stay until somebody
with "Manage users" does something, see [When somebody leaves](Use-Inside-a-Company.md#when-somebody-leaves).

### Add a permission of your own

For example `RoomAdmin`, for somebody who looks after a list of rooms for activities. It takes three steps in the source code.

1. **The value**, in `Backend/Common/Authorization/Permission.cs`, with a comment that says what it allows. Its place in the enum is its place in
   lists. Nothing else depends on it.

   ```csharp
   /// <summary>The page Rooms: the rooms that people can choose for an activity.</summary>
   RoomAdmin,
   ```

2. **Its line in the table of what includes what**, in `Backend/Common/Authorization/PermissionTree.cs`. Name only those that it includes directly.
   They can be any of the others. `SuperAdmin` has no line, because it includes the new one by itself.

   ```csharp
   [Permission.RoomAdmin] = [Permission.Public],
   ```

3. **Its name and its sentence** for the page Users, in `Frontend/src/shared/permissions/texts.ts`.

   ```ts
   RoomAdmin: {
     group: 'activities',
     name: 'Manage rooms',
     allows: 'Edit the list of rooms for activities.',
   },
   ```

Then name it where it is needed:

```csharp
[Authorize(nameof(Permission.RoomAdmin))]
```

A page of its own is one more entry in `Frontend/src/app/navigation.ts`, with its permission. Its route names the same one.

The rest follows: the row on the page Users, the check of every request, the answer of GET `/api/account/permissions` and the entries in the audit,
and `LoginSettings:Directory:PermissionGroups` accepts it. The database needs no migration, because it holds the names as text. A test fails when a
permission has no name or no sentence for the page Users. Another one compares every address with a list of what it needs, so add new addresses
there.

**Mistakes stop the start**, each with a sentence that says what to do: a value without a line in the table, permissions that include each other in
a circle, or a line for `SuperAdmin`.

**Renaming or removing one** takes it away from everybody who holds it, because the database still has the old name. A name that LetsMeet does not
know gives nothing, and the log has one warning about it. When you rename one, change the stored names in a migration of the same version.
