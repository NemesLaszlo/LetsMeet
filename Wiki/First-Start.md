# First start

A new installation of LetsMeet has no users. The first thing you see is a form for the first administrator, the person who manages the users and the
settings. This page says how to fill it in, and why you should do it at once.

- [Before you start](#before-you-start)
- [Create the first administrator](#create-the-first-administrator)
- [What to do next](#what-to-do-next)
- [Check that it worked](#check-that-it-worked)
- [In detail](#in-detail)

## Before you start

**Do this before other people can reach LetsMeet.** Whoever opens the page first can become the administrator. There is no code and no default
password that would stop a stranger.

As shipped, this is no problem. LetsMeet listens on `http://localhost:5300`, which only the computer it runs on can open. So start it, create the
administrator there, and open it for others afterwards. If you install it on a server that people can reach from the first moment, let only your own
computer through until you are done.

LetsMeet needs no settings to start. [Install LetsMeet](Install.md) has a guide for each way to run it, with the address to open.

## Create the first administrator

1. Open LetsMeet in the browser. The page is called "Set up LetsMeet".
2. Enter a user name with 3 to 40 characters: letters, digits, `.`, `_` and `-`.
3. Enter an email address if you like. It is only for the case that you forget your password, and it needs a [mail server](Email.md).
4. Enter a password with at least 10 characters, twice. A few words in a row are easier to remember than signs.
5. Click "Create administrator". You are signed in.

From now on the form is gone, and it never comes back. The page shows the normal sign-in.

If the page says that somebody else has just created the administrator, and it was nobody you know, somebody was faster. Stop LetsMeet, delete the
data folder, which holds nothing of value yet, and start again where nobody else can reach it.

## What to do next

| Question | Where |
|---|---|
| How do others reach LetsMeet? | [Open it for others](Install.md#open-it-for-others) |
| Who may create an account? As shipped, everybody who can open the page. | [Name and password](Sign-In.md#name-and-password) |
| Should people use their office account, Microsoft, Google or Okta? | [Sign-in](Sign-In.md) |
| Should LetsMeet send mails? | [Email](Email.md) |
| Who helps you? Give a second person the permission "Administrator", so that one is left when you are away. Others get only what they need. | [Permissions](Permissions.md) |
| Which name, which logo, and where is your privacy text? | the page Administration > Settings |
| How do I make a copy of the data? | [Upgrade and backup](Upgrade-and-Backup.md) |

## Check that it worked

- Your picture is at the top right. For now it shows your initials. The menu behind it has the entry "Administration".
- Open LetsMeet in a private window. It shows the sign-in page and not the form.

## In detail

### While there is no administrator

Nobody can register, and a sign-in with the company directory or a provider creates no account, except for those who become administrator through it:

| Ways to sign in | The first administrator |
|---|---|
| Name and password is on, as shipped | whoever sends the form |
| Name and password is off, and Microsoft, Google or Okta is on | the first person who signs in through it |
| The company directory is on | also everybody whom the settings name as administrator, see [Permissions from the directory](Sign-In.md#permissions-from-the-directory) |

When two people send the form at the same moment, one becomes administrator, also with several servers. The other one is told so.

### When no administrator is left

The form does not come back, because otherwise somebody could take over an old installation. A command on the server makes an existing account an
administrator, see [`accounts make-admin`](Command-Line.md#a-lost-administrator).

### Demo data

The demo people do not count as a first administrator. With [demo data](Demo-Data.md) on, somebody still has to fill in the form.
