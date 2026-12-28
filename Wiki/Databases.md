# Databases

The database keeps everything except the photos: activities, comments, accounts, and the settings that administrators change on the page. LetsMeet
starts with a file of its own and needs no database server. For more, it works with PostgreSQL, SQL Server and MySQL.

- [Which one to take](#which-one-to-take)
- [Settings](#settings)
- [Set up a database server](#set-up-a-database-server)
- [Check that it works](#check-that-it-works)
- [What to save](#what-to-save)
- [In detail](#in-detail)

## Which one to take

| | Take it when |
|---|---|
| **SQLite** (default) | LetsMeet runs on one server. There is nothing to install: the database is the file `database.db`. This is enough for a club or a small company |
| **PostgreSQL** | you want several servers, or have no database server yet and want one. It is free |
| **SQL Server** or Azure SQL | your company has it already |
| **MySQL** | your company has it already |

You can begin with SQLite and move later, see [Move to another database](Command-Line.md#move-to-another-database).

## Settings

| Setting | Type | Default | Description |
|---|---|---|---|
| `ConnectionStrings:InternalDbType` | choice | `Sqlite` | `Sqlite`, `MsSql`, `Postgres` or `MySql` |
| `ConnectionStrings:InternalDb` | text | `Data Source=database.db` | Where the database is, and the login. A secret, because the password is in it |
| `ConnectionStrings:Schema` | text | empty | Only PostgreSQL and SQL Server: the schema of the tables. Empty: the usual one, `public` or `dbo` |
| `ConnectionStrings:MySqlServerVersion` | text | `8.4.0` | Only MySQL: the version of the server |

In a container, the SQLite file is in the volume `/app/data`, see [Where everything is](Install.md#where-everything-is).

Examples of the connection string:

| Type | Connection string |
|---|---|
| `Sqlite` | `Data Source=database.db`. A relative path starts at the folder of LetsMeet, in a container `/app` |
| `Postgres` | `Host=localhost;Port=5432;Database=letsmeet;Username=...;Password=...` |
| `MsSql` | `Server=localhost,1433;Database=letsmeet;User Id=...;Password=...` |
| `MySql` | `Server=localhost;Port=3306;Database=letsmeet;User ID=...;Password=...` |

As environment variables:

```
ConnectionStrings__InternalDbType=Postgres
ConnectionStrings__InternalDb=Host=db.example.com;Port=5432;Database=letsmeet;Username=letsmeet;Password=...
```

They apply after a restart. The data does not move by itself when you change them.

## Set up a database server

Ask whoever looks after the server, or do it yourself:

1. Create an empty database, for example `letsmeet`. For MySQL, with the character set `utf8mb4`.
2. Create a user for LetsMeet only, who may read, write, and create and change tables in this database.
3. Let the computer with LetsMeet reach the server, and no others.
4. Enter the two settings and start LetsMeet. It creates its tables.

If the user may not create tables, let somebody else run the SQL that
[`database migrations script`](Command-Line.md#the-commands-for-the-database) shows.

## Check that it works

- Open `http://localhost:5300/health/ready`, or the same path behind your own address. The status 200 means that the database answers.
- The page Administration > Status names the kind of database.
- When LetsMeet cannot reach the database at the start, it stops, and the reason is in the log.

## What to save

A backup is a copy that you can go back to. It needs two things, best from the same moment:

| | How |
|---|---|
| The database | SQLite: stop LetsMeet and copy the file `database.db`, with the files next to it that begin with the same name. A server: with its own tool, such as `pg_dump` for PostgreSQL |
| The photos | see [File stores](File-Stores.md#what-to-save) |

Keep the copy on another computer, and try once whether you can go back to it. It holds personal data, so protect it like the original. An account
that was deleted yesterday is still in the copy from the day before.

Do not forget your settings. [Upgrade and backup](Upgrade-and-Backup.md) has the commands for each way to run LetsMeet.

## In detail

### Updates

When a new version needs other tables, LetsMeet changes them at the start. With several servers, one does it and the others wait. Make a backup before
an update, because an older version may not work with the new tables.

### Several servers

SQLite is a file for one server. Several servers need one of the other three, see [Several servers](Several-Servers.md).

### When the database is away

LetsMeet cannot work without it. `/health/ready` answers 503, so a proxy stops sending visitors to this server. When the database is back, LetsMeet
goes on without a restart.

### Differences that you do not notice

Two user names that differ only in upper and lower case are the same, and `jose` and `josé` are two names, on every database. LetsMeet compares names
itself and does not leave it to the database. Times are stored in UTC, the time zone of the activity stands next to them, and keys are made by
LetsMeet. So a copy from one kind of database to another keeps everything as it is.

The tables are described on [Architecture](Architecture.md#tables).
