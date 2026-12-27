# Users and roles

Everybody in LetsMeet may create activities, join them and write comments. A few people may do more, because somebody has to look after the rules and
the installation. This page says who may do what, and how to give somebody a role.

- [The three roles, and the host](#the-three-roles-and-the-host)
- [Who may do what](#who-may-do-what)
- [Give somebody a role](#give-somebody-a-role)
- [Disable or delete an account](#disable-or-delete-an-account)
- [Help with a forgotten password](#help-with-a-forgotten-password)
- [Check that it works](#check-that-it-works)
- [In detail](#in-detail)

## The three roles, and the host

![Members, moderators and administrators; each role may do everything of the one before](diagrams/roles.png)

**Member** is everybody with an account. **Moderators** look after what people write and show. **Administrators** look after the accounts and the
installation, and may do everything a moderator may.

**The host** is something else. Whoever creates an activity is its host, and decides about this activity only.

## Who may do what

| | Member | Host of the activity | Moderator | Administrator |
|---|---|---|---|---|
| See activities, members, photos and comments | yes | yes | yes | yes |
| Create an activity, join, write comments, follow | yes | yes | yes | yes |
| Change, cancel or reactivate an activity | | yes | | |
| Delete an activity | | yes | yes | yes |
| Remove a comment | their own | all on this activity | yes | yes |
| Delete a photo | their own | | yes | yes |
| Report something | yes | yes | yes | yes |
| See reports and close them | | | yes | yes |
| Clear the text on somebody's page | their own | | yes | yes |
| Give roles, disable or delete an account | | | | yes |
| Audit, API errors, log files, status, settings | | | | yes |

Two rows are worth a second look. Not even an administrator can change somebody else's activity, only delete it. And only administrators can disable
an account. A moderator who finds that somebody should go tells an administrator.

What administrators can see of a person is on [Privacy](Privacy.md#what-administrators-see).

## Give somebody a role

1. The person needs an account first, so they sign in once.
2. Open **Administration > Users** and look for them by name.
3. Choose the role.

A new role applies within half a minute, without a new sign-in.

With a company directory, a group can decide instead: everybody in the group "LetsMeet Moderators" is a moderator. Nobody has to do anything in
LetsMeet then, see [Company directory](Sign-In.md#company-directory-active-directory-or-ldap).

Have at least two administrators, so that one is left when the other is ill or has forgotten the password.

## Disable or delete an account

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

Without one, open **Administration > Users**, choose the person and create a reset link. Give it to them in a safe way, best in person or by phone:
whoever has the link can set the password. It works once and for one hour. You do not see the old password, and nobody does.

For accounts from the company directory, Microsoft, Google or Okta, the password is changed there.

## Check that it works

Sign in as the person, or ask them. A moderator sees "Moderation" at the top of the page, on a phone in the menu behind their picture. An
administrator also sees "Administration" in that menu.

## In detail

### The last administrator

LetsMeet refuses to take the role from the last administrator, to disable them or to delete them. This also holds when two administrators remove each
other at the same moment, on two servers. If nobody can sign in as administrator any more, a command on the server helps, see
[`accounts make-admin`](Command-Line.md#a-lost-administrator).

### Where a role comes from

LetsMeet remembers for each role whether the settings, a group of the directory or an administrator gave it. When somebody leaves the group, only the
role from the group goes. A role that an administrator gave stays until an administrator takes it.

### Disabled in the directory only

When a person leaves the company and is disabled in the directory, they can no longer sign in, and open pages end within 15 minutes
(`LoginSettings:Directory:RecheckInterval`). Their account in LetsMeet is not disabled by this. Their page and their activities stay until an
administrator does something, see [When somebody leaves](Use-Inside-a-Company.md#when-somebody-leaves).

### How fast it applies

Disabling an account and a new password end the sessions on every server within 30 seconds (`LoginSettings:SessionCheckInterval`), and open live
connections with them.

### What is written down

The audit has an entry for each new, disabled, enabled and deleted account, for each changed role and for each reset link, with the account that did
it. Ordinary sign-ins are not in it.
