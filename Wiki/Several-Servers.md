# Several servers

One server is enough for most installations of LetsMeet. With two or more, the application goes on when one of them stops, and there is room for more
people at the same time. This page says what the servers have to share, what Redis is for, and what happens when a part is away.

- [What the servers share](#what-the-servers-share)
- [What Redis is for](#what-redis-is-for)
- [Why the proxy has to remember browsers](#why-the-proxy-has-to-remember-browsers)
- [When something is away](#when-something-is-away)
- [Set it up](#set-it-up)
- [Check that it works](#check-that-it-works)
- [Try it on one computer](#try-it-on-one-computer)
- [In detail](#in-detail)
- [Sources](#sources)

## What the servers share

![Two servers behind a proxy, with one database, Redis and one file store](diagrams/several-servers.png)

Every server runs the same application and can answer every request. In front of them stands a proxy, a server that passes each request on to one of
them. Nothing important is kept in the memory of one server, so it does not matter which one you get, and none of them is the main one.

| Part | What it keeps |
|---|---|
| Database | everything that must last: activities, comments, accounts, sessions, limits, mails that wait |
| File store | the photos of the members and the logo |
| Redis | copies for speed, and news on its way from one server to another |

Redis is a small, very fast database that keeps its data in memory. It is made for things that are needed right now and may be gone tomorrow.

## What Redis is for

Anna is connected to server 1 and Ben to server 2, and both look at the same activity. Anna writes a comment. Server 1 saves it in the database, but
it has no line to Ben. Only server 2 has one.

So server 1 calls out through Redis: "there is a new comment on this activity". All servers listen, and server 2 passes it on to Ben. This is called a
backplane.

Redis does not keep the comments. They are in the database before Redis hears of them. If Redis loses one of these calls, Ben's browser notices it and
asks, see [Why no comment is lost](Live-Comments.md#why-no-comment-is-lost).

## Why the proxy has to remember browsers

A live connection begins on one server, and the others do not know it. The proxy therefore has to send all requests of a browser to the same server.
This is called sticky sessions. [Proxies and sticky sessions](Proxies-and-Sticky-Sessions.md) explains it with a picture and has settings for nginx,
Traefik and HAProxy.

It has nothing to do with signing in. Sessions are in the database and are valid on every server.

## When something is away

| Away | What people notice |
|---|---|
| One server | The pages of its browsers say "Reconnecting" for a moment and connect to another server. Nobody has to sign in again |
| Redis | Comments are saved as before. People on other servers get them at the next question of their browser, half a minute later at most |
| File store | Photos do not load and cannot be added. Everything else works |
| Mail server | Mails about activities wait and are tried again. A mail for a forgotten password is not sent, and people have to ask for it again later |
| Database | Nothing works until it is back. If this must not happen, the database needs a second server of its own |

## Set it up

1. **Use a database server**: PostgreSQL, SQL Server or MySQL, see [Databases](Databases.md). SQLite is a file on one computer and cannot be shared.
2. **Install Redis**, close to the servers, best in the same data center.
3. **Use a file store that all servers reach**: a store in the cloud, or a network share that is mounted on every server at the same place, see
   [File stores](File-Stores.md).
4. **Give every server the same settings.** These are the ones that matter here:

   | Setting | Default | Value for several servers |
   |---|---|---|
   | `ConnectionStrings:InternalDbType` | `Sqlite` | `MsSql`, `Postgres` or `MySql` |
   | `ConnectionStrings:InternalDb` | `Data Source=database.db` | the server, the database and the login |
   | `CacheSettings:Type` | `InMemory` | `Redis` |
   | `CacheSettings:RedisCacheSettings:Configuration` | empty | address and options of Redis, for example `redis.example.com:6380,password=...,ssl=true` |
   | `FileStorage:Type` | `Physical` | a store that all servers reach, or `Physical` with the share in `FileStorage:Physical:RootPath` |
   | `HttpSettings:PublicUrl` | empty | the address of the proxy, as people type it |
   | `HttpSettings:TrustedProxies` | empty | the addresses of the proxy |

   As environment variables:

   ```
   ConnectionStrings__InternalDbType=Postgres
   ConnectionStrings__InternalDb=Host=db.example.com;Port=5432;Database=letsmeet;Username=letsmeet;Password=...
   CacheSettings__Type=Redis
   CacheSettings__RedisCacheSettings__Configuration=redis.example.com:6380,password=...,ssl=true
   FileStorage__Physical__RootPath=/mnt/letsmeet
   HttpSettings__PublicUrl=https://letsmeet.example.com
   HttpSettings__TrustedProxies__0=10.20.30.4
   ```

   The database and Redis settings hold passwords. Keep them where you keep your other secrets, and not in a file that goes into version control.
5. **Switch on sticky sessions** in the proxy, and let it ask `/health/ready`.

These settings apply after a restart.

**The application cannot see that there is a second server.** If one of these steps is forgotten, it starts anyway. With the cache in memory, comments
reach people on the other server up to half a minute late. With a folder that is not shared, photos are missing for half of the requests. The log says
at the start which settings support a single node only, a node being one server: as a note, and on Kubernetes as a warning. The Helm chart for
Kubernetes checks the settings, and it refuses more than one server with SQLite, with the cache in memory or with a folder that cannot be shared.

## Check that it works

1. Open the page Administration > Status several times, in different browsers. It names the server that answered and says whether Redis is connected.
2. Open the same activity in two browsers that are on different servers, and write a comment in one. It has to appear in the other at once. If it
   takes up to half a minute, the servers do not hear each other through Redis.
3. Add a photo in one browser and look at it in the other.
4. Stop one of the servers. Its browser says "Reconnecting" and goes on with the other one. You are still signed in.

## Try it on one computer

The file `Docker/compose.cluster.yaml` starts two servers with everything they need on your own computer. **It is for trying only.** Its passwords are
public, there is no HTTPS, and when this computer stops, everything stops.

![Two servers on one computer, with the proxy, the database, Redis, the file store and the mail catcher](diagrams/cluster-file.png)

You need Docker with Compose, see [Docker](Install-Docker.md#before-you-start). In the folder `Docker`:

```bash
docker compose --file compose.cluster.yaml up --build --detach --wait
```

| Address | What |
|---|---|
| `http://localhost:5310` | LetsMeet through the proxy, as people would use it |
| `http://localhost:5311` | server 1 alone |
| `http://localhost:5312` | server 2 alone |
| `http://localhost:5313` | the mails that LetsMeet has sent. A mail catcher shows them, and none leaves this computer |

This script checks that both servers answer, that a browser stays on one of them, and that the other one takes over when server 1 stops. It takes
about half a minute:

```bash
bash smoke.sh
```

At the end it says `All checks passed.` A line that begins with `WRONG` names what does not work, with what was expected and what was found.

This removes everything, with the data:

```bash
docker compose --file compose.cluster.yaml down --volumes
```

It has a name, ports and volumes of its own, so it does not touch an installation on the same computer.

## In detail

### Where everything lives

| What | Where |
|---|---|
| Activities, who goes, comments and their numbers, followers, reports, limits | database |
| Accounts, sessions, and the keys that protect cookies | database |
| Settings changed on the settings page | database; every server has them within about 10 seconds |
| Mails about activities that are not sent yet | database |
| Mails for a forgotten password or a new address | sent at once and not stored |
| Which live connection is on which server | the memory of that server |
| Log files | the folder `Logs` in the data folder of each server. Servers that share the data folder show the files of all of them on the page "Log files", others only their own |

### Two servers at the same moment

Two servers can get requests at the same instant that do not go together. The database decides each time:

| Both at once | What happens |
|---|---|
| Two comments on one activity | one waits for the other for a moment. Each gets its own number |
| The same comment twice | one is saved, and both requests get the same answer |
| An edit and a cancel by the host | the edit finds a canceled activity and is refused, or it was first and the activity is canceled with the new values |
| Two people join, or one joins twice | everybody is on the list once |
| Two first photos of a person | both are saved, and one of them is the main photo |
| Two people fill in the form for the first administrator | one becomes administrator, the other one is told so |
| Both servers want to send the same mail | one of them claims it. The other takes the next one |
| Both servers start with an empty database | one creates the tables, and the other waits |

### The backplane

It is the Redis backplane of SignalR, on the Redis server in `CacheSettings`. Redis does not save what goes through it. A server that is not connected
at that moment does not get it.

`CacheSettings:RedisCacheSettings:InstanceName`, `letsmeet:` as shipped, stands before all names in the cache and before the channel of the live
comments. Two installations can share a Redis when each has a name of its own here, such as `letsmeet-test:`. Different database numbers are not
enough: Redis hands live messages to everybody who listens to the same channel, whatever the number.

### When Redis is away

- **Writing.** The comment is saved and answered. The server tries the push for 2 seconds at most, so the writer waits no longer than about 3
  seconds. After a failure it leaves out pushes for 5 seconds.
- **Reading.** The browser asks the database every 30 seconds and gets what is missing.
- **New live connections** can fail. The page then says "Reconnecting" and asks every 5 seconds.
- **Health.** `/health/ready` still answers 200. If it did not, the proxy would take every server out, although nearly everything works.
- **Redis is back.** The servers connect again by themselves. Nothing has to be restarted.

### When a server stops

At a planned stop, `/health/ready` answers 503 from the first moment, so that the proxy sends nobody new. Requests that are running are finished. Then
the live connections end, and the browsers get another server from the proxy and ask for what they missed.

The proxy has to notice this quickly, so let it ask every 2 seconds.

A crash is the same without the first step. A comment was either saved or not. If a person sends it again, it is there once. A mail that the server
had claimed is sent by another one after 10 minutes.

### Jobs

Some work is done by a timer. It runs on every server, and it does no harm when two of them do it at once.

| Job | When | What it does |
|---|---|---|
| Mails about activities | every 15 seconds | sends what is due |
| Files | every hour | deletes the files of photos that are gone, if a server stopped before it could |
| Sessions | every hour | deletes ended sessions, used links and old sign-in attempts |

## Sources

- [Hosting and scaling SignalR](https://learn.microsoft.com/aspnet/core/signalr/scale): why several servers need sticky sessions and a backplane
- [Redis backplane for SignalR](https://learn.microsoft.com/aspnet/core/signalr/redis-backplane): what is lost while Redis is away, and the advice
  about the data center
