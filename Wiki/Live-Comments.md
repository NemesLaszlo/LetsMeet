# Live comments

Below every activity, people can write comments: who brings the cake, where to park, whether it rains. A new comment appears for everybody who has the
page open, without a reload. This page explains how that works, why no comment is lost or shown twice, and what happens when a connection breaks.

The comments are part of LetsMeet. There is nothing to install for them, and they work without any setting.

- [The way of a comment](#the-way-of-a-comment)
- [Why no comment is lost](#why-no-comment-is-lost)
- [Why no comment is there twice](#why-no-comment-is-there-twice)
- [When the connection breaks](#when-the-connection-breaks)
- [Who can write and remove](#who-can-write-and-remove)
- [How the browser and the server stay in touch](#how-the-browser-and-the-server-stay-in-touch)
- [Settings](#settings)
- [Check that it works](#check-that-it-works)
- [In detail](#in-detail)
- [Sources](#sources)

## The way of a comment

![A comment goes from Anna's browser to the database, and then to Ben's browser](diagrams/comment-send.png)

Anna writes "I bring the cake" below the activity of Ben:

1. **Her browser gives the comment an id**, a long random name that no other comment has, and sends it to the server with an ordinary request.
2. **The server saves it** in the database. The comment gets the next number of this activity, here 8. From now on it exists, whatever happens to
   Anna's browser, to Ben's or to the server.
3. **The server answers Anna**, and tells everybody who has the page of this activity open. Their browsers get the comment without asking. This is
   called a push.
4. **Ben's browser shows it.** It has number 7 already, so number 8 is the next one and nothing is missing.

The order matters. A comment is saved before anybody hears about it. The other way around, Ben could read something that is gone after a reload.

## Why no comment is lost

**The database is the truth, and a push only saves time.** A push can get lost, for example when a phone changes from Wi-Fi to the mobile network. So
nothing depends on it.

Think of the comments as a notebook with numbered pages that lies at the server. A push is somebody who calls "there is a new page". If you miss the
call, nothing has happened to the notebook. You see that your last page is number 6, and ask for everything after 6.

![Comment 7 does not arrive, and the browser asks for it](diagrams/comment-catch-up.png)

The browser asks when a number is missing. It also asks when nothing seems to be missing, because it cannot notice that the newest comment was lost:

- when the page is opened,
- after every new connection,
- every 30 seconds.

In the worst case, a comment is late by half a minute.

## Why no comment is there twice

Sometimes the answer gets lost and not the comment. Anna's browser then does not know whether the comment was saved. When it is sent again, it has the
same id. The server finds this id in the database, saves nothing, and answers with the comment that is there.

A comment can also reach a browser twice, once as a push and once as an answer to its question. The browser keeps the comments by their id, so it
shows one.

## When the connection breaks

The page says "Reconnecting" and tries to get a new connection, first at once and then with longer and longer pauses. Until it has one, it asks the
server every 5 seconds with ordinary requests. So comments still arrive, a few seconds late, and writing works the whole time.

| What happens | What you notice |
|---|---|
| The live connection does not open, for example in a strict company network | "Reconnecting". New comments arrive within about 5 seconds |
| No network at all | Nothing new arrives, and a comment cannot be sent. When the network is back, the page gets what it missed |
| The server is started again | "Reconnecting" for a moment |
| The activity is deleted while you look at it | The page says that the activity is no longer available |
| You are signed out, or your account is disabled | The connection ends within half a minute |

## Who can write and remove

| | Who |
|---|---|
| Read and write | everybody who is signed in, also when the activity is canceled or over |
| Remove a comment | the person who wrote it, the host of the activity, and moderators |
| Change a comment | nobody. Remove it and write a new one |

A removed comment disappears from the open pages too, and its text is deleted from the database.

Comments are plain text with line breaks. Enter sends, and Shift+Enter begins a new line. Addresses of websites are shown as text and cannot be
clicked, so a comment cannot lead anybody to a bad page by accident.

## How the browser and the server stay in touch

On the web, the browser asks and the server answers. The server cannot call a browser. For live comments it has to say something by itself, and there
are three ways to make that possible. They are called transports:

![WebSockets, Server-Sent Events and long polling side by side](diagrams/transports.png)

**WebSockets are like a phone call.** The browser calls once, and the line stays open for both.

**Server-Sent Events are like a radio.** The browser switches it on and hears everything the server says. When the browser has to say something, it
makes a separate request.

**Long polling is like asking at a counter.** "Is there anything for me?" The clerk waits up to 90 seconds in case something comes in. After the
answer, the browser asks again.

| | Good at | Not so good at |
|---|---|---|
| WebSockets | the least effort for browser and server | some old proxies and strict company networks do not let it through |
| Server-Sent Events | as fast as WebSockets for new comments | needs more requests |
| Long polling | works nearly everywhere, because it is made of ordinary requests | the most requests |

You do not have to choose. All three are on, and the browser takes one that works, WebSockets first. With all three, a comment arrives at once.

## Settings

| Setting | Type | Default | Description |
|---|---|---|---|
| `CommentSettings:MaxPerMinute` | number | `10` | How many comments one person can write in a minute, 1 to 60. Administrators can change it on the settings page, and it then applies within seconds |
| `CommentSettings:Transports:WebSockets` | true or false | `true` | Whether browsers may use WebSockets |
| `CommentSettings:Transports:ServerSentEvents` | true or false | `true` | Whether browsers may use Server-Sent Events |
| `CommentSettings:Transports:LongPolling` | true or false | `true` | Whether browsers may use long polling |

The switches for the transports apply after a restart. When all three are off, the start stops with a sentence. As environment variables:

```
CommentSettings__MaxPerMinute=20
CommentSettings__Transports__LongPolling=false
```

There is one reason to switch transports off: with WebSockets alone, several servers need no sticky sessions, see
[WebSockets only](Proxies-and-Sticky-Sessions.md#websockets-only).

## Check that it works

1. Open the same activity in two browsers with two accounts.
2. Write a comment in one. It has to appear in the other at once. If it takes up to half a minute, the push does not get through.
3. To see the transport, open the developer tools of the browser (F12), choose the tab "Network", load the page again and look for `comments`. The
   status 101 means WebSockets, and the type `eventsource` means Server-Sent Events. Requests that stay open and come again and again are long
   polling.
4. Switch the network of the computer off for a minute, write something in the other browser, and switch it on again. The comment has to be there
   soon after.

If the live connection does not open behind a proxy, look at
[Proxies and sticky sessions](Proxies-and-Sticky-Sessions.md#faults-and-what-they-look-like).

## In detail

### The number

Each activity counts what happens to its comments in one number, `CommentSequence`. A new comment takes the next number, and so does a removal.

Adding a comment is one transaction: raise the number, read it, insert the comment with it. The database holds the activity's row until the
transaction is done, so two comments at the same moment wait for each other for an instant. Each gets its own number, and a number that can be read is
saved, together with all smaller ones. This is why a browser that has everything up to 8 can be sure that nothing with a smaller number appears later.

The time would not do for this. The clocks of two servers are never quite the same.

### The requests

| Request | What it does |
|---|---|
| `GET /api/activities/{id}/comments` | the newest 50 comments, and the number up to which this is complete. Older ones with `before` |
| `GET /api/activities/{id}/comments/changes?after=6` | what was added and what was removed after number 6, up to 200 numbers at a time. `more` says that there is more to fetch |
| `POST /api/activities/{id}/comments` | saves a comment. The browser sends `id` and `body` |
| `DELETE /api/activities/{id}/comments/{commentId}` | removes a comment |

A `POST` with an id that exists answers 200 with the stored comment when the person and the activity are the same. Otherwise it answers 409 with
`CommentIdTaken`.

### The live connection

It is a hub of SignalR, the part of ASP.NET Core for live connections, at `/hubs/comments`. The browser opens it with the page of an activity and
closes it when you leave that page.

| Message | Direction | Content |
|---|---|---|
| `JoinActivity` | from the browser | the id of the activity whose comments it wants to hear |
| `CommentAdded` | to everybody on the page of the activity | the comment with its number |
| `CommentRemoved` | to everybody on the page of the activity | the ids of the activity and the comment, and the number of the removal |

Nothing is written over this connection. Comments take the ordinary request, so they get through when the connection does not, and an error has the
same form as everywhere else.

The server knows a browser only as long as the connection is open. After a new connection, the browser calls `JoinActivity` again, and only then asks
for the changes. In the other order, a comment between the two steps could be missed.

### Times and limits

| | |
|---|---|
| Length of a comment | 1 to 1000 characters |
| Comments at the first load | 50 |
| Question for changes while connected | every 30 seconds |
| Question for changes while not connected | every 5 seconds |
| Comments in a minute for one person | `CommentSettings:MaxPerMinute`. After that the answer is 429 `TooManyComments` with the header `Retry-After`, which says how many seconds to wait |
| Time that the server gives a push | 2 seconds. After a failure it leaves out pushes for 5 seconds |

The last row is for the case that Redis is away. The writer then gets an answer within about 3 seconds, because the comment is saved already.

### Security

- The connection needs the session, like every request. A page of another website cannot open it with your session, because the server checks from
  which page the request comes.
- When a session ends, the server closes the connection. It looks every 30 seconds (`LoginSettings:SessionCheckInterval`).
- A comment is stored and shown as text. HTML in it is not carried out.
- A comment of a disabled account is not shown. A comment of a deleted account is deleted from the database, and stays on pages that are open at that
  moment until they are loaded again.

### Several servers

A push from one server reaches the browsers on the others through Redis. The servers also need sticky sessions in the proxy, as long as more than
WebSockets is on. Both are on [Several servers](Several-Servers.md).

## Sources

- [Introduction to SignalR](https://learn.microsoft.com/aspnet/core/signalr/introduction): the three transports
- [SignalR configuration](https://learn.microsoft.com/aspnet/core/signalr/configuration): the 90 seconds of long polling
- [Groups in SignalR](https://learn.microsoft.com/aspnet/core/signalr/groups): why the browser has to join again after a new connection
