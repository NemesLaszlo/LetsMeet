# API

The pages of LetsMeet talk to the server through an API, a set of addresses that answer with data and not with pages. You can use the same addresses,
for example for a script or a screen in the lobby. This page lists them.

- [Look at it](#look-at-it)
- [A first request](#a-first-request)
- [Rules for all addresses](#rules-for-all-addresses)
- [Activities](#activities)
- [Comments](#comments)
- [Members and photos](#members-and-photos)
- [Reports and moderation](#reports-and-moderation)
- [The application](#the-application)
- [Accounts](#accounts)
- [Administration](#administration)
- [In detail](#in-detail)

## Look at it

Start LetsMeet from the source code with `dotnet run --project LetsMeet` in the folder `Backend/`, and open `http://localhost:5300/swagger`. You see
every address with its input and its answers, and can try them. The same as a file is at `/openapi`. Both exist only in the environment `Development`.

## A first request

There are no API keys. A script signs in like a person and keeps the cookie. Give it an account of its own, with a name that says what it is.

```bash
# Sign in, and keep the cookie in a file
curl -c cookies.txt -H "Content-Type: application/json" -H "Origin: http://localhost:5300" \
  -d '{ "userName": "lobby-screen", "password": "..." }' http://localhost:5300/api/account/login

# What is coming
curl -b cookies.txt "http://localhost:5300/api/activities?filter=All&count=20"
```

The header `Origin` with the address of LetsMeet is needed for the sign-in and for each request that changes something, see
[Requests from other websites](Security.md#requests-from-other-websites).

The file `cookies.txt` lets whoever has it use this account. Delete it when you are done.

## Rules for all addresses

- All addresses begin with `/api`. Input and answers are JSON with names in camel case. Choices are texts, such as `"category": "Food"`.
- Times are UTC and end with `Z`. The start of an activity also comes as the local time with its zone.
- Every address needs a session, except those marked "everybody". "Member" is everybody who is signed in. A name such as `Moderator` is a permission
  that the account needs, see [Permissions](Permissions.md).
- What belongs to a disabled account answers 404.

An error has a status and a body with a code, a message and sometimes details. Use the code, and not the message, to tell errors apart.

| Status | Meaning |
|---|---|
| 400 | Something in the input is wrong. With the code `InvalidInput`, the details name the fields. A wrong password is a 400 too |
| 401 | There is no session, or it has ended. It never means anything else |
| 403 | You may not do this, or the request came from another website |
| 404 | There is no such thing, or you may not see it |
| 409 | It does not fit to how things are now, for example joining an activity that is canceled |
| 413 | The file is too large |
| 429 | Too many in a short time. The header `Retry-After` says how many seconds to wait |

## Activities

| Method and path | Who | What | Errors |
|---|---|---|---|
| GET `/activities` | member | the list. `filter` is `All`, `Going` or `Hosting`, `from` a time, `count` up to 50, `cursor` from the last answer | |
| GET `/activities/{id}` | member | one activity | 404 `ActivityNotFound` |
| GET `/activities/{id}/attendees` | member | who goes, host first. `offset`, `count` | 404 |
| POST `/activities` | member | creates one: `title`, `description`, `category`, `city`, `venue`, `startsAtLocal`, `timeZone` | 400 `InvalidTimeZone`, `InvalidLocalTime`, `StartInPast`; 429 `TooManyActivities` |
| PUT `/activities/{id}` | host | changes it, with the same fields | 403 `NotHost`; 404; 409 `ActivityCanceled`, `ActivityStarted` |
| POST `/activities/{id}/cancel`, `/reactivate` | host | cancels it, or takes that back | 403; 404; 409 `ActivityStarted` |
| DELETE `/activities/{id}` | host, `Moderator` | deletes it | 403; 404 |
| PUT `/activities/{id}/attendance` | member | joins | 404; 409 `ActivityCanceled`, `ActivityStarted` |
| DELETE `/activities/{id}/attendance` | member | leaves | 404; 409 `HostCannotLeave`, `ActivityStarted` |

`startsAtLocal` has the form `2027-06-18T18:00`, and `timeZone` is a name such as `America/New_York`.

## Comments

| Method and path | Who | What | Errors |
|---|---|---|---|
| GET `/activities/{id}/comments` | member | the newest 50, or `count` up to 100. Older ones with `before` | 404 |
| GET `/activities/{id}/comments/changes` | member | what was added and removed after the number `after` | 404 |
| POST `/activities/{id}/comments` | member | writes one: `id` (a UUID that you make) and `body` | 404; 409 `CommentIdTaken`; 429 `TooManyComments` |
| DELETE `/activities/{id}/comments/{commentId}` | author, host, `Moderator` | removes one | 403; 404 `CommentNotFound` |

The live connection is at `/hubs/comments`. How it works together with these addresses is on [Live comments](Live-Comments.md#in-detail).

## Members and photos

| Method and path | Who | What | Errors |
|---|---|---|---|
| GET `/members/{id}` | member | the page of a member | 404 `MemberNotFound` |
| GET, PUT `/members/me` | member | your own page. PUT with `bio` and `notifyByEmail` | |
| GET `/members/me/export` | member | your data as a ZIP file | |
| GET `/members/{id}/activities` | member | `kind` is `Upcoming`, `Past` or `Hosting`, with `cursor` and `count` | 404 |
| GET `/members/{id}/followers`, `/following` | member | `offset`, `count` | 404 |
| PUT, DELETE `/members/{id}/follow` | member | follows, or stops it | 400 `CannotFollowSelf`; 404 |
| POST `/photos` | member | adds a photo, as a form with `file`, `cropX`, `cropY`, `cropSize` | see [Photos](Photos.md#what-the-server-checks) |
| PUT `/photos/{id}/main` | owner | makes it the main photo | 404 `PhotoNotFound` |
| DELETE `/photos/{id}` | owner, `Moderator` | deletes it | 404 |
| GET `/photos/{id}/{size}` | member | the picture, `thumb` or `full` | 404 |

Members are addressed by their id and never by their name, because a name can change.

## Reports and moderation

| Method and path | Who | What | Errors |
|---|---|---|---|
| POST `/reports` | member | reports something: `kind` (`Activity`, `Comment`, `Photo`, `Member`), `targetId`, `reason` (`Spam`, `Harassment`, `Inappropriate`, `Other`), `text` | 400 `CannotReportOwn`; 404 `ReportTargetNotFound`; 429 `TooManyReports` |
| GET `/moderation/summary` | `Moderator` | how many reports are open | |
| GET `/moderation/reports` | `Moderator` | the reports. `state` is `Open` or `Closed`, with `offset` and `count` | |
| GET `/moderation/reports/{id}` | `Moderator` | one report, with what the thing says now | 404 `ReportNotFound` |
| POST `/moderation/reports/{id}/close` | `Moderator` | closes it: `resolution` is `Dismissed`, `Handled` or `Removed` | 400 for `Removed` on a member; 404; 409 `ReportAlreadyClosed` |
| DELETE `/moderation/members/{id}/bio` | `Moderator` | clears the text on a page | 404 |

## The application

| Method and path | Who | What |
|---|---|---|
| GET `/app` | everybody | name, logo, links, version, whether there is demo data and mail, the transports for comments, the limits for photos |
| GET `/app/time-zones` | member | the names of the time zones |

Without `/api` in front, `/health/live` and `/health/ready` are for a proxy or a platform.

## Accounts

All of them begin with `/api/account`.

| Method and path | Who | What |
|---|---|---|
| GET `/methods` | everybody | the ways to sign in, whether registration is open, and whether the first administrator is missing |
| POST `/setup` | everybody, once | creates the first administrator |
| POST `/register`, `/login`, `/login/directory` | everybody | creates an account, or signs in |
| GET `/login/windows`, `/login/{provider}`, `/callback/{provider}` | everybody | the Windows sign-in, and the way to `microsoft`, `google` or `okta` and back |
| POST `/email/confirm`, `/email/resend`, `/password/forgot`, `/password/reset` | everybody | the links in mails |
| GET `/me`, PUT `/profile`, POST `/logout`, PUT `/password`, PUT `/email` | member | your own account. A new password or address needs the old password |
| DELETE `/me` | member | deletes your account |
| GET `/sessions`, DELETE `/sessions` and `/sessions/{id}` | member | where you are signed in, and ending it |
| GET `/logins`, POST and DELETE `/logins/{provider}` | member | the logins linked to your account |
| GET `/permissions` | `UserReader` | all permissions, each with those that it includes |
| GET `/users` | `UserReader` | the users, with `offset`, `count` and a search by name |
| PUT `/users/{id}/permissions` | `SuperAdmin` | replaces the permissions of an account |
| PUT `/users/{id}/disabled` | `UserAdmin` | disables or enables an account |
| POST `/users/{id}/reset-link` | `UserAdmin` | a link for a new password |
| DELETE `/users/{id}` | `UserAdmin` | deletes an account |

`UserAdmin` is enough only for accounts that hold nothing but `Public`. For the others, the three addresses with `UserAdmin` need `SuperAdmin`.

## Administration

All of them begin with `/api/administration`.

| Method and path | Who | What |
|---|---|---|
| GET `/audit`, `/audit/{id}`, `/audit/kinds`, `/audit/export` | `AuditReader` | the audit, one entry, its kinds, and a CSV file |
| GET `/api-errors`, `/api-errors/{id}`, `/api-errors/export` | `ErrorAuditReader` | the requests that failed |
| GET `/log-files`, `/log-files/{name}`, `/log-files/search`, `/log-files/download` | `LogFilesReader` | the log files |
| GET `/status` | `StatusReader` | the state of the server that answers |
| GET, PUT `/settings` | `SuperAdmin` | the settings that can be changed on the page |
| PUT, DELETE `/settings/logo` | `SuperAdmin` | the logo |
| GET `/logo/{key}` | everybody | the logo |

## In detail

### Reading long lists

Lists that change while you read them use a cursor. The answer has `items` and `nextCursor`. Send `nextCursor` as `cursor` to get the next part. When
it is missing, you have reached the end. No entry comes twice or is left out because somebody has added one in between. Do not take a cursor apart.
Its form can change.

Other lists use `offset` and `count`.

### Doing something twice

Requests can be repeated when an answer got lost:

| | The second time |
|---|---|
| Join, leave, follow, stop following, cancel, reactivate | nothing changes, and the answer is a success |
| A comment with the same `id` | 200 with the stored comment. The first time it is 201 |
| A report of the same thing | 200 with the id of the first report |
| Creating an activity | **a second activity.** Look first whether it is there |

### Limits

| | |
|---|---|
| Activities in a day | `ActivitySettings:MaxPerDay`, 10 as shipped |
| Comments in a minute | `CommentSettings:MaxPerMinute`, 10 as shipped |
| Reports in a day | 20 |
| Wrong passwords | see [Sign-in](Sign-In.md#the-limits-for-wrong-passwords) |

They are for each account, and count on all servers together.

### From a page on another address

A page of your own on another address can call the API when its address is in `HttpSettings:Cors:AllowOrigins`. To use the session of the visitor, it
also needs `HttpSettings:Cors:AllowCredentials`. Such a page can do everything the visitor can, so do this only for pages of your own. In most cases a
script on a server, which calls the API and passes the result on, is the better way.
