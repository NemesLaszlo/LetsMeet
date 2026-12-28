# Use inside a company

LetsMeet fits a company that wants a place for lunches, after-work meetups and sports groups. This page is a recipe: what to set so that colleagues
come in with the account they have, strangers stay out, and somebody looks after it. Each step links to the page that explains it.

A club that has its own Microsoft 365 or Google Workspace can follow it too.

- [Step by step](#step-by-step)
- [A complete example](#a-complete-example)
- [Without typing a password](#without-typing-a-password)
- [When somebody leaves](#when-somebody-leaves)
- [Check that it works](#check-that-it-works)
- [What to tell people](#what-to-tell-people)

## Step by step

1. **Create the first administrator** with a name and a password, before others can reach LetsMeet, see [First start](First-Start.md). Keep this
   account. When the directory or the provider is away one day, it still works.
2. **Close the registration.** As shipped, everybody who can open the page can create an account. Set `LoginSettings:Local:AllowRegistration` to
   `false`, or switch it off on the page Administration > Settings.
3. **Choose where your people come from:**

   | You have | Take |
   |---|---|
   | Active Directory or another LDAP directory, and LetsMeet runs in the same network | [Company directory](Sign-In.md#company-directory-active-directory-or-ldap) |
   | Okta | [Okta](Sign-In.md#okta) |
   | Microsoft 365 | [Microsoft](Sign-In.md#microsoft), with the id of your tenant |
   | Google Workspace | [Google](Sign-In.md#google), with the audience "Internal" |

   With one of the last three, also set `AllowNewUsers` to `true`. Otherwise nobody gets an account at the first sign-in.
4. **Decide who looks after it.** With a directory, make two groups there, for example "LetsMeet Admins" and "LetsMeet Moderators", and name them in
   `PermissionGroups`. With Microsoft, Google or Okta, groups give nothing. An administrator gives the permissions on the page "Users", see
   [Permissions](Permissions.md).
5. **Enter the mail server of the company**, see [Email](Email.md). Then people with a confirmed address hear when an activity
   is canceled or moved.
6. **Give LetsMeet its address**, `HttpSettings:PublicUrl`, and name the proxy in front of it, if there is one, see
   [Proxies and sticky sessions](Proxies-and-Sticky-Sessions.md).
7. **Enter your name, your logo and the links** to your privacy text and to a contact on the page Administration > Settings.

## A complete example

A company with an Active Directory, a mail server and a proxy, as environment variables:

```
HttpSettings__PublicUrl=https://letsmeet.example.com
HttpSettings__TrustedProxies__0=10.20.30.4

LoginSettings__Local__AllowRegistration=false
LoginSettings__Directory__Enabled=true
LoginSettings__Directory__Type=ActiveDirectory
LoginSettings__Directory__Host=dc1.example.com
LoginSettings__Directory__LdapRoot=OU=Staff,DC=example,DC=com
LoginSettings__Directory__User=EXAMPLE\letsmeet-reader
LoginSettings__Directory__Password=...
LoginSettings__Directory__PermissionGroups__SuperAdmin__0=CN=LetsMeet Admins,OU=Groups,DC=example,DC=com
LoginSettings__Directory__PermissionGroups__Moderator__0=CN=LetsMeet Moderators,OU=Groups,DC=example,DC=com

EmailSettings__SmtpHost=smtp.example.com
EmailSettings__SmtpUser=letsmeet
EmailSettings__SmtpPassword=...
EmailSettings__FromEmail=letsmeet@example.com
```

The two passwords belong into the secret store of your platform.

## Without typing a password

On office computers of an Active Directory, people can come in with one click, see [Windows sign-in](Sign-In.md#windows-sign-in). It needs all of
this:

- one server, and browsers reach it directly without a proxy,
- computers that belong to the domain,
- an administrator of the domain who makes an entry there and a rule for the browsers.

It is the hardest way to set up. Begin with the directory and a password, and add this later if people ask for it.

## When somebody leaves

Usually the person is disabled in the directory, at Microsoft, at Google or at Okta. LetsMeet then does this:

| | What happens |
|---|---|
| New sign-in | refused, because the directory or the provider refuses it |
| Open pages | with a directory, the session ends within 15 minutes. With a provider it can last until 12 hours after the last sign-in, because a provider does not tell LetsMeet |
| The person's activities, page and comments | **stay as they are.** LetsMeet cannot know whether they should go |

So somebody has to decide about the rest. Somebody with the permission "Manage users" opens the page Administration > Users and does one of these:

| | Activities that are still to come |
|---|---|
| **Delete the account.** Usually the right thing | are deleted, and everybody who wanted to go gets a mail |
| **Disable the account** | disappear, and nobody gets a mail |

If a colleague should take over an activity, ask them to create it again first. An activity cannot be handed to another host.

Put "LetsMeet" on the list of things to do when somebody leaves.

## Check that it works

1. Sign in with your office account in a private window.
2. Ask a colleague from the moderators' group to sign in. They should see "Moderation" at the top.
3. Open the sign-in page. "Create an account" must be missing.
4. Create an activity, let a colleague with a confirmed address join, and cancel it. The colleague should get a mail within a minute.
5. Try an account that should not get in, for example a private Google account. It must be refused.

## What to tell people

- Everybody who is signed in sees every activity, who goes to it, and all comments. There are no private activities. See [Privacy](Privacy.md).
- With a company directory, the name and the email address come from there and cannot be changed in LetsMeet. Colleagues do not see the email address.
- Everybody can download their own data and delete their account on the page "Account".
