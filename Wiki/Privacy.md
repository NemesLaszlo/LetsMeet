# Privacy

LetsMeet knows who you are, where you go in the evening and with whom. This page says who can see what, what administrators can see and cannot see,
how you get a copy of your data, and what is left when you delete your account.

It describes what the program does. Whoever runs an installation needs a privacy text of their own for it, and can link it on the page Administration
> Settings.

- [Who sees what](#who-sees-what)
- [What administrators see](#what-administrators-see)
- [Get a copy of your data](#get-a-copy-of-your-data)
- [When an account is deleted](#when-an-account-is-deleted)
- [When an account is disabled](#when-an-account-is-disabled)
- [What LetsMeet sends to others](#what-letsmeet-sends-to-others)
- [Check it yourself](#check-it-yourself)
- [In detail](#in-detail)

## Who sees what

**Without signing in, nobody sees anything** except the pages for signing in, the name and the logo of the installation, and the links to its privacy
text, terms and contact.

**Everybody who is signed in sees the same:** every activity, who goes to it, every comment, and the pages of all members with name, text, photos,
followers and the activities they went to. There are no private activities and no private pages. If registration is open, "everybody who is signed in"
can be a stranger.

| | Who sees it |
|---|---|
| Your name, your text, your photos | everybody who is signed in |
| Where you go and where you were | everybody who is signed in |
| Your comments | everybody who is signed in |
| Who follows you, and whom you follow | everybody who is signed in |
| Your email address | you, and people with the permission "See users" |
| Where you are signed in | you |
| That you have reported something | moderators and administrators |
| Your password | nobody |

## What administrators see

Each kind of page has a permission of its own. An administrator holds all of them and can give somebody just one, see [Permissions](Permissions.md).

| They see | They do not see |
|---|---|
| user names, email addresses, permissions, and whether an account is disabled | passwords. LetsMeet has only a value calculated from the password |
| the audit: who has changed a permission, a setting or an account, and what moderators have removed | the text of a removed comment, or the title of a deleted activity |
| errors: which request of which account has failed, and when | what the person had typed in |
| the log files of the program | on which devices somebody is signed in |
| whether the company directory, the mail server and the file store answer | passwords and keys of these |

There is no page on which an administrator can sign in as somebody else. Somebody with the permission "Manage users" can create a link for a new
password, and could use it to get into the LetsMeet account of a member. The audit has an entry for each such link, and the person notices it,
because the old password no longer works.

Whoever runs the server can open the database and the files. This is so with every program of this kind. Comments and activities are not encrypted
there.

The audit also has an entry when somebody opens or downloads a log file.

## Get a copy of your data

On the page "Account", choose "Download my data". You get a ZIP file:

| In the file | What |
|---|---|
| `profile.json` | your names, your email address, your text, and whether you want mails |
| your photos | as they are stored |
| `hosted.json` | the activities you have created |
| `attended.json` | the activities of others that you went to: their id, the start and the time zone |
| `comments.json` | your comments, with the time and the id of the activity |
| `reports.json` | the reports you have made |
| `following.json` | whom you follow |

It holds what you have entered. What others have written, also about you, is not in it.

## When an account is deleted

![What is deleted with an account, and what stays without a name](diagrams/account-deletion.png)

You delete your account yourself on the page "Account". LetsMeet asks for your password. If you have none in LetsMeet, because you come in through
your company or through Microsoft, Google or Okta, you sign in again. Somebody with the permission "Manage users" can delete it too. In both cases
the same happens, at once:

| | |
|---|---|
| Your activities | are deleted, with everybody's comments on them. People who wanted to go to one that was still to come get a mail |
| Your comments on other activities | are deleted |
| Your place on the lists of other activities | is free, and you are no longer counted |
| Your page, your photos, whom you follow and who follows you | are deleted |
| Your account, with sessions and linked logins | is deleted |

**It cannot be undone**, and nobody can bring it back for you.

These things stay:

| | Why |
|---|---|
| Reports you have made | somebody has to be able to finish them. Your name is taken out |
| Entries in the audit, stored errors and log files | they hold the id of your account, a long number. After the deletion, LetsMeet has nothing any more that says whose it was. They are deleted when their time is over |
| Copies that were made before (backups) | they still have everything. How long they are kept is decided by whoever runs LetsMeet |

A page that somebody has open at that moment can show your comment until it is loaded again.

The last administrator cannot be deleted, because nobody could look after the installation any more.

## When an account is disabled

Somebody with the permission "Manage users" can disable an account and enable it again. In between, the person cannot sign in, and nobody sees
anything of them. The page, the photos and the comments are hidden. Their activities say "This activity is no longer available", and **the people
who wanted to go get no mail**. Nothing is deleted. When the account is enabled, everything is back.

If a person is disabled in the company directory only, they cannot sign in, but their page and activities stay visible, see
[When somebody leaves](Use-Inside-a-Company.md#when-somebody-leaves).

## What LetsMeet sends to others

The pages load nothing from other websites: no fonts, no maps, no statistics, no advertising. LetsMeet talks only to what the installation has set up:

| To | What | When |
|---|---|---|
| The mail server | name, address and the text of the mail | mail is set up |
| The company directory | user name and password at the sign-in | it is switched on |
| Microsoft, Google or Okta | that somebody signs in to LetsMeet | somebody uses this way |
| The file store | photos | a store in the cloud is set up |

LetsMeet uses cookies only for signing in. Behind a proxy with several servers there can be one more, which says on which server you are.

## Check it yourself

1. Copy the address of an activity, of a photo and of a member, and open them in a private window. You get to the sign-in page, and for the photo to
   an error.
2. Download your data and look into the files.
3. Create a second account with an activity and a comment, delete it, and look for them with the first one.

## In detail

### How long things are kept

| | How long | Setting |
|---|---|---|
| Activities, comments, photos | until somebody deletes them, or the account | |
| Audit | 365 days | `Administration:Audit:KeepFor`, 30 days to 10 years, also on the settings page |
| Stored errors | 90 days | `Administration:ApiErrors:KeepFor`, 1 to 365 days, also on the settings page |
| Log files | 14 days | `Administration:LogFiles:KeepFor` |
| Old sign-in attempts and ended sessions | a job deletes them, every hour | |
| Mails about activities that wait | until they are sent, or have failed five times | |

### How the deletion works

Everything in the database goes in one transaction. That means all of it is deleted, or nothing. The files of the photos follow right after. If the
server stops in between, a job deletes them. It runs every hour.

It can happen that somebody writes something at the same moment, for example a comment on one of your activities. Then LetsMeet tries again, up to
three times in all. If it still does not work, the page says "Try again", and nothing has been deleted.

All sessions end. Live connections are closed within half a minute.

An account without a password in LetsMeet needs a sign-in that is not older than 5 minutes.

Deleting the account in LetsMeet does not change anything at your company, at Microsoft, at Google or at Okta. If you sign in again, you may get a
new, empty account.

### Notes for whoever runs an installation

- Decide how long you keep backups, and write it into your privacy text.
- An export of the audit as a file is a new copy with personal data. LetsMeet cannot delete it for you.
- For the [limits](Sign-In.md#the-limits-for-wrong-passwords), the database has the address of a visitor (IP address) only as a hash. A proxy in front
  usually writes a log of its own, with addresses.
