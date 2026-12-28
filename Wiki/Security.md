# Security

This page is for the person who runs LetsMeet and wants to know how it is protected, and what they have to do themselves.

- [What you have to do](#what-you-have-to-do)
- [What LetsMeet does by itself](#what-letsmeet-does-by-itself)
- [Secrets](#secrets)
- [The audit and the log files](#the-audit-and-the-log-files)
- [Check it](#check-it)
- [In detail](#in-detail)
- [Sources](#sources)

## What you have to do

1. **Create the first administrator before others can reach LetsMeet**, see [First start](First-Start.md).
2. **Use HTTPS** as soon as anybody but you uses it. Without it, everybody on the way can read passwords. Usually a proxy does this, see
   [Proxies and sticky sessions](Proxies-and-Sticky-Sessions.md).
3. **Name the proxy** in `HttpSettings:TrustedProxies`, and the address in `HttpSettings:PublicUrl`.
4. **Decide who may create an account.** As shipped, it is everybody who can open the page.
5. **Keep passwords and keys out of files** that others can read.
6. **Never switch on the demo data** where real people are.
7. **Install updates**, of LetsMeet and of what it runs on, see [Upgrade and backup](Upgrade-and-Backup.md#bring-a-new-version).
8. **Make backups**, and protect them like the original, see [Upgrade and backup](Upgrade-and-Backup.md).

## What LetsMeet does by itself

| Against | Protection |
|---|---|
| Strangers | everything needs a sign-in, except the pages for it. Each photo is checked too |
| Guessing passwords | limits for each name and each address, on all servers together, see [Sign-in](Sign-In.md#the-limits-for-wrong-passwords) |
| A stolen database | passwords and sessions are stored as hashes. What is in there does not let anybody sign in |
| Other websites that use your open session | a change must come from a page of LetsMeet itself |
| Scripts that somebody types into a comment or a title | texts are shown as text, and the browser runs only scripts that come from LetsMeet |
| Bad files | only pictures are accepted as photos, and each one is painted anew, see [Photos](Photos.md) |
| Somebody who writes hundreds of comments or activities | limits for each person |
| A former colleague | with a company directory, the session ends within 15 minutes |

## Secrets

These settings are secret. `appsettings.json` ships with all of them empty:

| Setting | |
|---|---|
| `ConnectionStrings:InternalDb` | the password of the database is in it |
| `CacheSettings:RedisCacheSettings:Configuration` | the password of Redis is in it |
| `LoginSettings:Directory:Password` | the service account of the directory |
| `LoginSettings:OAuthSettings:Microsoft:AppSecret`, `:Google:AppSecret`, `:Okta:AppSecret` | LetsMeet's password at the provider |
| `LoginSettings:KeyCertificate:Password` | the file with the certificate |
| `EmailSettings:SmtpPassword` | the mail server |
| `FileStorage`, the values marked "secret" on [File stores](File-Stores.md#a-store-in-the-cloud) | the file store |

Give them as environment variables or through the secret store of your platform. Whoever can read `appsettings.json` can read what is in it. The
settings page of the administrators does not show them and cannot change them.

## The audit and the log files

They help to find out what happened. Each of the three below has a permission of its own, and administrators can open all of them, see
[Permissions](Permissions.md).

| | Audit | API errors | Log files |
|---|---|---|---|
| What | who did what: accounts, permissions, settings, removals by moderators, log files that were opened | requests that failed | what the program says about itself |
| Names and texts | ids of accounts and things. No titles and no texts of members | the id of the account, the path and a fixed message. Not what was typed | technical messages, with ids |
| Kept | 365 days | 90 days | 14 days, at most 30 files of 50 MB for each server |
| Where | database | database | the folder `Logs` in the data folder |

Ordinary sign-ins are not in the audit. When somebody reaches the limit for wrong passwords, there is at most one entry a day for this account.

An entry and the change it describes are saved together, or neither of them is.

## Check it

1. Open the address of an activity in a private window. You must get to the sign-in page.
2. Let [Mozilla Observatory](https://developer.mozilla.org/en-US/observatory) or [securityheaders.com](https://securityheaders.com) look at your
   address, if it can be reached from the internet. They show whether the headers below arrive, or whether a proxy removes them.
3. Enter a wrong password for a LetsMeet account five times. The right one is then refused too, for up to 15 minutes. Do not try this with a company
   account.
4. Read the log after the start. LetsMeet writes a warning when, for example, passwords go to the directory without encryption.

## In detail

### Headers

Each answer tells the browser what the pages may do. All of these are on as shipped. The settings begin with `SecurityHeaders:`.

| Header | As shipped | Setting |
|---|---|---|
| `Strict-Transport-Security` | the browser uses only HTTPS for a year. Sent over HTTPS only | `StrictTransportSecurity:Enabled`, `:MaxAge` (`365.00:00:00`), `:IncludeSubdomains` (`false`), `:Preload` (`false`) |
| `Content-Security-Policy` | scripts, pictures and connections from LetsMeet only | `ContentSecurityPolicy:Enabled`, `:Value` |
| `X-Frame-Options` | no other page may show LetsMeet in a frame | `Frame:Enabled`, `:Value` (`Deny`) |
| `X-Content-Type-Options` | the browser does not guess what a file is | `ContentType:Enabled` |
| `Referrer-Policy` | other websites do not learn which page you came from | `ReferrerPolicy:Enabled`, `:Value` (`no-referrer`) |
| `Permissions-Policy` | no camera, no microphone, no location | `PermissionsPolicy:Enabled` |

The policy as shipped:

```
default-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'
```

`'unsafe-inline'` is there for styles only, because the components of the pages set some of their own. Scripts written into a page are not allowed.

A browser that has seen `Strict-Transport-Security` does not use HTTP for this address again before the year is over. Switch it off first if the same
name also has to work without HTTPS.

### Requests from other websites

Another website can make your browser call LetsMeet, and there are cases in which the browser sends the session cookie along. So LetsMeet looks at
where a request comes from. A change, and every live connection, must come from its own address (`Sec-Fetch-Site: same-origin`), from
`HttpSettings:PublicUrl`, or from a site that you have named in `HttpSettings:Cors:AllowOrigins`. Everything else is answered with 403.

As shipped, no other site is named. LetsMeet's own pages need nothing there. The value `*` never counts for a change.

### The session

The cookie holds a random secret. Scripts cannot read it, and with HTTPS it is never sent without. The database has a hash of the secret. More is
under [Sessions](Sign-In.md#sessions), and how to encrypt the keys that protect the cookies is under
[The keys behind the cookies](Sign-In.md#the-keys-behind-the-cookies).

### Passwords

LetsMeet asks for at least 10 characters and has no rules about digits or signs, because length helps more. Passwords are stored with PBKDF2
(HMAC-SHA512, 220,000 rounds), each with a random addition. A wrong name and a wrong password get the same answer.

### What can be reached without signing in

| Address | Why |
|---|---|
| the pages of the application and their files | they are the same for everybody and hold no data |
| the part of `/api/account` for signing in, registering and new passwords | people need it before they are signed in |
| `GET /api/app` | name, version, links, and what is switched on |
| the logo | the sign-in page shows it |
| `/health/live`, `/health/ready` | for the proxy and the platform. They name no reason when something is wrong |

`/openapi` and `/swagger` are there only when `Swagger:Enabled` is `true`. As shipped, that is only on the computer of a developer.

### The server

LetsMeet needs no rights of an administrator on the computer. Its account has to write into the data folder and into the folder for temporary files,
and nowhere else. The guides for [Docker](Install-Docker.md) and [Kubernetes](Install-Kubernetes.md) set it up that way.

## Sources

- [Content-Security-Policy](https://developer.mozilla.org/docs/Web/HTTP/Reference/Headers/Content-Security-Policy), at MDN
- [HSTS preload list](https://hstspreload.org), to read before you set `Preload` to `true`
