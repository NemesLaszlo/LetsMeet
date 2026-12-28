# Email

LetsMeet can send mails: when an activity is canceled or moved, and when somebody has forgotten the password. For this it needs a mail server, the
program that also sends the mails of your mail provider or your company. Without one, LetsMeet works and simply sends nothing.

- [Which mails there are](#which-mails-there-are)
- [The way of a mail](#the-way-of-a-mail)
- [What works without a mail server](#what-works-without-a-mail-server)
- [Set it up](#set-it-up)
- [Settings](#settings)
- [Check that it works](#check-that-it-works)
- [What usually goes wrong](#what-usually-goes-wrong)
- [In detail](#in-detail)

## Which mails there are

| Mail | Who gets it |
|---|---|
| Confirm your email address | whoever registers or changes the address |
| Set a new password | whoever asks for it on the sign-in page |
| An activity is canceled, or takes place after all | everybody who wanted to go |
| An activity has a new time or place | everybody who wanted to go |
| An activity was removed before it took place | everybody who wanted to go |

The person who made the change gets no mail about it. There is no newsletter and no advertising. Mails about activities can be switched off by each
person on the page "Account".

## The way of a mail

![The host cancels, the mails are written down in the database, and a job sends them one by one](diagrams/mail-outbox.png)

When Ben cancels an activity with 40 people, he does not have to wait until 40 mails are sent. LetsMeet writes them down in the database, in the same
step in which it cancels the activity. So there is never a canceled activity without its mails. A job sends them a few seconds later.

If the mail server does not answer, the mails wait and are tried again.

## What works without a mail server

Everything except these:

| | Without mail |
|---|---|
| Forgotten password | the link "Forgot your password?" is missing. Somebody with the permission "Manage users" creates a link on the page Administration > Users and passes it on |
| Changes of an activity | people see them on the page of the activity. Nobody is told |
| The mail switch on the page "Account" | it is off, and the page says why |
| `LoginSettings:Local:RequireConfirmedEmail` | cannot be `true`. The start stops |

## Set it up

Ask your mail provider or your administrator for the values for **SMTP**, the language in which programs hand over mails:

1. the name of the server, for example `smtp.example.com`,
2. the port, usually 587 or 465,
3. a user name and a password. Many providers want a special password for programs, often called an app password,
4. which sender address is allowed. Most servers refuse any other.

Then enter them and restart LetsMeet:

```
EmailSettings__SmtpHost=smtp.example.com
EmailSettings__SmtpUser=letsmeet@example.com
EmailSettings__SmtpPassword=...
EmailSettings__FromEmail=letsmeet@example.com
HttpSettings__PublicUrl=https://letsmeet.example.com
```

The last line is the address of LetsMeet itself. The links in the mails begin with it. As soon as a mail server is set, LetsMeet does not start
without it, except in the environment `Development`.

## Settings

| Setting | Type | Default | Description |
|---|---|---|---|
| `EmailSettings:SmtpHost` | text | empty | The mail server. Empty: no mails |
| `EmailSettings:SmtpPort` | number | `587` | `465` is for servers that are encrypted from the start |
| `EmailSettings:Encryption` | choice | `Auto` | `Auto`, `StartTls`, `Tls` or `None`, see [below](#encryption) |
| `EmailSettings:SmtpUser` | text | empty | The login at the server. Empty for a server that needs none |
| `EmailSettings:SmtpPassword` | text | empty | Required with `SmtpUser`. A secret |
| `EmailSettings:FromEmail` | text | empty | Required with `SmtpHost`. The address people see as the sender |
| `EmailSettings:FromName` | text | `LetsMeet` | The name next to it |
| `HttpSettings:PublicUrl` | address | empty | Required with `SmtpHost`. The address of LetsMeet |

They apply after a restart.

## Check that it works

1. The page Administration > Status says whether mail is on.
2. Sign out and click "Forgot your password?". Enter your user name. The mail should be there within a minute, with a link that begins with your
   address.
3. Create an activity, let a second account with a confirmed address join, and cancel it.

## What usually goes wrong

| What you see | Why, and what to do |
|---|---|
| No mail arrives, and the log says that the login was refused | wrong user or password. Many providers need an app password |
| The log says that the sender was refused | `FromEmail` has to be an address that this login may use |
| No answer from the server | the port is wrong, or a firewall is in between. Many hosting companies block port 25 |
| Mails arrive in the spam folder | the domain of the sender does not say that this server may send for it. Ask whoever looks after the domain for the entries SPF, DKIM and DMARC |
| Password mails arrive, mails about activities do not | the person has not confirmed the address, or has switched these mails off |
| The links in the mails lead nowhere | `HttpSettings:PublicUrl` is not the address that people use |

## In detail

### Encryption

| Value | What it does |
|---|---|
| `Auto` | port 465: encrypted from the start. Other ports: begins without and switches to encryption. Only when no `User` is set does it also send to a server that offers no encryption |
| `StartTls` | begins without encryption and switches to it before anything is sent. No mail if the server does not offer it |
| `Tls` | encrypted from the start, usually on port 465 |
| `None` | no encryption. The login and the mails can be read on the way. Only for a server in the same private network |

### Mails about activities

- They go to people who are on the list, have a confirmed address, have not switched them off and are not disabled.
- LetsMeet checks this again right before it sends. Somebody who switches the mails off in between gets none.
- A newer change replaces mails that are still waiting. Whoever cancels and reactivates within a few seconds sends one mail to each person and not
  two.
- After 10 rounds of mail for one activity, further changes work and nobody is told by mail. So nobody can fill other people's mailboxes with an
  activity.
- A changed title or description sends no mail, only a changed time or place.
- An activity that is over or canceled can be deleted without a mail.

### When the mail server is away

The job looks every 15 seconds for mails that are due. It claims one, tries to send it, and deletes it when that worked. If not, the next try is after
10 minutes. After the fifth failure the mail is dropped, with a line in the log that names the id of the account.

Mails for a new password or for confirming an address are sent at once and are not stored, because they hold a link that lets somebody in. If one of
them fails, the person asks for it again.

### Links

| Link | Works for |
|---|---|
| Set a new password | 1 hour, once |
| Confirm the address | 3 days, once |

### Several servers

The job runs on every server. Each mail is claimed by one of them. When a server crashes right after sending and before it could note that, the mail
is sent a second time.

### Security

- Mails have a text part and a plain HTML part. What people type is encoded, so a title cannot smuggle in anything.
- The links use `PublicUrl` and never the address from a request, which can be forged.
- The answer to "Forgot your password?" is the same whether the account exists or not.
