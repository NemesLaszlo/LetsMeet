# Moderation

Where people meet, somebody writes something bad sooner or later. In LetsMeet everybody can report it, and moderators look at the reports and decide.
This page is for both.

- [Report something](#report-something)
- [What a moderator does](#what-a-moderator-does)
- [How a report ends](#how-a-report-ends)
- [What moderators cannot do](#what-moderators-cannot-do)
- [Set it up](#set-it-up)
- [Check that it works](#check-that-it-works)
- [In detail](#in-detail)

## Report something

You can report an activity, a comment, a photo or a member. Choose a reason (spam, harassment, inappropriate or other) and write a few words.

- LetsMeet does not tell the person that somebody has reported them. Moderators see who made the report.
- You can report the same thing once.
- You cannot report your own things. You can delete them.

LetsMeet does nothing by itself after a report. A person looks at it.

If somebody is in danger, call the police. A report may be read tomorrow.

## What a moderator does

![A report is open until a moderator dismisses it, handles it or removes the thing](diagrams/report.png)

Moderators have the page "Moderation". A number shows how many reports are open. The oldest is at the top.

Each report says what was reported, why and by whom, and shows what the thing says **now**. If somebody has deleted it in the meantime, the page says
that it no longer exists. LetsMeet keeps no copy of how it was at the time of the report.

## How a report ends

| Choice | When | What happens |
|---|---|---|
| **Dismissed** | nothing is wrong with it | nothing |
| **Removed** | the thing has to go | the activity, comment or photo is deleted |
| **Handled** | you have done something else, for example cleared a text or spoken with the person | nothing else |

When several people have reported the same thing, all these reports are closed together. A closed report stays closed.

For a reported member there is no "Removed". A moderator can clear the text on the member's page. If the person has to go, somebody with the
permission "Manage users" disables or deletes the account, see [Permissions](Permissions.md#disable-or-delete-an-account).

LetsMeet tells nobody how a report ended, neither the person who made it nor the one it is about. When an activity that is still to come is deleted,
the people who wanted to go get a mail, but it does not speak of a report.

## What moderators cannot do

- change what somebody has written. They can only delete it
- disable an account or give permissions
- open the pages of the administration, such as the users with their email addresses, the audit and the log files

The last two need permissions of their own. One person can hold several, see [Permissions](Permissions.md).

Moderators can also delete an activity, a comment or a photo directly, without a report.

## Set it up

There is nothing to switch on. Somebody needs the permission "Moderator":

- An administrator gives it on the page Administration > Users, or
- a group of the company directory gives it, with `LoginSettings:Directory:PermissionGroups:Moderator`, see
  [Company directory](Sign-In.md#company-directory-active-directory-or-ldap).

Administrators can do everything that moderators can. With a few people, nobody else needs the permission.

LetsMeet sends no mail about a new report. So agree on who looks at the page, and how often.

## Check that it works

1. Report a comment with an ordinary account.
2. Sign in as a moderator. The number next to "Moderation" is one higher.
3. Open the report and choose "Removed". The comment disappears for everybody, also on pages that are open.
4. Open Administration > Audit as an administrator, or with the permission "Audit". There is an entry for the removed comment and one for the closed
   report.

## In detail

### What is written down

What a moderator does to other people's things is in the audit. Administrators see it, and people with the permission "Audit":

| Entry | When |
|---|---|
| `ActivityRemoved`, `CommentRemoved`, `PhotoRemoved` | a moderator has deleted something of somebody else |
| `BioCleared` | a moderator has cleared the text on a page |
| `ReportClosed` | a report was closed, and how |

An entry says who did it, whom it concerned and when, with the id of the thing. It never has the title or the text, so the audit does not collect what
was deleted.

The entry is saved in the same step as the change. There is no removal without an entry.

### Limits

One person can make 20 reports in a day. After that the answer is 429 `TooManyReports`. The text of a report has up to 500 characters.

### Reports and deleted accounts

When somebody deletes the account, the reports they have made stay, without a name. Open reports about them are closed, with the ending
`AccountDeleted`.
