# Demo data

An empty LetsMeet shows little. The demo data fills it with invented people and activities, so you can look around and try things.

**It is for trying only.** Everybody knows the password of the demo people. Never switch it on in an installation that real people use.

- [What is in it](#what-is-in-it)
- [Switch it on](#switch-it-on)
- [Look around](#look-around)
- [Get rid of it](#get-rid-of-it)
- [In detail](#in-detail)

## What is in it

- Eight members: `bob`, `jane`, `tom`, `mia`, `leo`, `zoe`, `sam` and `ava`, with addresses at `example.com`. Six of them have a portrait that
  LetsMeet has drawn itself. Nobody is a real person.
- An account for each kind of work, such as the moderator `demo-moderator`. The page Administration > Users shows who holds which
  [permission](Permissions.md).
- About 24 activities of all six categories, past and coming, in Budapest, London, New York and Tokyo. The cities are far apart so that you can see
  how [time zones](Activities-and-Time-Zones.md) work.
- Comments, people who follow each other, one canceled activity, and one open report for the moderator.

There is no demo administrator. You create your own, see [First start](First-Start.md).

## Switch it on

| Setting | Type | Default | Description |
|---|---|---|---|
| `DemoData:Enabled` | true or false | `false`; `true` in the environment `Development` | Whether the demo data is created at the start |

It applies at the next start, and only in the environments `Development` and `Demo`. Anywhere else, the start stops with a sentence, so that nobody
switches it on by accident. The environment is the variable `ASPNETCORE_ENVIRONMENT`:

```
ASPNETCORE_ENVIRONMENT=Demo
DemoData__Enabled=true
```

`dotnet run` in the source code uses `Development`, so the demo data is there without a setting.

## Look around

The sign-in page says "Demo data is on" and names the user `bob`. All demo people have the same password. It is in the README.

1. Sign in as `bob` in one browser and as `jane` in a private window.
2. Open the same activity in both and write a comment.
3. Sign in as `demo-moderator`, open "Moderation" and look at the report.

## Get rid of it

Demo people are ordinary accounts, and switching the setting off does not delete them. Begin the real installation with an empty data folder, or with
an empty database. Do not go on with the one you have tried things in.

## In detail

- The accounts are created first. Those that exist already are left alone.
- Then the activities with everything around them, in one step, and only when no demo person hosts an activity yet. So a second start, or a second
  server that starts at the same moment, adds nothing twice.
- Portraits are drawn from the name, and go through [the same step as every photo](Photos.md#the-way-of-a-photo).
