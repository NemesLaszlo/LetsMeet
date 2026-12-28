# Backend

ASP.NET Core on .NET 10. The rules of the repository are in `../AGENTS.md`; this file has the patterns of the code. All commands run in `Backend/`.

```bash
git submodule update --init                    # once, after cloning
dotnet run --project LetsMeet                  # http://localhost:5300, in Development with /swagger
dotnet build LetsMeet.slnx -c Release          # 0 warnings in our projects
dotnet test LetsMeet.slnx -c Release
dotnet format LetsMeet.slnx --verify-no-changes --exclude submodules/
```

The tests in `LetsMeet.Tests/Live/` need real servers; `compose.yaml` there starts them and tells how to run the tests.

## Projects

| Project | What |
|---|---|
| `LetsMeet/` | The host. `Program.cs` puts the parts together, `Controllers/` has `/api/app`, and `Startup/` has what only the start needs: what to run (`StartupInfo`, `InitFlag`), the checks of the settings (`SettingsCheck`), the answers to errors (`ErrorAnswers`), the description of the API (`OpenApiSetup`), the hint for multi-node installations (`MultiNodeAdvice`) and the reason of a failed start (`StartFailure`) |
| `Common/` | What more than one project needs: error codes, permissions, limits and settings, contracts between the features. No project of ours below it |
| `Database/` | `AppDb` with all tables, a class and a folder of migrations for each engine |
| `Services.App/` | The application itself: `IAppService` (start time, instance, version, database, folder), `IAppInitService` (what is done once at the start), health checks, claims of scheduled jobs |
| `Services.FileStorage/` | `IFileStore`: files in a folder or in one of six other stores, with the packages of [Cloud.File.Storage.Manager](https://github.com/NemesLaszlo/Cloud.File.Storage.Manager) |
| `Services.Email/` | `IEmailSender`: mail over SMTP. The mails about activities, which wait in a table until a job sends them |
| `Services.Members/` | The pages of the members, who sees whom, followers, photos, the download of one's own data |
| `Services.Activities/` | Activities, attending them, time zones. Uses the members |
| `Services.Comments/` | Comments and their hub. Uses the activities |
| `Services.Moderation/` | Reports and the moderators. Uses the three above, which know nothing about reports |
| `Services.DemoData/` | Invented members and activities |
| `submodules/` | CommonLibraries. Never edit it here |

## Folders of a project

| Place | What |
|---|---|
| the project itself | `Startup.cs` and `I<Name>DbContext.cs`, nothing else |
| `Controllers/` | controllers only |
| `Models/` | what is stored, one entity in a file. A project with several areas has a folder for each: `Models/<Area>/` |
| `Models/DTOs/`, `Models/<Area>/DTOs/` | what goes over the wire, one class in a file with the name of the class |
| `Services/`, `Services/<Area>/` | the work: `I<Name>Service` next to `<Name>Service`, and what only they use |
| `Settings/` | the settings classes, and in `Common/` the fixed limits (`<Name>Limits`) |
| `Jobs/`, `Filters/`, `Hubs/`, `Authorization/` | scheduled jobs, filters, hubs, permissions |

The namespace is that of the folder. `Startup.cs` has the class `StartupExtensions`, which registers every service of the project, with a short comment above
each group. The solution shows the projects in the same order: Common, Services, Tests, submodules.

## A new feature

1. Create the project: a folder `Services.<Name>/` with a copy of `Services.App/Services.App.csproj`, then
   `dotnet sln LetsMeet.slnx add Services.<Name>`. The build settings and the namespace come from `Directory.Build.props`.
2. Reference it twice, with `dotnet add <project> reference Services.<Name>`: from `Database`, which has its tables, and from `LetsMeet`, which starts it.
3. Put things into the folders of [Folders of a project](#folders-of-a-project). Write `I<Name>DbContext : IDbContext` with a `DbSet` for each table,
   and `Startup.cs` with the class `StartupExtensions` and
   `Add<Name><TDb>() where TDb : I<Name>DbContext`, which registers `AddScoped<I<Name>DbContext>(s => s.GetRequiredService<TDb>())`.
   The build tells MVC about the controllers.
4. Add the interface and its tables to `Database/AppDb.cs`, and one line to `LetsMeet/Program.cs`.
5. Run `dotnet build`, which `dotnet ef` needs after a new project. Then create the migrations for all four engines, see
   [A changed table](#a-changed-table).
6. New settings: a comment above each value in `LetsMeet/appsettings.json`, and a check that `LetsMeet/Startup/SettingsCheck.cs` calls.
   `ReadSection` finds wrong forms, `CheckJob` also a wrong schedule. How a comment looks is under [Settings](#settings).
7. Tests in `LetsMeet.Tests/`. `TestEngines` runs a class on all four engines, and `TwoServers` has two servers on one database with members to sign in.
   A public endpoint also gets a line in [Public endpoints](#public-endpoints).

## Patterns

- **Tables** derive from `DbModel<T>` and set their lengths and indexes themselves. The key is a `Guid`, `= Guid.CreateVersion7()`, with
  `builder.Property(e => e.Id).ValueGeneratedNever()`: otherwise EF Core takes a new row that is found through a relation for an old one.
- **Times** are UTC. `AppDb` cuts them to microseconds and gives them back as UTC, so browsers get a `Z`.
- **DTOs** are named `<Entity>DTO`, `Create<Entity>DTO`, `Query<Entity>DTO`. Entities never leave a controller. Copy with `Convert` of CommonLibraries or by hand.
- **Text of people** is plain text with `[StringLength]` and `[PlainText]`, which refuses characters that nobody can see. `Trim()` it when it is stored.
- **Enums** are stored by their names, and JSON takes nothing but names. Give the column a length; a test checks that every name fits. Renaming a value
  loses it in the rows that have it.
- **Who sees whom:** join `IMemberVisibility.VisibleMembers` in every query that shows a member or something of one. It leaves disabled accounts out.
  What belongs to somebody who is missing there answers 404.
- **Which activities somebody sees:** `IActivityVisibility.VisibleActivities` leaves out those of disabled hosts. Everything that belongs to an activity
  starts there and answers `ActivityNotFound` when the activity is missing.
- **Accounts:** `User.GetAccountId()` is the signed-in person, in controllers and in the hub (`Context.User`). `IAccountQuery` has names and confirmed
  addresses. The features know nothing else about accounts. There is no login yet, so `Database/Services/AccountQuery.cs` has no accounts and nobody is visible.
- **Errors:** `throw Errors.ActivityNotFound()`. Every error has the same body, also a 404 for an unknown address below `/api`. A new code goes to its group
  in `ErrorCode` and gets a method in `Errors`, with a fixed text: what a person typed goes into the details. A limit throws `LimitReachedException`,
  which adds the header `Retry-After`.
- **Limits:** what an administrator may change is in `<Name>Settings` with a `[Range]`, and is read through `IOptionsMonitor` each time. Everything else is a
  constant in `<Name>Limits`. Lengths of columns and of input use the same constant. `FindWaitAsync` counts what somebody did in the last minute or day.
- **Transactions** begin with `BeginAsync` of `Common/Services/Saving/`, because MySQL has another default than the others.
- **Deadlocks:** two transactions wait for each other. The database ends one of them, and that one has to begin again. EF Core wraps the error in an
  `InvalidOperationException`, which `catch (DbUpdateException)` misses, so a catch block asks `IsDeadlock()` too. Whoever adds a row of a member can meet the
  deletion of that account. Choose by what is saved:
  - a row of which there can be only one: `TrySaveAsync`, see "Unique rows"
  - other rows in one `SaveChangesAsync`: `SaveDespiteDeadlocksAsync`
  - a transaction: `RunDespiteDeadlocksAsync` around all of it, from `BeginAsync` to the commit. All of it can run again, so messages and files come after it
- **Own data:** a feature that stores something of a member adds it to the download in its `OwnDataPart`.
- **Unique rows:** save them with `TrySaveAsync`. It is false when somebody else was faster, and it knows how the engines report that.
  A refused insert is not logged as an error (`AppDbFactory`).
- **Accounts that are being deleted:** somebody can delete the account while a request of it is on its way. Save its rows inside
  `IAccountQuery.SaveForAsync`, so the answer is 401 and not 500.
- **Changes that two servers can make at once:** `ExecuteUpdateAsync` with the old state in the condition, then check the number of rows.
- **Changes of an activity and of what belongs to it** (who goes, comments, mails): `BeginAsync`, then `LockActivityAsync` as the first
  statement, and only then read and check. The row of the activity is held until the commit, so nobody joins while the host cancels. Nothing may lock
  another row before it: two requests that wait for each other end in an error.
- **Comments** have numbers: each new and each removed one takes the next `CommentSequence` of its activity, under the lock above. Every read takes the
  counter first and answers only up to it, so a page that asks for the changes after its last number misses nothing.
- **Changes of the photos of a member:** the same with `LockPhotosAsync` and the row of the member, so the number of photos stays below its limit and there is a
  main photo whenever there is a photo. Whoever deletes a photo calls `IPhotoRemoval`, also in a transaction of their own, and after the commit `IFileCleaner`.
- **Reports** know the four kinds of things through `IReportTarget`. Whoever closes a report takes the thing first and then its reports, in one transaction, and
  sends messages and deletes files after the commit. Nobody but moderators learns who reported something, and a moderator not when it is about themselves:
  then another one decides, or an administrator.
- **Messages to open pages:** the hub only sends. Store first, send after the commit through `ICommentSender`, which waits two seconds at most and never
  fails. A message can get lost, so there has to be a request that brings the same.
- **Scheduled jobs:** an `IHostedJob` of CommonLibraries runs on every server. Its `Run` calls `IJobRunService.RunOnceAsync`, which lets one server
  work in each interval. The first claim makes the row of the job. A run whose server dies is not repeated, so a job looks for everything that is left, not for "since the last run".
  A job that does no harm when it runs twice needs no claim, such as `FileCleanupJob`,
  and neither does one that claims each row, such as `MailOutboxJob`.
- **Files:** `IFileStore.SaveAsync` returns the key for the database. A stored file never changes. Files that go together, such as the sizes of
  a photo, get a folder of their own and names from the caller; `DeleteFolderAsync` deletes them all, also when it is repeated. Controllers check who may see it and then
  `return await this.SendFileAsync(files, key, contentType, cancelToken)`. The content type is found out by us, never taken from the uploader.
  When the store does not answer, `IFileStore` throws the error 503 `FileStoreUnavailable`.
  Files are stored before their row and deleted after it. A folder that has to go gets a row in `FileCleanup` in the same transaction, and the job
  `FileCleanup` deletes every hour what a request could not.
- **Pictures** go through `IPictureProcessor` before they are stored. It paints them anew, so nothing hidden in a file reaches the store. Two are open at
  once on a server, and the others wait or get the answer `ServerBusy`.
- **Uploads** have a filter that refuses them before the file arrives, such as `PhotoUploadFilter`. `[RequestSizeLimit]` breaks the connection instead.
- **Mail:** `IEmailSender.IsEnabled` is false without a mail server, and every page that needs mail has another way then. A mail about an activity is a row in
  `OutgoingMail`, written in the transaction of the change. `OutboxSender` sends it, and asks `IMailAddressQuery` right before whether the person still wants it.
  What a refused mail and a mail server that is away mean stands in `OutboxLimits`. `MailText` writes text and HTML at once and encodes everything. A title goes
  into a subject through `OneLine`. A mail with a link that signs in or sets a password never goes into the table: send it at once.
- **Readiness:** `AddReadyCheck` only for what a server can do nothing without, which is the database. Everything else that servers share is
  added with `AddOptionalReadyCheck`: if it took a server out, it would take all of them out at once.
- **Comments in the code** say why, and what goes wrong otherwise. A warning in the log says what is wrong, what can happen and what to do.
- **`Program.cs`** has three methods. `Main` reads the command line and decides what to run. `createApp` registers the services, each with one short
  line above it. `initApp` does what comes before the first request, and adds the middleware. Which parts run is said by the flags of `StartupInfo`: a command
  needs none of them. A helper that only the start needs is a class in `Startup/`.
- **Start:** a failure before the first request ends in one line, `The application cannot start: ...`, and the exit code 1. The stack trace is in the log
  at the level `Debug`. What is done once at the start belongs in `AppInitService`, unless it belongs to a project above `Services.App`.
- **Time** comes from `TimeProvider`, so tests can move it.

## The API

Controllers are thin: they name the permission and the answers, call a service, and nothing else. An endpoint that has no code yet throws
`Errors.NotBuiltYet()`, which is a 501, but its input and its answers are described all the same.

- `[Authorize(nameof(Permission.<Name>))]` stands on the controller, or on each action when they differ.
- `<summary>` says what the endpoint does. `<remarks>Errors: ActivityNotFound, NotHost.</remarks>` names the codes that it can answer with. Those that every
  endpoint can have (`InvalidInput`, `LoginRequired`, `Forbidden` for a missing permission, `Unexpected`) are left out.
- Return the DTO itself for a 200. For everything else name the status and the type: `[ProducesResponseType<ActivityDTO>(StatusCodes.Status201Created)]`.
- Lists are `PaginationDTO<T>` with `QueryPageDTO`. A list that changes while somebody scrolls, such as the activities, has a cursor instead.

`openapi.json` is the description of the API. The frontend makes its client from it, so it is committed. After a change of an endpoint or a DTO write it again:

```bash
LETSMEET_WRITE_OPENAPI=1 dotnet test LetsMeet.slnx --filter Name~The_file_describes_the_API
```

Without the variable the same test fails when the file is old. `LetsMeet.Tests/Api/EndpointTable.cs` has a line for each endpoint with its permission, its answers
and its errors. Tests compare it with the description and call every endpoint with and without the permission.

The hub `/hubs/comments` is not in the description, only its two messages `CommentDTO` and `CommentRemovedDTO` are. `ICommentsClient` and `CommentsHub` are its contract.

## Permissions

`Common/Authorization/Permission.cs` has everything that an account can be given, with a comment for each value, and `PermissionTree` says which ones include others.
Everybody who is signed in has `Public`. `SuperAdmin` includes all others without being told. An endpoint names the one permission it needs.

A new permission needs three things: its value in the enum with a comment, its line in `PermissionTree`, and its name and sentence for the page Users of the frontend.
The policy for `[Authorize]` follows from the enum. "The host or a moderator" cannot be said in an attribute: such an endpoint needs `Public`, and its service checks
the rest.

## Settings

`appsettings.json` is the guide for administrators: they can set everything up without any other page.

- Above a section: what it is for. Above a value, in one to three lines: what it does, what it accepts, and an example when the form is not obvious.
- A choice has the line `Options:` and then every value on a line of its own, `// - Redis: what it does and when to take it`, with `(default)` behind one
  of them.
- `NOTE:` is for a condition, `WARNING:` for something that breaks or is unsafe. Where to find a value in the portal of a provider is in the wiki.
- What a multi-node installation needs is said at the value: the same on every node, shared by all nodes, or one for each node.
- The order: `ConnectionStrings`, `CacheSettings`, `FileStorage`, `HttpSettings`, `Swagger`, `Serilog`, `UseDetailedExceptions`, and then the features.
- A relative path starts at the folder of the application, wherever it is started from.
- Choices are names, not numbers. Secrets are empty. The class of the settings repeats the default and the unit.
- The file has the form that an update writes: no empty lines, one value or entry in each line. Tests check this, the comments and the choices.

## A changed table

Each engine has migrations of its own. Give them the same name:

```bash
dotnet tool restore
for engine in Sqlite Postgres SqlServer MySql; do
  dotnet ef migrations add <Name> --context ${engine}Db --output-dir Migrations/$engine --project Database
done
```

A test fails when an engine has no migration for the latest tables. `LetsMeet.Tests/Tables/` has the keys, indexes and foreign keys as lists: change them together with
the table. `TableRulesTests` runs on SQLite, and with `LETSMEET_LIVE_TESTS=1` on the engines whose servers run.

The application migrates its database at the start. The same and more by command, with the settings of the application or with `--db-type` and
`--db-connection-string`; `--help` behind each command explains it:

```bash
dotnet run --project LetsMeet -- database migrations list      # which ones are applied
dotnet run --project LetsMeet -- database migrations migrate   # to the latest, or to --name; also back
dotnet run --project LetsMeet -- database migrations script    # the SQL, for somebody who has to approve it
dotnet run --project LetsMeet -- database copy                 # to another database, also of another engine
dotnet run --project LetsMeet -- database clear                # deletes all rows
dotnet run --project LetsMeet -- database populate             # random rows for load tests
```

## Public endpoints

Every controller needs a login (`MapControllers().RequireAuthorization()`). These do not, and a test compares this list with the application:

| Address | Why |
|---|---|
| `/api/app` | Name, links, version and the limits of the server, which the frontend needs before the login |
| `/health/live` | For the platform: the process answers |
| `/health/ready` | For the platform: 200 while the database answers. A cache or file store that is away is `Degraded` in the body, and still 200. 503 during a shutdown. It names no reason; that is in the log |
| `/api/{**rest}` | The error for an unknown address |
| `/hubs/{**rest}` | The same |
| `/health/{**rest}` | The same |

With a built frontend in `LetsMeet/wwwroot/Frontend`, its files and its page for unknown paths are public too. `/openapi` and `/swagger` exist
only with `Swagger:Enabled`, which is on in Development.
