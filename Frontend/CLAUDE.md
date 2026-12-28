# Frontend

The React application of LetsMeet: React 19, Mantine 9, TanStack Query 5, React Router 8, Vite 8, TypeScript 6 in strict mode. The rules of
the repository are in [../AGENTS.md](../AGENTS.md). This file says how the code here is written.

## Commands

Node `^24.15` or `>=26`. Run them in this folder.

| Command | What |
| --- | --- |
| `npm ci` | installs the packages of the lock file |
| `npm run dev` | development server on http://localhost:4230; `/api`, `/hubs` and `/health` go to http://localhost:5300 (`BACKEND` changes that) |
| `npm run dev:mocks` | the same without a backend: answers come from `mocks.ts`. `MOCKS` holds a scenario, such as `{"user":"sam"}`. It has no hub, so the comments say "Reconnecting" and ask every five seconds |
| `npm run build` | production build in `dist/`; it must not print a warning |
| `npm run typecheck`, `npm run lint`, `npm run format:check` | TypeScript, ESLint without a warning, Prettier (`npm run format` writes) |
| `npm run api` | writes `src/api/generated/` from `../Backend/openapi.json`, which the build of the backend writes |
| `npm run api:check` | the same, and fails when that changed anything |
| `npm test` | unit tests (Vitest, `*.test.ts(x)` next to the code) |
| `npm run e2e` | Playwright at four sizes against `dist/`, so **build first**. With `SCREENSHOTS=<folder>` it also writes the pictures |

`PORT` moves the development server and the browser tests (4231) to a free port, so several copies of the repository can run at once.
Playwright needs its browser once: `npx playwright install chromium`.

http://localhost:4230/e2e/parts/ shows every shared part on one page.

## Where things are

| Path | What |
| --- | --- |
| `src/api/` | the way to the server. `generated/` is the client, which nobody edits by hand; `client-config.ts` makes every failure an `AppError`; `account.ts` holds the calls that are not in the contract yet |
| `src/app/` | the frame: routes, who may open them, header, menus, `navigation.ts` |
| `src/features/<name>/` | the pages, with `routes.tsx`, `mocks.ts` and tests of their own |
| `src/shared/` | what more than one feature uses. `brand.ts` has the name and the start page, `paths.ts` every address |
| `src/styles/` | the colors, the sizes of all Mantine components and the shared styles |
| `src/mocks/` | the stand-in for the server in tests: people, scenarios, `world.ts` with what it remembers, `hub.ts` for the messages about comments, and `demo/` with the invented members and activities. Not in the build |
| `e2e/` | browser tests; `support.ts` has the checks that every page has to pass |

A feature imports from `api`, `shared` and itself, never from another feature or from `app`. ESLint checks that.

### Who changes which file

Several people build features at the same time, so a feature is built in its own files only:

| Feature | Folder in `src/features/` | Browser tests |
| --- | --- | --- |
| Signing in, registration, password | `account/`, without `own/` | `e2e/account.spec.ts` |
| Own account | `account/own/` | `e2e/own-account.spec.ts` |
| Activities | `activities/` | `e2e/activities.spec.ts` |
| Comments | `comments/` | `e2e/comments.spec.ts` |
| Members, photos | `members/`, `photos/` | `e2e/members.spec.ts` |
| Moderation | `moderation/` | `e2e/moderation.spec.ts` |
| Users | `admin/users/` | `e2e/users.spec.ts` |
| Administration | `admin/`, without `users/` | `e2e/admin.spec.ts` |

Its demo data is in its folder too, in `mocks.ts` or a file next to it. The addresses, the navigation, the list of routes and the people of the
demo data (`src/mocks/people.ts`) are complete, and belong to the frame with `e2e/frame.spec.ts`, `e2e/parts.spec.ts` and this guide. Somebody
who needs a change there, or a new shared part, asks for it instead of making it in the same change.

## Add a page

1. Take its address from `src/shared/paths.ts`.
2. Write the page in the folder of its feature, exported as `Component`, with everything inside `<Page title="…">`. The title is there in every
   state, also while the data loads.
3. Name it in the `routes.tsx` of the feature with `lazy: () => import('./my-page')`. The six administration pages and the moderation pages
   are behind their permission already. Without it the person sees "You may not open this".
4. Give it a unit test with `openApp('/its/address', { user: 'bob' })` from `src/mocks/render.tsx`. `holds: 'AuditReader'` in the
   scenario gives the person this permission instead of the usual one. Then correct its line in the
   `pages.test.tsx` of the feature when the title is no longer the one of the empty page.
5. Give it a line in `checkPages([...])` in the browser tests of the feature. This checks the heading, errors in the console, sideways
   scrolling, targets of 44 pixels, axe, and that no text is cut off in a wide font with its letters further apart, in light and dark at four sizes.
   For a dialog or a menu, call the same checks from `e2e/support.ts` while it is open.
6. Look at the pictures, light and dark. The tests do not see that something is ugly.

## Add an area of data

1. Use the generated client: `useQuery(activitiesGetOptions({ path: { id } }))` from `src/api/generated/@tanstack/react-query.gen.ts`, and
   for a change the function itself, `activitiesJoin({ path: { id } })`. Do not write a type or a `fetch` by hand. The types say that an
   error is the answer of the server, but what is thrown is always an `AppError`.
2. The key of a query comes with its options. Only data that is the same for everybody, signed in or not, gets a key of its own that starts
   with `publicData`. Everything else is thrown away when the person changes.
3. Put answers into the `mocks.ts` of the feature with `answer<ActivitiesGetData, ActivitiesGetResponses>('get', '/api/activities/{id}', …)`.
   The types refuse what the server does not have. Answers can read and change `world`.
4. Show the data with `<QueryView query loading>`: it handles loading, errors with "Try again", offline and "not found". `loading` gets
   skeletons in the shape of the content, and an empty list shows a `<StatePanel>` with the next step.
5. Filters, tabs and page numbers live in the address (`useSearchParams`, `usePageNumber`), so a reload and the back button work.
6. After a change, `reload(client, 'activitiesGet', 'activitiesList')` names the operations whose answers are different now. Closing a report
   also changes `moderationGetSummary`.
7. Test the page in its four states, with `broken: [{ path: '/api/…', how: 500 }]`, `'offline'` and `'hang'` in the scenario.

## Add a permission

The server says which permissions there are, what each one includes and which ones a person has. The frontend has only their texts.

1. The server comes first: the value in its enum and its line in `PermissionTree`. Until the contract has their list, add it to
   `src/mocks/permissions.ts` too, with everything that it includes.
2. Give it an entry in `src/shared/permissions/texts.ts`: its group, a short name, and one sentence that says what somebody with it can do.
   It is in the table of permissions then, and `Permission` knows its name. A test fails when a permission has no text.
3. If it opens a page of the administration, name it at the page in `src/app/navigation.ts`. The navigation, `/admin` and the guard follow. Any
   other page goes behind `<RequirePermission permission="…">` in `src/app/routes.tsx`, and its place in the navigation names the same one.
4. For a button inside a page, ask `hasPermission(useUser(), '…')`. Ask for the one permission that is needed and never for `SuperAdmin` as well.
5. Add the page to the list in `src/app/routes.test.tsx`, which opens every page with every permission. Give the demo data a person with
   the permission in `src/mocks/people.ts` if it is a kind of work of its own.

Hiding something is only for the eyes. The server refuses everybody without the permission.

## Shared parts

| Part | Use |
| --- | --- |
| `<Page title description banner picture actions>` | the frame of every page, with its one `<h1>` and the title of the tab |
| `<Form form send submitLabel>` | every form, with `useForm` of Mantine. Errors of the server land at their fields, the others above the button. `fieldOfCode` names the field of a code such as `UserNameTaken`. In a dialog, `onCancel` gives it the button "Cancel" |
| `<PasswordField>` | every field for a password, instead of `PasswordInput` of Mantine |
| `form/rules.ts` | `required`, `optional`, `maxLength`, `email`, `newUserName`, `newPassword`, put together with `rules(…)` |
| `useAction(action)` | a click that asks the server, such as "Join": ignores more clicks while it runs, shows what failed |
| `<BusyButton busy busyText>` | a button whose work takes a while, together with `useAction` |
| `saveFile(file, type, name)` | gives a file from the server to the browser as a download. Ask for it with `parseAs: 'blob'` |
| `useNavigateFromHere()` | leads to another page after the server has answered, unless the person has gone elsewhere in the meantime |
| `useSwitch(isOn, change)` | something that is on or off for the person, such as going there: changes at once, and back when the server refuses |
| `useFocusAfterRemoval(container, ids)` | moves the focus to the next item after one of a list was deleted |
| `useNow()` | the present moment, which moves on while the page is open |
| `confirm({ title, text, confirm, danger })` | asks before something is lost; resolves to `true` or `false` |
| `<Dialog title opened onClose>` | a dialog with a form; it fills the screen of a phone. Nobody can close it while its `<Form>` is being sent |
| `toasts.done(text)`, `toasts.failed(error)` | a short message. A success disappears, an error stays until it is closed |
| `<QueryView>`, `<StatePanel>`, `<ErrorPanel>` | the states of a page |
| `shownData(query)` | the data for what is outside of `<QueryView>`, such as the title: nothing once the server says that it is gone |
| `useParts(options, byCursor)`, `<PartsView>` | a list that loads in parts. The options are the `…InfiniteOptions` of the generated client; `byOffset` is for lists that count their items |
| `<DataTable>`, `<Pager>` | rows with several values, as cards on a phone; pages of a list |
| `DatePicker`, `DateTimePicker`, `TimePicker` of `@mantine/dates` | the theme gives them their sizes, names and AM/PM. Import them in the page that needs them, because they are large |
| `<PermissionMatrix offered value onChange>` | the table of permissions with checkboxes, cards where it is narrow. `offered` is the list of the server. In a `<Dialog>` give the dialog `size="xl"` |
| `<Badge tone>`, `<MemberAvatar>`, `<Photo>`, `<CategoryPicture>` | the one badge, the photo or first letters of a member, one of their photos in full, the drawing of a category |
| `<MemberCard member note action>`, `<FollowButton>` | a member in a list, and following them. The button changes at once and back when it fails; it is not there for oneself |
| `<MemberList>`, `<ActivityList>` | whole lists of these cards in parts, activities also with a heading for each day |
| `<ActivityCard activity withDay>` | an activity in a list, with the time of the reader and the one of the place |
| `activity/time.ts` | every day and hour, always for a time zone that is named. No `toLocaleString` anywhere else |
| `<ReportButton kind targetId name>`, `<ReportDialog>` | tells the moderators about something. Not for what is one's own |
| `useUser()`, `hasPermission(user, permission)` | who is signed in and what they may do. Everybody has `Public`, an administrator has all |

## Rules that are easy to break

- **One place notices that nobody is signed in**: `RequireSignedIn`. A 401 means that the session has ended and nothing else. Do not lead to
  the sign-in page from anywhere else; after deleting the account call `endSession(client, { left: true })`.
- **Return addresses go through `safePath`.** A link must not lead to another site after signing in.
- **Data that is loaded again never replaces typed text.** Render the form inside `<QueryView>` with `initialValues` from the data and a
  `key` with the id. Never call `setValues` in an effect.
- **Days and times.** A day without a time is `yyyy-MM-dd` text from the field to the server. `new Date('2027-01-05')` is midnight in UTC, which
  is the day before in America. The start of an activity goes to the server as local time with its zone.
- **Every item of a list that can be pressed is a component of its own** with its own `useAction`.
- **The focus never gets lost.** Use `aria-disabled` instead of `disabled` on a button that was just pressed. When an item is removed from a list,
  move the focus to its neighbor or to the heading.
- **A file cannot be sent in a unit test**, because Vitest cannot read the files of jsdom. Send it in a browser test, as `e2e/members.spec.ts` does.
- `crypto.randomUUID` is missing without HTTPS. `newId()` makes the ids that the browser gives.
- Errors are `AppError`. Its `message` can be shown as it is. Do not write `catch` blocks with texts of their own. Where the text of the server is not
  good enough for a person, give the code one in `textsByCode` of `src/api/app-error.ts`.

## Look

- Gray surfaces. Navy for the main action and links, teal for small marks. The gradient is in the logo and in the line under the header only.
- Colors come from the variables of Mantine and `--app-page`, `--app-line`, `--app-accent`, never as a value in a component. Teal under
  white text has too little contrast. `theme.test.ts` checks the text colors.
- Sizes come from the theme: fields and buttons are 44 pixels high at every size. A button with a long text gets a second line.
- CSS modules, starting at 360 pixels and growing with `@media (min-width: $sm)`; `$md` and `$lg` are the next two sizes.
- Nothing is fixed to the bottom of the screen, and nothing needs hovering.
- No controls of the browser and no stars at labels. A field that may stay empty says "(optional)".
- American spelling. Say what happened and what to do next. Pictures of people are drawn, never photos.

## Comments

The page hears about new comments through SignalR, but never relies on it: a message can get lost, come twice or come late.

| File in `src/features/comments/` | What |
| --- | --- |
| `merge.ts` | puts the list, the messages and the changes together, without anything of React. A new rule about the order or about removed comments belongs here, with a test |
| `connection.ts` | the only file that knows SignalR. It connects, joins the activity after every new connection, and tries again when the connection is lost |
| `catch-up.ts` | asks for everything after the last known number: after joining, when a number is missing, every 30 seconds, and every 5 without a connection. Its answer also tells that the session has ended or the activity is gone, which the connection does not |
| `use-comments.ts` | connects the three with the page |

- The comments are never loaded again as a whole, because that would drop the older parts. Change them only through the functions of `merge.ts`.
- `lastSequence` of an older part says nothing about newer comments and is not used.
- A comment that is sent again keeps its id, so the server stores it once.
- In a unit test `openApp` gives the `world`: `write(world, …)` and `remove(world, …)` of `mocks.ts` do what somebody else would do, and
  `isLost: true` loses the message. `world.hub.drop()` cuts the connection. In a browser test it comes from `createStandIn`.

## Photos

`photos/prepare.ts` runs before the part is chosen. It makes a picture with more than 2560 pixels on a side, or with too many bytes, smaller and
upright, so `cropX`, `cropY` and `cropSize` always belong to the file that is sent. A small picture goes up unchanged with its orientation, and
the numbers are those of the upright picture.

## Until the contract is complete

The endpoints of accounts, users and administration are not in `openapi.json` yet. `src/api/account.ts` has the calls of the sign-in page by
hand, after the account library, and nothing has checked them against a server. When the contract has them, that file goes away and its callers
use the generated client. The list of all permissions is not there either, so a test compares `texts.ts` with `src/mocks/permissions.ts`.

The comments are inside the page of an activity, but a feature of their own: `src/features/comments/comments-section.tsx` is shown at the
`<Outlet>` of that page, which gives it the activity.

Pages that show "Not built yet" have their address, title and navigation already. `NotBuiltYet` goes away with the last one.
