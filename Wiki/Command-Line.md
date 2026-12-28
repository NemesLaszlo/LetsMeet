# Command line

Most things in LetsMeet are done in the browser. A few are done with a command on the server: moving the data to another database, showing the SQL of
an update, and getting back in when no administrator is left.

- [How to run a command](#how-to-run-a-command)
- [A lost administrator](#a-lost-administrator)
- [The commands for the database](#the-commands-for-the-database)
- [Move to another database](#move-to-another-database)
- [In detail](#in-detail)

## How to run a command

A command is the program of LetsMeet with some words behind it. It does its work and ends, and does not start the website. How the program is called
depends on [how you installed it](Install.md). This command shows all the others:

| Way | Command |
|---|---|
| Windows, in a PowerShell that was started as administrator | `& 'C:\Program Files\LetsMeet\LetsMeet.exe' help` |
| Linux | `sudo sh -c 'cd /var/lib/letsmeet && runuser -u letsmeet -- /opt/letsmeet/LetsMeet help'` |
| Docker, in the folder `Docker` | `docker compose exec app dotnet LetsMeet.dll help` |
| Kubernetes | `kubectl exec deployment/letsmeet --namespace letsmeet -- dotnet LetsMeet.dll help` |
| From the source code, in the folder `Backend/` | `dotnet run --project LetsMeet -- help` |

In place of `help` you write the command. The examples on this page use the last form. For your installation, take the line above and put in what
stands behind `--` in the example. `--help` behind a command explains it:

```bash
dotnet run --project LetsMeet -- database copy --help
```

The command uses the settings of LetsMeet, so it works on the same database. If you run it from the source code, give it the same environment
variables as the application.

With Docker and Kubernetes, a command runs inside the container of LetsMeet, so LetsMeet cannot be stopped at the same time. For a command that needs
LetsMeet to be stopped, use this with Docker, after `docker compose stop`:

```bash
docker compose run --rm app database copy --help
```

## A lost administrator

Nobody can sign in as administrator any more: the password is forgotten, there is no mail server, or the person has left. Make another account an
administrator:

```bash
dotnet run --project LetsMeet -- accounts make-admin anna
```

`anna` is the user name in LetsMeet. The account must exist, so the person has to have signed in once. Use it on the server only. Whoever can run this
command has full control of LetsMeet anyway.

Afterwards Anna signs in as always and finds "Administration" in the menu behind the picture. There Anna can create a reset link for others. The audit
has an entry about this.

## The commands for the database

| Command | What it does |
|---|---|
| `database migrations list` | shows the changes of the tables, and which of them this database has |
| `database migrations migrate` | brings the tables to the latest version. LetsMeet does this by itself at every start. With `--name`, to a certain version, also back |
| `database migrations script` | shows the SQL, for a company in which somebody has to approve or run it |
| `database copy` | copies all data to another database, also of another kind |
| `database clear` | deletes all rows |
| `database populate --record-count 1000` | fills the tables with random rows, for tests of the speed |

**`copy` deletes what is in the target, and `clear` deletes everything.** Both do nothing until you add `--accept-data-loss`. Stop LetsMeet before you
run one of them, and make a copy of the data first.

## Move to another database

Many people begin with SQLite and move to a database server later:

1. Create an empty database on the server, and a user who may create tables in it.
2. Stop LetsMeet, so that nobody writes anything during the move.
3. Copy the data:

   ```bash
   dotnet run --project LetsMeet -- database copy --to-db-type Postgres \
     --to-db-connection-string "Host=db.example.com;Port=5432;Database=letsmeet;Username=letsmeet;Password=..." \
     --accept-data-loss
   ```

4. Enter the new database in the settings, see [Databases](Databases.md), and start LetsMeet.
5. Look at a few activities and sign in with an old account. Keep the old file until you are sure.

The photos are not in the database. They stay where they are, see [File stores](File-Stores.md).

## In detail

### Another database than that of the settings

`list`, `migrate`, `clear` and `populate` take `--db-type` (`Sqlite`, `Postgres`, `SqlServer`, `MySql`), `--db-connection-string` and `--db-schema`.
`copy` has them twice, as `--from-db-type` and `--to-db-type` and so on. What you leave out comes from the settings.

### `--perform-migration`

`copy` and `clear` work with the latest version of the tables. When a database has an older one, they ask you to add `--perform-migration`. `copy`
brings the source back to its old version afterwards.

### What the commands do not read

Values that an administrator changed on the settings page are in the database. The commands read the file and the environment only. This makes no
difference to them, because the database and the logins of the database cannot be changed on that page.

A command writes no log file. What it has to say is on the screen.

### Passwords on the command line

A connection string on the command line can stay in the history of the shell and be seen by other users of the computer while the command runs. Clear
the history afterwards, or run the command where nobody else works.
