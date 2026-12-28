# Review

What every review of a change checks, whoever does it. Each point is a yes-or-no question. A "no" blocks the change,
unless the owner accepts it with the reason recorded.

## Always

1. **Checks.** Do the builds (no warnings), the tests and the format check of every changed folder pass, with the counts recorded?
2. **The plan.** Does the change do what its plan or issue says, all of it and only that?
3. **Invariants.** Does it leave the hard invariants in `AGENTS.md` alone, or name the owner's decision?
4. **Tests.** Is new behavior covered by a test that fails without it, and a bug fix by one that reproduced the bug?
5. **Access.** Is it checked on the server who may see or do this, with a test that tries it as somebody else?
6. **Secrets and people.** No keys, tokens or data of real people anywhere, logs and screenshots included?
7. **Docs.** Did the wiki, its diagrams and screenshots, and the README move with it?
8. **Dependencies.** Is each new package needed, maintained, free of known advisories, and under a license that allows this use?
9. **Evidence.** Does every claim in the report point at a test, a capture or a measured number?

## Sensitive areas

On top of those in `.claude/skills/review-code/lenses.md`:

- **Accounts:** login, sessions, permissions, everything that uses `submodules/CommonLibraries` for them.
- **Activities and photos:** who may change, join, see and delete; comments and reporting.
- **Stored data:** migrations, deleting an account, clean-up jobs.
- **Exposure:** `Docker/`, workflows, headers, proxies.

A finding here is never fixed without the owner's yes, and a blocker here is never waived.

## Project lenses

`(correctness)` runs on fable, `(design)` on opus.

### live-comments (correctness)

Applies when: the hub, comments or the client of the hub is in the scope. Applies to plans: yes.

The connection breaks before, during and after a send. Is the comment there once and in the right order for everybody after the reconnect, with people on
different servers? Does an ended session also stop a connection that is already open?

### host-and-guests (correctness)

Applies when: an activity, attendance, a profile or a photo is in the scope. Applies to plans: yes.

Is every rule for the host checked on the server? What do a guest, a stranger and a deleted account see? What happens when two people join, leave or cancel at the same moment? Are times right in
another time zone and when the clocks change?

### several-servers (correctness)

Applies when: a hub, a job, a cache, a file or start-up code is in the scope. Applies to plans: yes.

Two servers do this at the same moment, and one of them is killed halfway. Is something done twice, lost, or left behind?

### every-database (correctness)

Applies when: a table, a query or a migration is in the scope. Applies to plans: yes.

Is there a migration for all four databases? Does it hold on each of them: upper and lower case, times, unique values, sorting, long texts?

### every-screen (design)

Applies when: `Frontend/` is in the scope. Applies to plans: no.

Does it work at 360, 768 and 1440 pixels, with the keyboard and a screen reader? Are the empty, loading, error and offline states there? Do the
colors come from the theme, with enough contrast?
