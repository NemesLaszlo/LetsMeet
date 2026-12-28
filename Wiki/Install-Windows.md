# Install on Windows

LetsMeet runs on Windows as a service: it starts with the computer, also when nobody signs in, and Windows starts it again after a crash. A script
does the installation. You build LetsMeet first, on the server or on another computer.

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

![What runs where on a Windows server, with the folders and the ports](diagrams/install-windows.png)

## Before you start

| Where | What |
|---|---|
| The computer that builds | Git, the [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0) and [Node.js](https://nodejs.org/en/download) 24.15 or newer |
| The server | the [ASP.NET Core Runtime 10](https://dotnet.microsoft.com/download/dotnet/10.0), and an account that is an administrator of this computer |

It can be the same computer. If nobody can install the runtime on the server, there is [a way without it](#without-net-on-the-server).

All commands below are for PowerShell, the window for commands that comes with Windows.

## Install it

1. **Get the source code** and build LetsMeet:

   ```powershell
   git clone --recurse-submodules https://github.com/NemesLaszlo/LetsMeet.git
   cd LetsMeet\Backend\package
   ./publish.ps1
   ```

   This takes some minutes. At the end it says where the result is:

   ```
   LetsMeet for win-x64 is in C:\Source\LetsMeet\Backend\package\publish\win-x64
   Copy this folder to the server and run there, in a PowerShell that was started as administrator:  ./service.ps1 install
   ```

   If PowerShell says that running scripts is disabled, use `powershell -ExecutionPolicy Bypass -File publish.ps1`.
2. **Copy the folder `win-x64` to the server**, for example to `C:\Install\LetsMeet`.
3. **Install.** On the server, right-click PowerShell in the start menu, choose "Run as administrator", and run:

   ```powershell
   cd C:\Install\LetsMeet
   ./service.ps1 install
   ```

   The script names each step, and at the end it says:

   ```
   LetsMeet runs. With the settings it comes with, it answers only on this computer: http://localhost:5300
   Open it now and create the administrator: the first visitor can do that, whoever it is.
   ```

   To keep the data on another disk, name a folder the first time: `./service.ps1 install -DataFolder D:\LetsMeet`.
4. **Create the administrator.** Open `http://localhost:5300` on the server and fill in the form, see [First start](First-Start.md).
5. **Open it for others**, see [HTTPS and the proxy](#https-and-the-proxy).

You can run `install` as often as you like, also to finish what was interrupted.

## Change a setting

The settings are in `C:\Program Files\LetsMeet\appsettings.json`. The file explains each of them.

1. Start the editor as administrator, otherwise it cannot save the file.
2. Change the value. A backslash is written twice: `D:\\LetsMeet`.
3. Restart LetsMeet:

   ```powershell
   Restart-Service LetsMeet
   ```

4. Look at the newest file in `C:\ProgramData\LetsMeet\logs`. If LetsMeet does not start, the reason is in its last lines, see
   [When it does not start](Install.md#when-it-does-not-start).

There may be passwords in this file, so the script lets only administrators, Windows itself and the service read it.

## HTTPS and the proxy

As shipped, only the server itself can open LetsMeet. A web server on the same computer lets others in, with HTTPS. On Windows, this can be
[IIS](Proxies-and-Sticky-Sessions.md#iis), the web server of Windows, or [nginx](Proxies-and-Sticky-Sessions.md#nginx).

It passes the requests on to `http://127.0.0.1:5300`. In `appsettings.json`, name it in the section `HttpSettings`:

```json
"PublicUrl": "https://letsmeet.example.com",
"TrustedProxies": [ "127.0.0.1" ]
```

Restart LetsMeet. In the firewall of Windows, open port 443 for the web server, and leave 5300 closed.

The [sign-in with Windows](Sign-In.md#windows-sign-in) is the exception. It does not work behind most proxies, and needs
[HTTPS without a proxy](#https-without-a-proxy).

## Update, backup and restore

Build the new version, copy the folder to the server and run `./service.ps1 install` there. Your settings and your data stay. Make a backup first.
[Upgrade and backup](Upgrade-and-Backup.md) has the commands.

## Remove it

```powershell
./service.ps1 remove
```

It answers:

```
The service and the program are removed.
The settings in C:\Program Files\LetsMeet and the data in C:\ProgramData\LetsMeet are still there. "install" would go on with them.
```

Below that it shows the command that deletes these two folders as well. **This deletes the database and the pictures, and nothing brings them back.**

## When something goes wrong

These sentences come from the scripts. The sentences of LetsMeet itself are on [When it does not start](Install.md#when-it-does-not-start).

| What you see | What to do |
|---|---|
| `Only an administrator can do this.` | right-click PowerShell in the start menu, choose "Run as administrator", and try again |
| `Backend/submodules/CommonLibraries is empty.` | run `git submodule update --init` in the folder `LetsMeet` |
| `The pages were not built. The reason is above.` | often Node.js is too old. The line names the version that you have |
| `... is missing. Run service.ps1 in the folder publish\win-x64 or publish\win-arm64 that publish.ps1 made.` | you are in the folder of the source code. Go to the folder that you copied |
| `LetsMeet cannot start, and is switched off now. The reason is above.` | the settings are wrong, the database does not answer, or .NET is missing. Correct it and run the same command again |
| `LetsMeet did not start, and is switched off now.` | the end of the log is above this line. If there is no reason, start `LetsMeet.exe` in `C:\Program Files\LetsMeet` by hand: it says it, and Ctrl+C stops it |
| `Windows still lists the service.` | close the window "Services" and the Task Manager |

## In detail

### What the script does

1. It stops the service and switches it off, so that a restart of the computer cannot start half of a program.
2. It copies the program to `C:\Program Files\LetsMeet` and removes the files that only the old version had. A file that you put there yourself, such
   as a certificate, stays.
3. The first time, it writes the settings, with your data folder and with a log in files. Later it leaves your values as they are.
4. It checks the settings and updates the database. This happens before the service starts, because Windows gives a service only about 30 seconds.
5. It lets the service start with the computer, a little after the others, and again after a crash: twice after 10 seconds, then after a minute.
6. It starts the service and waits until it answers.

### The account of the service

LetsMeet runs under `NT SERVICE\LetsMeet`. Windows makes this account for the service. It has no password, can read the program and the settings, and
can write only into the data folder.

The sign-in with the [company directory](Sign-In.md#company-directory-active-directory-or-ldap) and a password works with this account. Two things may
need an account of the domain, such as `EXAMPLE\letsmeet-service`: the [sign-in with Windows](Sign-In.md#windows-sign-in), where it is the account
with the service principal name, and a SQL Server that knows LetsMeet by an account of the domain.

1. Open the window "Services", then LetsMeet > Properties > Log On, and choose the account.
2. Run `./service.ps1 install` again. It gives the account its rights. An update keeps it.

A database server that knows people by their Windows login has to let in two: the account of the service, and you, because the script updates the
database under your name. Other computers see `NT SERVICE\LetsMeet` as the account of the server.

### The certificate of the directory

If the directory of your company has a certificate from an authority of its own, LetsMeet has to know this authority. There are two ways:

- Windows trusts it already, as on most computers of a domain. Then nothing is needed.
- Otherwise put the file in the PEM format next to the program, for example `C:\Program Files\LetsMeet\company-ca.pem`, and name it in
  `LoginSettings:Directory:CaCertificatesPath`. An update leaves it there.

The other settings are on [Set up the directory](Sign-In.md#set-up-the-directory).

### HTTPS without a proxy

For the sign-in with Windows, browsers have to reach LetsMeet directly, so it needs the certificate itself:

1. Create the administrator first, as above.
2. Put the certificate with its key into the folder of the program, as a file in the format `.pfx`.
3. In `appsettings.json`, change the address in `HttpSettings`, and add a section `Kestrel`. This is the name of the web server inside LetsMeet:

   ```json
   "HttpSettings": {
     "Urls": [ "https://+:443" ]
   },
   "Kestrel": {
     "EndpointDefaults": {
       "Protocols": "Http1"
     },
     "Certificates": {
       "Default": {
         "Path": "C:\\Program Files\\LetsMeet\\letsmeet.pfx",
         "Password": "..."
       }
     }
   },
   ```

   Leave the other values of `HttpSettings` as they are. `TrustedProxies` has to stay empty. `Http1` is there because the sign-in with Windows does
   not work over HTTP/2.
4. Open the port in the firewall, and restart LetsMeet:

   ```powershell
   New-NetFirewallRule -DisplayName LetsMeet -Direction Inbound -Protocol TCP -LocalPort 443 -Action Allow
   Restart-Service LetsMeet
   ```

The file with the settings now holds the password of the certificate. Before the certificate ends, replace the file and restart LetsMeet.

### Move the data folder

1. Stop the service: `Stop-Service LetsMeet`.
2. Copy the folder to its new place.
3. Change `DataFolder` in the settings, with double backslashes. The log has a path of its own, under `Serilog:WriteTo`.
4. Run `./service.ps1 install` without `-DataFolder`. It gives the service the right to write there.

A new folder made by the script can be read by administrators, Windows and the service only. A folder that existed before keeps its rights, so check
who can read it: `icacls "D:\LetsMeet"`. The data of the members is in it.

### Without .NET on the server

```powershell
./publish.ps1 win-x64 -SelfContained
```

The folder then has .NET in it. Security fixes for .NET arrive only when you build and install again, so take this way only when you have to.

### For another kind of computer

`./publish.ps1 win-arm64` builds for Windows on ARM processors, and `linux-x64` or `linux-arm64` for a Linux server.

### The log

LetsMeet writes a file for each day into the folder `logs` and keeps 14 of them. The setting is `Serilog:WriteTo`. The list of Windows Services only
says that LetsMeet runs, not why it does not.

## Sources

- [Certificates for Kestrel](https://learn.microsoft.com/aspnet/core/fundamentals/servers/kestrel/endpoints), the web server inside LetsMeet
