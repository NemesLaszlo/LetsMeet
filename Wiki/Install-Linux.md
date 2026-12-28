# Install on Linux

LetsMeet runs on Linux as a service of systemd, the part of most Linux systems that starts and watches programs. It starts with the computer and again
after a crash. A script does the installation. You build LetsMeet first, on the server or on another computer.

Not sure whether this is the right way? See [Which way to take](Install.md#which-way-to-take).

- [Before you start](#before-you-start)
- [Install it](#install-it)
- [Change a setting](#change-a-setting)
- [HTTPS and the proxy](#https-and-the-proxy)
- [Update, backup and restore](#update-backup-and-restore)
- [Remove it](#remove-it)
- [When something goes wrong](#when-something-goes-wrong)
- [In detail](#in-detail)
- [Sources](#sources)

![What runs where on a Linux server, with the folders and the ports](diagrams/install-linux.png)

## Before you start

| Where | What |
|---|---|
| The computer that builds | Git, the [.NET SDK 10](https://learn.microsoft.com/dotnet/core/install/linux) and [Node.js](https://nodejs.org/en/download) 24.15 or newer |
| The server | the ASP.NET Core Runtime 10, systemd, and the right to use `sudo`, which runs a command as administrator |

It can be the same computer. The runtime comes from the packages of your system:

| System | Command |
|---|---|
| Ubuntu 24.04 and newer | `sudo apt-get update && sudo apt-get install -y aspnetcore-runtime-10.0` |
| Red Hat Enterprise Linux 8 to 10, CentOS Stream, Fedora | `sudo dnf install aspnetcore-runtime-10.0` |
| Debian, older Ubuntu and others | the same package, after a step that [Microsoft describes](https://learn.microsoft.com/dotnet/core/install/linux) |

If nobody can install it on the server, there is [a way without it](#without-net-on-the-server).

## Install it

1. **Get the source code** and build LetsMeet:

   ```bash
   git clone --recurse-submodules https://github.com/NemesLaszlo/LetsMeet.git
   cd LetsMeet/Backend/package
   bash publish.sh linux-x64
   ```

   This takes some minutes. At the end it says where the result is:

   ```
   LetsMeet for linux-x64 is in /home/anna/LetsMeet/Backend/package/publish/linux-x64
   Copy this folder to the server and run there, in the folder:  sudo bash service.sh install
   ```

   For a server with an ARM processor, write `linux-arm64`. On Windows, `./publish.ps1 linux-x64` does the same.
2. **Copy the folder to the server**, unless you built it there:

   ```bash
   scp -r publish/linux-x64 anna@server.example.com:letsmeet-new
   ```

3. **Install.** On the server:

   ```bash
   cd letsmeet-new
   sudo bash service.sh install
   ```

   The script names each step, and at the end it says:

   ```
   LetsMeet runs. With the settings it comes with, it answers only on this computer: http://localhost:5300
   Open it now and create the administrator: the first visitor can do that, whoever it is. If this server has no browser, run this on your own
   computer and open the same address there:  ssh -L 5300:localhost:5300 <user>@<this server>
   ```

4. **Create the administrator.** Most servers have no browser. This command, on your own computer, opens a way to the server that only you can use:

   ```bash
   ssh -L 5300:localhost:5300 anna@server.example.com
   ```

   While it runs, open `http://localhost:5300` on your own computer and fill in the form, see [First start](First-Start.md).
5. **Open it for others**, see [HTTPS and the proxy](#https-and-the-proxy).

You can run `install` as often as you like, also to finish what was interrupted.

## Change a setting

The settings are in `/opt/letsmeet/appsettings.json`. The file explains each of them.

```bash
sudo nano /opt/letsmeet/appsettings.json
sudo systemctl restart letsmeet
```

`restart` comes back when LetsMeet answers, and says when it failed. The log says why, see
[When it does not start](Install.md#when-it-does-not-start):

```bash
journalctl -u letsmeet -n 20
```

There may be passwords in this file. Only root, the administrator of a Linux computer, can write it, and only root and the service can read it.

## HTTPS and the proxy

As shipped, only the server itself can open LetsMeet. A web server on the same computer lets others in, with HTTPS. The settings for
[nginx](Proxies-and-Sticky-Sessions.md#nginx), [Traefik](Proxies-and-Sticky-Sessions.md#traefik) and [HAProxy](Proxies-and-Sticky-Sessions.md#haproxy)
are ready to copy.

It passes the requests on to `http://127.0.0.1:5300`. In `appsettings.json`, name it in the section `HttpSettings`:

```json
"PublicUrl": "https://letsmeet.example.com",
"TrustedProxies": [ "127.0.0.1" ]
```

Restart LetsMeet. In the firewall, open port 443 for the web server, and leave 5300 closed.

On Red Hat, its relatives and Fedora, SELinux forbids a web server to pass requests on until you allow it once:
`sudo setsebool -P httpd_can_network_connect on`.

## Update, backup and restore

Build the new version, copy the folder to the server and run `sudo bash service.sh install` there. Your settings and your data stay. Make a backup
first. [Upgrade and backup](Upgrade-and-Backup.md) has the commands.

## Remove it

```bash
sudo bash service.sh remove
```

It answers:

```
The service and the program are removed.
The settings in /opt/letsmeet and the data in /var/lib/letsmeet are still there. "install" would go on with them.
```

Below that it shows the command that deletes the two folders and the user as well. **This deletes the database and the pictures, and nothing brings
them back.**

## When something goes wrong

These sentences come from the scripts. The sentences of LetsMeet itself are on [When it does not start](Install.md#when-it-does-not-start).

| What you see | What to do |
|---|---|
| `Only root can do this: sudo bash service.sh install` | write `sudo` in front |
| `This computer does not run systemd.` | take [Docker](Install-Docker.md), or start the program `LetsMeet` in the folder by hand |
| `Backend/submodules/CommonLibraries is empty.` | run `git submodule update --init` in the folder `LetsMeet` |
| `The pages were not built. The reason is above.` | often Node.js is too old. The line names the version that you have |
| `... is missing. Run service.sh in the folder publish/linux-x64 or publish/linux-arm64 that publish.sh made.` | you are in the folder of the source code. Go to the folder that you copied |
| `LetsMeet cannot start, and is stopped now. The reason is above. Your data was not touched.` | a setting is wrong or .NET is missing. Correct it and run the same command again |
| `LetsMeet did not start, and is stopped now. The end of its log is above.` | the reason is in these lines, often the database or the port |

## In detail

### What the script does

1. It makes the user `letsmeet`, who has no password and no rights, and the data folder.
2. It stops the service, copies the program to `/opt/letsmeet` and removes the files that only the old version had. A file that you put there
   yourself, such as a certificate, stays.
3. The first time, it writes the settings with the data folder. Later it adds the settings that are new, and keeps your values.
4. It checks the settings. If they are wrong, it stops here, before anything has changed the data.
5. It installs the service and starts it. The new version updates the database at its start, and the script waits until LetsMeet answers.

### What the service may do

The user `letsmeet` can read the program and the settings, and can write only into `/var/lib/letsmeet`. All other folders are read-only for the
service, and it does not see the home folders. Nobody else can look into the data folder.

If you keep the data or the files somewhere else, the service needs the right to write there. This command opens a file for your own changes, which an
update leaves alone:

```bash
sudo systemctl edit letsmeet
```

```ini
[Service]
ReadWritePaths=/mnt/letsmeet
```

Give the folder to the user as well, and start again:

```bash
sudo chown letsmeet:letsmeet /mnt/letsmeet
sudo systemctl restart letsmeet
```

Do not change `/etc/systemd/system/letsmeet.service` itself. Every update replaces it.

### A company directory

LetsMeet asks a [company directory](Sign-In.md#company-directory-active-directory-or-ldap) through a library that .NET does not bring. If it is
missing, `install` says so and names the package. Install it before you switch the directory on, because LetsMeet does not start without it then:

| System | Package |
|---|---|
| Debian and Ubuntu | `libldap2`, on their older versions `libldap-2.5-0` |
| Red Hat, its relatives and Fedora | `openldap` |
| openSUSE | `libldap-2` |

If the directory has a certificate from an authority of your company, copy the file in the PEM format to `/etc/letsmeet/company-ca.pem` and name it in
`LoginSettings:Directory:CaCertificatesPath`. It holds no secret, but the service has to be able to read it:

```bash
sudo install -D -m 0644 company-ca.pem /etc/letsmeet/company-ca.pem
```

### The sign-in with Windows

It also works when LetsMeet runs on Linux, see [Windows sign-in](Sign-In.md#windows-sign-in). The administrator of the domain gives you a keytab, a
file with the key of the service. Whoever has this file can act as LetsMeet, so only root and the service may read it:

```bash
sudo install -o root -g letsmeet -m 0640 letsmeet.keytab /etc/letsmeet.keytab
sudo systemctl edit letsmeet
```

```ini
[Service]
Environment=KRB5_KTNAME=/etc/letsmeet.keytab
```

It also needs a library: the package `libgssapi-krb5-2` on Debian and Ubuntu, `krb5-libs` on Red Hat and Fedora, `krb5` on openSUSE. Browsers have to
reach LetsMeet without a proxy for this way, and the service cannot use a port below 1024. If you want this sign-in at the usual port 443, take a
[Windows server](Install-Windows.md#https-without-a-proxy).

### Without .NET on the server

```bash
bash publish.sh linux-x64 --self-contained
```

The folder then has .NET in it. Security fixes for .NET arrive only when you build and install again, so take this way only when you have to. The
server still needs a few libraries, such as ICU for languages and OpenSSL for encryption. Microsoft
[lists them](https://learn.microsoft.com/dotnet/core/install/linux) for each system.

### Start, stop and log

| Command | What it does |
|---|---|
| `sudo systemctl stop letsmeet` | stops it until the next start of the computer. It gets up to 30 seconds to finish its work |
| `sudo systemctl start letsmeet` | starts it, and comes back when it answers |
| `systemctl status letsmeet` | says whether it runs |
| `journalctl -u letsmeet -f` | shows the log while it grows. Ctrl+C ends that |
| `journalctl -u letsmeet --since today` | the log of today |

After a crash or a failed start, systemd tries again every 10 seconds and does not give up. The system decides how long it keeps the log.

## Sources

- Install .NET: [Ubuntu](https://learn.microsoft.com/dotnet/core/install/linux-ubuntu-install),
  [Debian](https://learn.microsoft.com/dotnet/core/install/linux-debian), [Red Hat](https://learn.microsoft.com/dotnet/core/install/linux-rhel),
  [Fedora](https://learn.microsoft.com/dotnet/core/install/linux-fedora)
