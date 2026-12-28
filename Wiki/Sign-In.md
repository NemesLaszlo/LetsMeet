# Sign-in

Everybody who uses LetsMeet signs in first. As shipped, people do this with a user name and a password that LetsMeet keeps itself. A company or a club
can use the accounts it already has instead, or both side by side. This page explains every way, also for somebody who has never set one up.

- [Which one to take](#which-one-to-take)
- [Name and password](#name-and-password)
- [Company directory: Active Directory or LDAP](#company-directory-active-directory-or-ldap)
- [Windows sign-in](#windows-sign-in)
- [What the three providers have in common](#what-the-three-providers-have-in-common)
- [Microsoft](#microsoft)
- [Google](#google)
- [Okta](#okta)
- [In detail](#in-detail)
- [Sources](#sources)

## Which one to take

![Three ways to sign in, and all of them lead to one account in LetsMeet](diagrams/sign-in-methods.png)

| Your situation | Take |
|---|---|
| A club, a group of friends, or you just want to try LetsMeet | [Name and password](#name-and-password). It is on already |
| Everybody has a name and password for the computers in the office | [Company directory](#company-directory-active-directory-or-ldap) |
| The same, and people should not have to type anything on their office computer | [Windows sign-in](#windows-sign-in), together with the company directory |
| Your mail and documents are at Microsoft 365 | [Microsoft](#microsoft) |
| Your mail and documents are at Google Workspace | [Google](#google) |
| People open all their applications from a page of Okta | [Okta](#okta) |

You can switch on several. The sign-in page then shows them one below the other. If you are not sure, ask the person who looks after your computers:
"Do we have an Active Directory, Microsoft 365, Google Workspace or Okta, and may an application use it for the sign-in?"

Whichever way people take, they get an account in LetsMeet. It holds what LetsMeet needs, such as the name to show and the permissions. From the
company directory or a provider, LetsMeet never keeps the password.

All settings on this page apply after a restart, with one exception that is named below. You write them into `appsettings.json` or give them as
environment variables, with two underscores between the parts: `LoginSettings:Local:Enabled` becomes `LoginSettings__Local__Enabled`.

Create the first administrator before you switch on another way, see [First start](First-Start.md).

## Name and password

**What it is.** People choose a user name and a password on the page "Create an account". LetsMeet stores the account in its own database. The
password is stored as a hash, a value that can be calculated from the password but not turned back into it.

**When to take it.** When there are no other accounts to use, or for guests who are not in the company directory.

**What to ask the administrator for.** Nothing. A mail server is useful, because people can then set a new password by themselves when they have
forgotten it, see [Email](Email.md). Without one, somebody with the permission "Manage users" makes a link for them.

### Settings for name and password

| Setting | Type | Default | Description |
|---|---|---|---|
| `LoginSettings:Local:Enabled` | true or false | `true` | Whether people can sign in this way. With `false`, another way has to be on |
| `LoginSettings:Local:AllowRegistration` | true or false | `true` | `true`: visitors create their account themselves. `false`: nobody can create one on the page. Also on the settings page of the administrators, where it applies within seconds and without a restart |
| `LoginSettings:Local:RequireConfirmedEmail` | true or false | `false` | `true`: an account works after the person has opened the link in an email. Needs a mail server |

```
LoginSettings__Local__AllowRegistration=false
```

### Check name and password

Open the sign-in page in a private window. "Create an account" is there when registration is open, and missing when it is not. Create an account and
sign in with it.

### What usually goes wrong with name and password

| What you see | Why |
|---|---|
| Strangers have accounts | Registration is open and the address can be reached from the internet. Set `AllowRegistration` to `false` |
| The right password is refused | After 5 wrong tries, this person has to wait up to 15 minutes at this place. LetsMeet does not say so, because that would help somebody who is guessing |
| There is no "Forgot your password?" | No mail server is set. Somebody with the permission "Manage users" makes a link on the page "Users" and passes it on |
| The start stops and names `RequireConfirmedEmail` | It is on, and there is no mail server |

## Company directory: Active Directory or LDAP

**What it is.** A directory is the company's list of people: name, email address, password and the groups they are in. Active Directory is Microsoft's
product for this, and most offices with Windows computers have it. OpenLDAP is a free one, often found in universities and on Linux. LDAP is the
language in which applications ask such a directory.

LetsMeet passes the name and the password on to the directory, and the directory says whether they are right:

![LetsMeet looks the person up and lets the directory check the password](diagrams/sign-in-directory.png)

**When to take it.** When everybody has an account in the office anyway. Nobody needs a new password, and when a person leaves the company and is
disabled in the directory, they can no longer use LetsMeet either.

### What to ask the directory's administrator for

Send them this list:

1. **The name of a directory server**, for example `dc1.example.com`. It must be the name that is in the certificate of the server. An IP address
   usually does not work.
2. **A secure connection.** Ask: "Does the server answer over LDAPS on port 636?" For Active Directory this is not a matter of course. The server
   needs a certificate for it.
3. **The certificate of your own authority**, if the certificate of the server comes from one. It is a file in the PEM format, which begins with
   `-----BEGIN CERTIFICATE-----`.
4. **A service account**, for example `letsmeet-reader`. This is an account for a program. It has to read the directory and nothing else. LetsMeet
   looks people up with it. Ask for a password that does not end, or for a note in the calendar before it does.
5. **The place where the people are**, called the distinguished name, for example `OU=Staff,DC=example,DC=com`. You read it from right to left: in the
   domain `example.com`, the folder `Staff`.
6. **A group for each [permission](Permissions.md) that the directory should give,** for example one for the administrators of LetsMeet and one for
   the moderators, with their distinguished names, such as `CN=LetsMeet Admins,OU=Groups,DC=example,DC=com`.
7. **How many wrong passwords lock an account** in the directory. You need this for [the limit](#the-limit-that-protects-the-directory).

The computer with LetsMeet must be able to reach the server on this port. Between two networks, somebody may have to open a firewall for it.

### Settings for the directory

All of them begin with `LoginSettings:Directory:`.

| Setting | Type | Default | Description |
|---|---|---|---|
| `Enabled` | true or false | `false` | Switches this way on |
| `Type` | choice | `ActiveDirectory` | `ActiveDirectory`, also for Samba as a domain controller, or `OpenLdap`, for OpenLDAP and others with its names |
| `Host` | text | empty, required | The name of the server, as in its certificate |
| `Port` | number | `636` with `Ldaps`, otherwise `389` | Only when the server uses another one |
| `Encryption` | choice | `Ldaps` | `Ldaps`: encrypted from the start. `StartTls`: the connection begins without encryption and switches to it before a name or a password is sent. `None`: everybody on the way can read the passwords; only for tests |
| `CaCertificatesPath` | path | empty | The file from point 3, or a folder with such files. Empty: the authorities that the computer trusts |
| `LdapRoot` | text | empty, required | The place from point 5. Whoever is somewhere else in the directory cannot sign in |
| `User` | text | empty, required | The service account as a distinguished name. In Active Directory also `EXAMPLE\letsmeet-reader` or `letsmeet-reader@example.com` |
| `Password` | text | empty, required | The password of the service account. A secret |
| `AdminUsers` | list | empty | Login names of people who always hold `SuperAdmin`, so they are administrators |
| `PermissionGroups` | groups for each permission | empty | A permission, such as `SuperAdmin` or `Moderator`, and the groups whose members get it. All names are on [Permissions](Permissions.md#the-permissions). A group is a distinguished name, in Active Directory also `EXAMPLE\LetsMeet Admins` |
| `RecheckInterval` | time | `00:15:00` | How often LetsMeet asks again about somebody who is signed in |
| `OfflineLimit` | time | `08:00:00` | How long people stay signed in while the directory does not answer |
| `Timeout` | time | `00:00:10` | How long a sign-in waits for the directory |

A few more, for directories with unusual names, are [below](#other-names-in-the-directory).

### Set up the directory

In `appsettings.json`. There, a backslash is written twice.

```json
"LoginSettings": {
  "Directory": {
    "Enabled": true,
    "Type": "ActiveDirectory",
    "Host": "dc1.example.com",
    "CaCertificatesPath": "/etc/letsmeet/company-ca.pem",
    "LdapRoot": "OU=Staff,DC=example,DC=com",
    "User": "EXAMPLE\\letsmeet-reader",
    "PermissionGroups": {
      "SuperAdmin": [ "CN=LetsMeet Admins,OU=Groups,DC=example,DC=com" ],
      "Moderator": [ "CN=LetsMeet Moderators,OU=Groups,DC=example,DC=com" ]
    }
  }
}
```

The password is better kept out of the file, as an environment variable or in the secret store of your platform:

```
LoginSettings__Directory__Password=...
```

All of it as environment variables. The entries of a list are numbered from 0:

```
LoginSettings__Directory__Enabled=true
LoginSettings__Directory__Type=ActiveDirectory
LoginSettings__Directory__Host=dc1.example.com
LoginSettings__Directory__LdapRoot=OU=Staff,DC=example,DC=com
LoginSettings__Directory__User=EXAMPLE\letsmeet-reader
LoginSettings__Directory__PermissionGroups__SuperAdmin__0=CN=LetsMeet Admins,OU=Groups,DC=example,DC=com
```

For OpenLDAP, the type and the service account look different:

```json
"Type": "OpenLdap",
"Host": "ldap.example.com",
"LdapRoot": "ou=people,dc=example,dc=com",
"User": "cn=letsmeet-reader,ou=services,dc=example,dc=com"
```

When only people from the directory should come in, also set `LoginSettings:Local:Enabled` to `false`. Do this last, after a person from the
administrators' group has signed in and sees "Administration" in the menu.

### Check the directory

1. **Start LetsMeet.** It asks the directory at once. When the service account is refused, or a place, a person or a group in the settings does not
   exist, the start stops with a sentence that names the setting.
2. **Read the log.** "The directory could not be asked" means that the server did not answer. LetsMeet runs, but nobody can sign in with the directory
   until it answers.
3. **Sign in** with your own office name and password. When there are LetsMeet accounts too, choose "Company account" above the form.
4. **Look at the page Administration > Status.** It says whether the directory is on, whether it answered, and when this server last asked.

You can also test the connection without LetsMeet, from the same computer. On Linux, this asks for the password of the service account and then looks
for one person:

```
ldapsearch -H ldaps://dc1.example.com -D "letsmeet-reader@example.com" -W -b "OU=Staff,DC=example,DC=com" "(sAMAccountName=anna)" mail
```

On Windows, the program `ldp.exe` from Microsoft's administration tools connects to port 636 with the check mark "SSL".

### What usually goes wrong with the directory

| What you see | Why, and what to do |
|---|---|
| "Can't contact LDAP server", or the directory "does not answer as it should" | Often it is the certificate and not the network. The name in `Host` must be in the certificate, and the authority must be trusted: name its file in `CaCertificatesPath` |
| The server answers on port 389, but not on 636 | It has no certificate for LDAPS yet. Do not take `None` to get past this, because then the office passwords can be read on the way. Ask for a certificate |
| The start stops and says that the service account is refused | A typing error, a password that has ended, or in `appsettings.json` a single backslash in `EXAMPLE\\reader` |
| One person cannot sign in, others can | The person is not below `LdapRoot`, or is disabled in the directory, or the name is not the login name. In Active Directory it is the short one, `anna`, not `anna@example.com` |
| Somebody is in the group and does not get the permission | It changes at the next sign-in, or after 15 minutes at most. In OpenLDAP, only people who are in the group directly count, not those in a group inside it |
| People are locked out of their office computers | Too many wrong passwords reached the directory. See [the limit](#the-limit-that-protects-the-directory) |
| "Nobody could become an administrator" at the start | The directory is the only way to sign in, and no administrator is named. Fill `AdminUsers` or `PermissionGroups:SuperAdmin` |

## Windows sign-in

**What it is.** Somebody who has signed in to an office computer clicks "Sign in with Windows" and is in, without typing a password. The browser
proves to LetsMeet who is signed in to Windows. The technique behind it is called Kerberos.

**When to take it.** When all of this is true: the office computers belong to an Active Directory, people use LetsMeet from these computers, and
LetsMeet runs on one server that browsers reach directly, without a proxy. Otherwise take the company directory with name and password, or
[Microsoft](#microsoft).

This way is the hardest to set up. It has not been tried against a real domain yet, so plan time for a test, and keep another way switched on.

**What to ask the domain's administrator for.** Everything from
[the list for the directory](#what-to-ask-the-directorys-administrator-for), and these three:

1. **The DNS name of the domain**, for example `corp.example.com`.
2. **An entry that connects the address of LetsMeet with the account that runs it**, called a service principal name (SPN). On Windows, an
   administrator of the domain runs this, with the real address and the account under which LetsMeet runs:

   ```
   setspn -S HTTP/letsmeet.corp.example.com EXAMPLE\letsmeet-service
   ```

   If LetsMeet runs on Linux, ask for a keytab, a file with the key of this account.
3. **A rule for the browsers** that LetsMeet is a site of the company. Without it, browsers do not send the Windows account. For Microsoft Edge this
   is the policy `AuthServerAllowlist`, and on Windows the list "Local intranet" of the internet options.

### Settings for Windows

The settings of the [directory](#settings-for-the-directory) are needed as well, with the type `ActiveDirectory`. LetsMeet looks up name, email and
groups there. This is also so when `LoginSettings:Directory:Enabled` is `false`; then people have the Windows button only, and no form for the office
password.

| Setting | Type | Default | Description |
|---|---|---|---|
| `LoginSettings:Windows:Enabled` | true or false | `false` | Switches this way on |
| `LoginSettings:Windows:Domain` | text | empty, required | The DNS name of the domain. People of other domains are refused |
| `LoginSettings:Windows:ProxyKeepsConnections` | true or false | `false` | Only `true` when a proxy stands in front and gives every browser a connection of its own, see [below](#windows-sign-in-and-proxies) |

```
LoginSettings__Windows__Enabled=true
LoginSettings__Windows__Domain=corp.example.com
```

On Linux, two more things are needed:

- **The keytab.** The environment variable `KRB5_KTNAME` names the file.
- **The Kerberos library**, which .NET does not bring. Its package is `libgssapi-krb5-2` on Debian and Ubuntu, `krb5-libs` on Red Hat and Fedora, and
  `krb5` on openSUSE.

### Check the Windows sign-in

Open LetsMeet on an office computer, with its full name in the address, and click "Sign in with Windows". Then do the same on a computer that is not
in the domain. There it must not work.

### What usually goes wrong with Windows

| What you see | Why, and what to do |
|---|---|
| The browser opens a small window and asks for a name and a password | It does not count LetsMeet as a site of the company, or the service principal name is missing or belongs to another account. `setspn -Q HTTP/letsmeet.corp.example.com` shows whose it is |
| It works with the name of the computer and not with the address people use | The service principal name must be for the address that people type |
| The start stops and names the proxies | `HttpSettings:TrustedProxies` is set. Read [Windows sign-in and proxies](#windows-sign-in-and-proxies) before you change anything |
| It works in the office and not from home | At home, the computer does not reach the domain. Give people a second way, for example the company directory |

## What the three providers have in common

Microsoft, Google and Okta work alike. LetsMeet sends the browser to the provider, the person signs in there, and the provider sends the browser back
with a proof:

![The browser goes to the provider and comes back with a code, which LetsMeet exchanges for the name](diagrams/sign-in-provider.png)

LetsMeet never sees the password. If the provider asks for a second step, such as a code from the phone, that works without any setting here. The
technique is called OpenID Connect.

For each provider you do the same four things:

1. **Tell the provider about LetsMeet**, on its administration page. This is called registering an application.
2. **Enter the return address there.** It is the page of LetsMeet to which the provider sends the browser back. It has to be right to the letter:

   | Provider | Return address |
   |---|---|
   | Microsoft | `https://letsmeet.example.com/api/account/callback/microsoft` |
   | Google | `https://letsmeet.example.com/api/account/callback/google` |
   | Okta | `https://letsmeet.example.com/api/account/callback/okta` |

   Put your own address in place of `letsmeet.example.com`.
3. **Copy an id and a secret** from there into the settings of LetsMeet. The secret is the password of LetsMeet at the provider.
4. **Decide who may come in.** This is the setting `AllowNewUsers`:

   | Value | Who can sign in |
   |---|---|
   | `false` (default) | only people who have an account in LetsMeet already and have connected it with the provider on the page "Account" |
   | `true` | everybody whom the provider lets in. They get an account at the first sign-in |

   In a company you usually want `true`, **and** a provider that lets in your own people only. How to do that is said for each provider.

LetsMeet needs HTTPS for this, and its own address in `HttpSettings:PublicUrl`, for example `https://letsmeet.example.com`. The start stops when this
address begins with `http://`, except on `localhost`.

`LoginSettings:OAuthSettings:SessionDuration` is for all three. It says after how much time people have to go to the provider again, and it is
`12:00:00`, 12 hours. A provider does not tell LetsMeet when somebody has left, so this is also the longest time such a person can stay.

## Microsoft

**What it is.** The account that people have for Microsoft 365, Outlook or Teams. Microsoft's name for the service behind it is Entra ID; until 2023
it was Azure Active Directory.

**When to take it.** When your company uses Microsoft 365, above all when people also work from home.

**What to ask the administrator for.** Somebody has to register LetsMeet in the Microsoft Entra admin center. The role "Application Developer" is
enough for that. Ask for the values of the steps below, and tell them the return address.

### Set up Microsoft

1. Open the [Microsoft Entra admin center](https://entra.microsoft.com) and go to **Entra ID > App registrations > New registration**.
2. Name: `LetsMeet`. Supported account types: **Single tenant only**. A tenant is your company at Microsoft, so only your own people can sign in.
3. Click **Register**. The page "Overview" shows the **Application (client) ID** and the **Directory (tenant) ID**. Copy both.
4. **Manage > Authentication > Add Redirect URI > Web**: enter `https://letsmeet.example.com/api/account/callback/microsoft` with your own address,
   then **Configure**.
5. **Manage > Certificates & secrets > Client secrets > New client secret**. Choose how long it is valid, then copy the text in the column **Value**
   at once. Microsoft shows it only this one time. The column "Secret ID" is not what you need.
6. Write the day on which the secret ends into a calendar. On that day the sign-in stops working until there is a new one.

| Setting | Type | Default | Description |
|---|---|---|---|
| `LoginSettings:OAuthSettings:Microsoft:Enabled` | true or false | `false` | Switches this way on |
| `LoginSettings:OAuthSettings:Microsoft:AppId` | text | empty, required | The Application (client) ID |
| `LoginSettings:OAuthSettings:Microsoft:AppSecret` | text | empty, required | The Value of the client secret. A secret |
| `LoginSettings:OAuthSettings:Microsoft:TenantId` | text | empty, required | The Directory (tenant) ID, recommended. `organizations`: people of all companies at Microsoft. `common`: these, and private Microsoft accounts |
| `LoginSettings:OAuthSettings:Microsoft:AllowNewUsers` | true or false | `false` | See [above](#what-the-three-providers-have-in-common) |

```
HttpSettings__PublicUrl=https://letsmeet.example.com
LoginSettings__OAuthSettings__Microsoft__Enabled=true
LoginSettings__OAuthSettings__Microsoft__AppId=00000000-0000-0000-0000-000000000000
LoginSettings__OAuthSettings__Microsoft__AppSecret=...
LoginSettings__OAuthSettings__Microsoft__TenantId=11111111-1111-1111-1111-111111111111
LoginSettings__OAuthSettings__Microsoft__AllowNewUsers=true
```

**Only some people of the company.** In the admin center, open **Entra ID > Enterprise apps > LetsMeet > Properties**, set **Assignment required?** to
**Yes**, and name the people or groups under **Users and groups**.

### Check Microsoft

Restart LetsMeet, open the sign-in page in a private window and click "Continue with Microsoft". After the page of Microsoft you should be back in
LetsMeet, signed in.

### What usually goes wrong with Microsoft

| What you see | Why, and what to do |
|---|---|
| `AADSTS50011` on the page of Microsoft | The return address is not the registered one. Compare every letter: `https`, upper and lower case, no `/` at the end. If the address in the message is wrong, correct `HttpSettings:PublicUrl` |
| Microsoft accepts you, and LetsMeet says that there is no account | `AllowNewUsers` is `false`, and this Microsoft account is not connected with an account of LetsMeet |
| It worked for months and then stops for everybody | The client secret has ended. Make a new one and restart |
| "Approval required" | Your company allows applications only after an administrator has agreed. An administrator opens the app registration, **API permissions**, and grants consent |

## Google

**What it is.** The account that people have for Gmail or Google Workspace. Google Workspace is the paid version for companies and schools.

**When to take it.** When your company or school uses Google Workspace. For a public group it works with private Google accounts too, but read the
warning below first.

**What to ask the administrator for.** A project in the Google Cloud console, or the right to create one. It costs nothing for this purpose.

### Set up Google

1. Open the [Google Cloud console](https://console.cloud.google.com), choose or create a project, and go to **Google Auth Platform**. The first time,
   it asks for a name for the application and an email address for questions.
2. On the page **Audience**, choose who can use it:

   | Audience | Who gets in |
   |---|---|
   | **Internal** | only people of your Google Workspace. Take this one when you have it |
   | **External** | everybody with a Google account |

   With "External", Google calls the application a test until you click **Publish app** on the same page. This does not keep anybody out: the list of
   test users does not count for an application that asks only for the name, the email address and the profile, and LetsMeet asks for no more.

3. **Clients > Create client**, application type **Web application**. Under "Authorized redirect URIs", enter
   `https://letsmeet.example.com/api/account/callback/google` with your own address. Google does not accept an IP address or a name without a public
   ending, such as `letsmeet.local`.
4. Copy the **Client ID** and the **Client secret** at once. Google shows the secret only this one time.

| Setting | Type | Default | Description |
|---|---|---|---|
| `LoginSettings:OAuthSettings:Google:Enabled` | true or false | `false` | Switches this way on |
| `LoginSettings:OAuthSettings:Google:AppId` | text | empty, required | The Client ID |
| `LoginSettings:OAuthSettings:Google:AppSecret` | text | empty, required | The Client secret. A secret |
| `LoginSettings:OAuthSettings:Google:AllowNewUsers` | true or false | `false` | See [above](#what-the-three-providers-have-in-common) |

```
HttpSettings__PublicUrl=https://letsmeet.example.com
LoginSettings__OAuthSettings__Google__Enabled=true
LoginSettings__OAuthSettings__Google__AppId=000000000000-example.apps.googleusercontent.com
LoginSettings__OAuthSettings__Google__AppSecret=...
LoginSettings__OAuthSettings__Google__AllowNewUsers=true
```

**Warning:** with the audience "External" and `AllowNewUsers` on `true`, everybody in the world with a Google account can come in. LetsMeet has no
setting for a list of allowed domains. For a company, take "Internal".

### Check Google

Restart LetsMeet and click "Continue with Google" in a private window. With "Internal", also try a private Gmail account. Google must refuse it.

### What usually goes wrong with Google

| What you see | Why, and what to do |
|---|---|
| `redirect_uri_mismatch` | The return address is not the registered one. Compare every letter, and `HttpSettings:PublicUrl` |
| You have corrected it, and the message is still there | Google says that a change can take five minutes to a few hours |
| `org_internal` | The audience is "Internal", and this account does not belong to your Workspace. This is how it should be for strangers |

## Okta

**What it is.** A service that companies use for one sign-in to all their applications. If you have it, you know its page with the tiles.

**When to take it.** When your company uses Okta.

**What to ask the administrator for.** An application in the Okta Admin Console. Give them the return address, and ask for the three values below.

### Set up Okta

1. In the Okta Admin Console, open **Applications > Applications > Create App Integration**. Choose **OIDC - OpenID Connect** and **Web Application**.
2. Sign-in redirect URI: `https://letsmeet.example.com/api/account/callback/okta` with your own address.
3. Assignments: choose who may use LetsMeet, everybody in the company or selected groups. Okta refuses all others.
4. Save. The tab **General** shows the **Client ID** and the **client secret**.

| Setting | Type | Default | Description |
|---|---|---|---|
| `LoginSettings:OAuthSettings:Okta:Enabled` | true or false | `false` | Switches this way on |
| `LoginSettings:OAuthSettings:Okta:AppId` | text | empty, required | The Client ID |
| `LoginSettings:OAuthSettings:Okta:AppSecret` | text | empty, required | The client secret. A secret |
| `LoginSettings:OAuthSettings:Okta:OktaDomain` | address | empty, required | The address of your company at Okta, for example `https://example.okta.com` |
| `LoginSettings:OAuthSettings:Okta:IssuerUrl` | address | empty | Only when the administrator gives you one, for example `https://example.okta.com/oauth2/default` |
| `LoginSettings:OAuthSettings:Okta:AllowNewUsers` | true or false | `false` | See [above](#what-the-three-providers-have-in-common) |

```
HttpSettings__PublicUrl=https://letsmeet.example.com
LoginSettings__OAuthSettings__Okta__Enabled=true
LoginSettings__OAuthSettings__Okta__AppId=...
LoginSettings__OAuthSettings__Okta__AppSecret=...
LoginSettings__OAuthSettings__Okta__OktaDomain=https://example.okta.com
LoginSettings__OAuthSettings__Okta__AllowNewUsers=true
```

### Check Okta

Restart LetsMeet and click "Continue with Okta" in a private window. Then try a person who is not assigned. Okta must refuse this person.

### What usually goes wrong with Okta

| What you see | Why, and what to do |
|---|---|
| Okta says that the return address is not allowed | It is not the registered one. Compare every letter, and `HttpSettings:PublicUrl` |
| Okta says that the person is not assigned | Open the application in Okta, tab **Assignments**, and add the person or a group |
| It fails for everybody after the page of Okta | `OktaDomain` must be the address of the company, without `-admin` in the name and without a path. Leave `IssuerUrl` empty unless you know that you need it |

## In detail

### Sessions

After the sign-in, the browser has a cookie with a random secret. The database has only a hash of it, so a copy of the database does not let anybody
in. Scripts in the page cannot read the cookie.

| Setting | Default | Description |
|---|---|---|
| `LoginSettings:SessionDuration` | `14.00:00:00` | 14 days without using LetsMeet, then a new sign-in. Each use starts the time again. For accounts of LetsMeet and of the directory |
| `LoginSettings:OAuthSettings:SessionDuration` | `12:00:00` | 12 hours after a sign-in at a provider, also when somebody uses LetsMeet all the time |
| `LoginSettings:SessionCheckInterval` | `00:00:30` | How long another server may take to notice that a session has ended. Between a second and a day |

The page "Account" lists where somebody is signed in, for example "Chrome on Windows", and ends single sessions. Disabling an account, a new password
and "Sign out" end sessions on every server, and open pages with live comments lose their connection within half a minute.

### The limits for wrong passwords

They are counted in the database, so they hold on all servers together. They look back over `Window`. All begin with `LoginSettings:Limits:`.

| Setting | Default | Counts |
|---|---|---|
| `Window` | `00:15:00` | the time in which tries are counted, and so the longest wait |
| `LocalMaxFailures` | `5` | wrong passwords for one LetsMeet account from one address |
| `DirectoryMaxFailures` | `3` | wrong passwords for one directory name from one address |
| `DirectoryMaxFailuresFromAllClients` | `4` | wrong passwords for one directory name from everywhere |
| `MaxFailuresPerClient` | `100` | wrong passwords from one address, for all names |
| `MaxRequestsPerClient` | `20` | registrations and requests for mails from one address |

An address is the IP address of the visitor, and for IPv6 the network it belongs to (`/48`). Behind a proxy, LetsMeet knows it only when the proxy is
named in `HttpSettings:TrustedProxies`. Otherwise all visitors count as one, see [Proxies and sticky sessions](Proxies-and-Sticky-Sessions.md).

### The limit that protects the directory

Most directories lock an account after a number of wrong passwords, and then the person cannot use the office computer either. LetsMeet stops before
that. It passes on at most 4 wrong passwords for a name in 15 minutes, wherever they come from.

Ask your administrator after how many the directory locks. `DirectoryMaxFailuresFromAllClients` must be lower than that number. The directory also
counts wrong passwords from other places, so leave some room. If it locks after 10, the 4 is fine. If it locks after 3, take 2 for this setting and
for `DirectoryMaxFailures`.

### Who is the same person

LetsMeet recognizes people by an id that never changes, and never by their name or their email address:

| Way | Known by |
|---|---|
| Active Directory | `objectGUID` |
| OpenLDAP | `entryUUID` |
| Microsoft | the tenant and the object id of the person in it |
| Google, Okta | the provider and its own id of the person (`sub`) |

Somebody who gets a new name after a wedding keeps the account. Somebody who gets the freed name of a former colleague gets a new, empty one.

User names are unique in LetsMeet. When Anna from the directory arrives and a local account is already called `anna`, she gets `anna-2`. She still
signs in with `anna` under "Company account".

An account from a provider is never joined with another one because the email address is the same. Otherwise somebody could take over an account by
giving the provider a foreign address. The person connects the two on the page "Account" under the linked logins, and has to confirm it with the
password.

### Permissions from the directory

- `AdminUsers` and `PermissionGroups` count only for people from the directory. A local account with the name of a directory administrator gets
  nothing.
- LetsMeet compares them at every sign-in and every `RecheckInterval`. Who leaves the group loses the permission. One that an administrator of
  LetsMeet has given on the page "Users" stays.
- In Active Directory, people in groups inside a group count too. In OpenLDAP, only direct members do.
- The last administrator stays one, also when they leave the group. The log warns instead.
- `Public` cannot have a group, because everybody has it. A permission that LetsMeet does not know stops the start with a sentence.

### When the directory does not answer

People who are signed in go on working for up to 8 hours after the last answer (`OfflineLimit`). Nobody new can sign in with the directory, and the
sign-in page says that it cannot be reached. LetsMeet accounts and providers work as before. For this case it is good to have one administrator with a
LetsMeet account.

`/health/ready` stays 200, so a proxy keeps the servers in use.

### Who becomes the first administrator

| Ways that are on | The first administrator |
|---|---|
| Name and password | whoever fills in the form on the sign-in page of the new installation |
| Not name and password, but a provider | the first person who signs in through the provider |
| A directory | everybody in `AdminUsers` and in the groups of `PermissionGroups:SuperAdmin`, in addition to the rows above |

### Other names in the directory

Only for directories in which things have other names than usual. All begin with `LoginSettings:Directory:Names:` and are empty as shipped. Empty
means the usual name of the type:

| Setting | Active Directory | OpenLDAP | Description |
|---|---|---|---|
| `UserFilter` | `(&(objectCategory=person)(objectClass=user))` | `(objectClass=person)` | finds people and nothing else |
| `UserName` | `sAMAccountName` | `uid` | the login name |
| `Id` | `objectGUID` | `entryUUID` | the id that never changes. Do not change this setting later, or everybody gets a new account |
| `DisplayName` | `displayName` | `cn` | the name to show |
| `Email` | `mail` | `mail` | the email address |
| `Disabled` | `userAccountControl` | `pwdAccountLockedTime` | who is disabled. Another attribute has to be `TRUE` for them |
| `GroupMember` | not used | `member`, `uniqueMember`, `memberUid` | the members of a group |

LetsMeet does not follow references to other directory servers. In Active Directory, an account whose end date has passed counts as disabled.

With `StartTls` and LetsMeet on Windows, sign-ins wait for each other. Take `Ldaps` there when you can. On Linux, the directory needs the library
`libldap` on the server.

### Windows sign-in and proxies

Windows proves who somebody is for a connection, not for each request. Many proxies use one connection for several visitors. Then one visitor could
get the account of another. So LetsMeet refuses to start when the Windows sign-in is on and `HttpSettings:TrustedProxies` has an entry. It also
refuses a Windows sign-in that carries the headers of a proxy.

If your proxy gives every browser a connection of its own to LetsMeet, set `ProxyKeepsConnections` to `true`. If you do not know whether it does, it
probably does not.

The Windows sign-in does not work over HTTP/2.

### The secret of a provider

A client secret is a password, so treat it like one: not in a file that goes into version control, and with a new one before the old one ends.
Microsoft and Google allow two secrets at the same time. Make the new one, put it into the settings, restart, and then delete the old one.

LetsMeet uses the "authorization code flow" with PKCE, asks for `openid`, `profile` and `email`, and does not keep the tokens of the provider.

### The keys behind the cookies

The keys that protect the cookies are in the database, so all servers have the same ones. As shipped they are not encrypted there. They alone let
nobody in, because the secret of a session is missing. To encrypt them, give every server the same certificate:

| Setting | Default | Description |
|---|---|---|
| `LoginSettings:KeyCertificate:Path` | empty | a file in the format PKCS #12 (`.pfx`) with an RSA certificate and its private key |
| `LoginSettings:KeyCertificate:Password` | empty | the password of the file. A secret |

## Sources

- Active Directory:
  [LDAP over SSL with a certificate](https://learn.microsoft.com/troubleshoot/windows-server/active-directory/enable-ldap-over-ssl-3rd-certification-authority),
  [account lockout threshold](https://learn.microsoft.com/previous-versions/windows/it-pro/windows-10/security/threat-protection/security-policy-settings/account-lockout-threshold)
- LDAP: [`entryUUID`, RFC 4530](https://www.rfc-editor.org/rfc/rfc4530), [TLS in OpenLDAP](https://www.openldap.org/doc/admin26/tls.html)
- Windows: [Windows authentication in ASP.NET Core](https://learn.microsoft.com/aspnet/core/security/authentication/windowsauth),
  [the policy `AuthServerAllowlist` of Microsoft Edge](https://learn.microsoft.com/deployedge/microsoft-edge-policies/authserverallowlist)
- Microsoft: [register an application](https://learn.microsoft.com/entra/identity-platform/quickstart-register-app),
  [add a redirect URI](https://learn.microsoft.com/entra/identity-platform/how-to-add-redirect-uri),
  [add credentials](https://learn.microsoft.com/entra/identity-platform/how-to-add-credentials),
  [rules for redirect URIs](https://learn.microsoft.com/entra/identity-platform/reply-url),
  [restrict an application to some people](https://learn.microsoft.com/entra/identity-platform/howto-restrict-your-app-to-a-set-of-users),
  [the values for the tenant](https://learn.microsoft.com/entra/identity-platform/v2-protocols-oidc)
- Google: [clients](https://support.google.com/cloud/answer/15549257), [audience](https://support.google.com/cloud/answer/15549945),
  [OpenID Connect](https://developers.google.com/identity/openid-connect/openid-connect)
- Okta: [create an app integration](https://help.okta.com/en-us/content/topics/apps/apps_app_integration_wizard_oidc.htm),
  [assign people](https://help.okta.com/en-us/content/topics/apps/apps-assign-applications.htm),
  [authorization servers](https://developer.okta.com/docs/concepts/auth-servers/)
