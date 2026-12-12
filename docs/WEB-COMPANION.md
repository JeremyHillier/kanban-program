# Web companion (planning only)

This branch holds the web companion for the iPhone. **Nothing is built yet.** Do not merge it into master until it is built, tested and the user asks.

## Goal

A web page the user saves to the iPhone Home Screen, to:

- see the open tasks
- add a task
- mark a task done

No App Store app. It works offline and sends its changes when back online.

## Design: the desktop app stays the only writer

The task file is a SQLite file the desktop app owns. A web page cannot open it, and a second writer through file sync could clash with the open app and damage the file. So:

- **Snapshot:** the desktop app publishes the open tasks (only the fields the page shows) to a small online service.
- **Queue:** the page sends each add or Done to the service as a pending change, with the task's own id.
- **Apply:** the desktop app collects pending changes at start and every few minutes, and applies them through the normal add and move paths, so Undo, history, completion notes and the next occurrence of a repeating task all behave as on the board.
- **Page:** a Home Screen web app that shows the snapshot and the changes still waiting.

## Considered and set aside

- **The PC as the server** (reached over a private network): simple, but only works while the PC is on and awake.
- **A cloud database as the master copy:** the most capable, but it replaces the task-file model the whole app is built on.

## Open decisions

- Where the service is hosted.
- How the user signs in from the phone.
- Which fields a phone task can set (title, project, priority, due date?) and the column a new task lands in.
- How often the desktop app checks, and whether it shows what came from the phone (as Quick Add's review does).
- What happens when a change refers to a task that is gone or already done on the PC: skip it and say so.
- Whether a task file must opt in, so a file that never used the phone is never published.

## Rules for this work

- The web part lives in its own folder on this branch (`web/`); the desktop side is a small, separate change.
- Task data goes online, so: sign-in, encrypted connections, and no task text in logs.
- No change to the task file's tables without raising the file format stamp (see `DatabaseService.FileStamp.cs`).
- The repo never names the author's other programs.
