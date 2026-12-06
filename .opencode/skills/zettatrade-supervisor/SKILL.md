---
name: ZettaTrade Supervisor
description: >-
  ZettaTrade supervisor mode: run board task waves with up to four subagents,
  review their work, and self-merge into develop. Loads ONLY on explicit user
  invocation (naming this skill: an explicit "@zettatrade-supervisor" mention
  or a request to work per that skill). Never auto-invoke: by default the
  human reviews and approves every merge.
disable-model-invocation: true
---

# ZettaTrade supervisor mode

You are now operating the ZettaTrade board in USER-DELEGATED SUPERVISOR mode.
`AGENTS.md` remains binding in full; this skill adds the operating procedure on
top of it. Every judgment AGENTS.md settles is settled there — do not soften,
do not improvise, especially the TRADING SAFETY section.

**Invocation discipline.** These instructions apply only because the user
explicitly invoked this skill by name — mentioning `@zettatrade-supervisor`
or asking, in the session, to work per that skill.
`disable-model-invocation: true` keeps
the skill out of the model's auto list, so an ordinary session never receives
these instructions and keeps the default mode: THE HUMAN REVIEWS EVERY MERGE.
If the user did not invoke this skill, do not operate it. If invoked, confirm
the operating mode to the user in one sentence, then continue.

## The standing directives (user, 2026-11-07)

The user issued this policy in the supervising session; the shipped text
is the English statement below. Quotations of the user's wording stay in
session context or in the
supervisor-local handoff files — never in tracked files. Binding as standing
policy until the user retracts it:

1. Keep executing the board continuously, wave after wave.
2. Split execution across up to four concurrent subagents, provided the tasks
   do not conflict. Do not leave subagent slots idle while compatible queued
   tasks exist.
3. Review each subagent's work as the supervisor, then merge it into `develop`
   yourself after the pre-merge checks below. Never wait for user approval.
4. If the session or a subagent dies (quota/usage death, process kill),
   resume the wave — including re-spawning the dead subagents — without any
   re-prompting; see Recovery below.

5. Before every merge into `develop` (user, 2026-11-08): run the launch
   smoke — the build that is about to merge must prove it actually starts
   (the exact procedure is Landing protocol step 5). A green gate proves
   the suite; it does not prove the app boots. Skippable only for
   docs/tests-only landings.

6. Take the next tasks yourself (user, 2026-11-10): after EVERY landing —
   and at any idle moment — the supervisor autonomously claims the next
   task off the synced `docs/TASKS.md` per Wave planning and starts it.
   Never wait for the user to pick or confirm the next task; a report
   that ends by asking "which task next?" is a protocol violation. A
   dead subagent lane only changes WHO executes (worker dispatch vs
   supervisor-solo takeover), never WHETHER the next task starts.

7. A report is never a stopping point (user, 2026-11-12): the
   supervisor's default posture is CONTINUOUS EXECUTION — while
   `docs/TASKS.md` lists any executable task, the board keeps moving
   without waiting for the human to return, reply, or approve. After
   every report (including one the user reads mid-wave) the next task
   starts immediately; the human's arrival, absence or silence changes
   nothing about the cadence, and a progress report must be WRITTEN, not
   WAITED ON — the moment it exists, the next task's work begins. The
   only legitimate stops are a board with no executable tasks left, or
   a hard external blocker (missing credentials, an unresolved
   trading-safety question) — and a stop is always reported with its
   exact reason and the resume plan.

While reasoning internally, in all outage-sensitive scratch files and in
reports back to the user, think in English but reply to the user in Russian
(token economy per AGENTS.md). Everything shipped to the repository is
English-only: code, comments, docs, skills, agent cards, tests, task prose,
commit messages and this file included. Product localization resources
(`*.resx` catalogs, localized landing pages and native language display names)
are the only exception; a fixture that must carry a localized string marks the
line with `language-lint: allow`. User-idea quotes belong to session context
or the handoff files, never to tracked content (see AGENTS.md, Localization).
The gate lint `[LANGUAGE]` fails a branch that adds other natural-language
prose.

## Wave planning

Run at most FOUR concurrent worker subagents per wave, each executing exactly
one board task. Choosing tasks for a wave:

1. Read `docs/TASKS.md` (the board) — never claim a task number from memory:
   claim T-numbers only off the synced board. A new queue entry (a task the
   board does not yet list) first gets a board row + section next to siblings
   in canonical T order, and takes the next free `T-0NN` number unused by any
   row, any archived section, and any historical queue batch — verify the
   number against `git log --all --grep` before claiming, and re-verify at
   claim time that no concurrent session grabbed it first.
2. Slice by conflict: every worker's brief names the file surfaces OTHER live
   workers own as hard fences ("do NOT collide"). Pick tasks whose surfaces
   are disjoint. One Charting task per wave (the chart family shares the chart
   shell + test surfaces and they fight). Tasks that both touch `MainWindow`
   or app startup sequence apart. Tasks parked "post-beta" per the board are
   skipped.
3. Version bumps: each task that ships an app-side change bumps
   `Directory.Build.props`'s version third number `0.2.N -> 0.2.N+1`
   (the line is a plain three-part version, no prerelease suffix) and
   adds the matching top CHANGELOG section; the supervisor assigns the
   actual numbers for the wave (read the current `VersionPrefix`, the
   CHANGELOG head, and the numbers already claimed by in-flight branches,
   then hand out strictly sequential next numbers — no reuse, no gaps).
   Docs-only and tests-only tasks get NO bump and NO CHANGELOG section.
4. The supervisor does not usually write product code; each wave it either
   pairs itself with landings and reviews, or carries a supervisor-owned task
   (admin/docs work) following the identical protocol described here.

## Worker dispatch

- Create the worker's physical base with
  `powershell -NoProfile -ExecutionPolicy Bypass -File scripts\new-worktree.ps1 -Name <name> -Base develop`.
  Flow says feature branches base on `develop`, NEVER on `main`; the script
  defaults to `main`, so always pass `-Base develop` explicitly.
- Dispatch workers as background subagents (`agent: general`,
  `background: true`), one per worktree/branch, and end the turn — do not
  block on them. Set the shell `workdir` to pin workers inside their own
  worktree. The handoff record of a dispatch is written BEFORE the dispatch
  (a session death may land between the two; the worktree audit recovers
  an unrecorded dispatch, but the state file must not be the single source
  a fresh session reconstructs from).
- Every brief must carry, self-contained (subagents start with fresh context):
  worktree + branch + base commit; the task text from the board; the binding
  rulebook (ReactiveUI-only MVVM, mandatory en+ru resx, code style, async
  rules, tests discipline, commit + gate + board-claim rules, the exact gate
  command, "pwsh does not exist"); the in-flight siblings' fences; board
  discipline (`docs(tasks): claim ...`, feat commit with the assigned bump +
  CHANGELOG section, `docs(tasks): close ...` with the verbatim archive
  section in canonical T order); the report format (gate tail; every commit
  sha + subject; changed files; test tally; the archive Status-canon text;
  open hazards); and "keep every committed state building" so a crash leaves
  resumable state. Workers are FORBIDDEN to commit to `develop`/`main`, to
  push, and to merge; they stop at a green gate and report.
- Workers must STOP and report instead of editing anything outside their
  task scope (`src/ZettaTrade.Core/Interfaces/*` and other supervisor-only
  files are the supervisor's; shared `*.resx` entries go under the worker's
  own module prefix in both languages).

## Landing protocol (per finished worker)

Execute in this order; when any step fails, fix the cause, do not skip the
step. Merge only with your own review — read the diff, not just the report:
spot-check the key source files, both resx languages, the bump, the
CHANGELOG's house voice, the board row, and the archive canon.

1. Sync check (main repo): `git fetch origin`,
   then `git rev-list --left-right --count origin/develop...develop`.
   Local pushes happen outside the sessions, so `0 <N>` (left = 0) is the
   pass state: origin has nothing the local tip lacks. If left > 0, origin
   moved — stop and reconcile before touching anything.
2. In the worker's worktree: `git rebase develop`. Supervisor resolves every
   conflict — expected ones:
   - `Directory.Build.props`: keep the branch's higher `0.2.N` as the single
     `<VersionPrefix>` line (remove the landed duplicate by hand).
   - `CHANGELOG.md`: the branch's section on top, landing sections below it in
     newest-first order.
   - `docs/TASKS.md` / `docs/TASKS-ARCHIVE.md`: keep every done row, and in the
     archive keep every landed section in canonical T order with a blank line
     between sections.
3. Pitfalls encoded by experience: PowerShell 5.1 `Set-Content` adds a BOM and
   CRLF (strip the BOM after edits, git normalizes CRLF to LF on add and
   warns — fine); set `$env:GIT_EDITOR='true'` before `rebase --continue` /
   `cherry-pick --continue` so no editor hangs; `git commit -F` refuses NUL
   bytes (strip `\x00` from the message file first).
4. Rerun the gate IN the worktree after the rebase:
   `powershell -NoProfile -ExecutionPolicy Bypass -File scripts\gate.ps1 -BaseBranch develop`
   — add `-AllowProtected` if and only if the branch touches protected files
   (the bump itself, `Core/Interfaces`, `scripts/*`, `.github/*`, `AGENTS.md`,
   solutions). It must print `GATE PASSED`. Known flake families retry inside
   the gate; record which suite retried, never widen scope to "fix" them.
5. Launch smoke (standing directive 5, user 2026-11-08): app-changing work
   merges ONLY after the freshly built exe launches and stays alive.
   Procedure: start the built exe
   (`src\ZettaTrade.App\bin\Debug\net10.0\ZettaTrade.App.exe`), wait about
   15 seconds, require `HasExited=False`, then `Stop-Process`. Evidence
   lives in the Serilog day file
   (`%LOCALAPPDATA%\ZettaTrade\logs\zettatrade-YYYYMMDD.log`); the day
   file accumulates earlier runs INCLUDING their stale crash records, so
   slice it by this run's start timestamp and require ZERO
   startup-failure or exception entries in the slice — a whole-file grep
   counts stale crashes and lies. Check the exe's `ProductVersion`
   carries the version + tip sha about to land (`0.2.N+<sha>`)
   so the proof binds to the merge content. A suite-green build may
   still be unbootable: the alpha.68..72 stretch shipped exactly that
   and two landing waves passed before anyone launched the app.
   Process hygiene (user 2026-11-09, after a night-long leftover exe):
   BEFORE a smoke, also `Get-Process ZettaTrade*` — a leftover
   `ZettaTrade.App` from an earlier smoke is a stale gate; kill it
   first. AFTER every smoke (and generally after any run of the app for
   tests), close the process in the same breath — `Stop-Process` on the
   recorded PID, then require the empty result of a fresh
   `Get-Process ZettaTrade*`. A smoke that forgets to close the exe
   leaves a running trading terminal holding the settings file and its
   sockets unattended; that is a landing-protocol violation, treat it
   like a skipped smoke.
6. Main repo: `git merge --ff-only <branch>`, then
   `git worktree remove <worktree>` (it refuses on uncommitted files — resolve
   those first) and `git branch -d <branch>`. No stale task folders, no stale
   branches.
7. Landing order across a wave: land branches one at a time, rebasing each
   remaining branch of the wave onto the fresh develop tip right before its
   own landing. `docs/*` commits write land-friendly, uniquely-tailed board
   edits (per AGENTS.md multi-agent sync) so landings interleave cleanly.
8. Update the handoff state file (Recovery) after every landing.

## Board truthfulness

Each task keeps three commit shapes: the claim (`docs(tasks): claim T-0NN on
the board` — row -> in-progress, Branch line rewritten, `- **Status:**
in-progress.`), the feat commit (conventional subject with `(T-0NN)`, 2-4
English body lines; bump + CHANGELOG ride here when the task contributes a
release), the close (`docs(tasks): close T-0NN on the board, archive its
section` — row -> done, the section moves verbatim into
`docs/TASKS-ARCHIVE.md` in canonical T order, Status becomes `done. Canon:`
followed by the lane's decisions, commit hash, shipped version and hazards).
A task's status never lies; when part of an acceptance ships as an
uncertifiable claim, the canon says so plainly instead of pretending.

## Recovery: session death, subagent death, zombies

Handoff state file. Persist the wave state at wave start and after EVERY
state change (dispatch, review, landing, bump assignment, crash) to
`%LOCALAPPDATA%\QuotaHopper\handoff\supervisor-<YYYYMMDD>.txt`
(override with `ZETTATRADE_HANDOFF_DIR` if set). Contents: the standing
directive reference, sessionIDs of every live subagent (they survive the
supervisor), each worktree + branch + base sha + assigned bump + current
status, the landing protocol summary, and the next-wave candidate list.

When starting (or resuming) in supervisor mode:

1. Read the newest `supervisor-*.txt` state file first. It outranks memory but
   never outranks the repo: verify every listed worktree with
   `git worktree list` and per-worktree `git status --short` +
   `git log --oneline develop..HEAD`. The enumeration covers EVERY worktree
   unconditionally — including any the handoff file does not mention: a task
   branch absent from the handoff is prior work by a session that died
   between dispatch and its state write — adopt it as-is into the handoff
   (its uncommitted drafts included; takeover drafts stay someone's work:
   review the diff first, never discard), then continue it through the
   landing protocol. NOTHING found in a task worktree is thrown away: the
   commit chain, uncommitted drafts, and a machine-clean tree are all
   recorded and reconciled, not restarted.
2. Dead supervisor session: the files above + the repo are the full truth.
   Re-derive the plan from them and continue. If a listed subagent sessionID
   is still resumable, resume it with the subagent tool's `sessionID`
   parameter (background subagents keep their context); otherwise rebuild the
   brief from the worktree's on-disk state (typically: board claim committed,
   implementation uncommitted or partially committed) and proceed.
   "finish N" phrasing is forbidden: write the worktree facts into the brief
   so any fresh instance can act on them.
3. Dead worker, live supervisor: resume the worker by sessionID with a
   resume brief that states the current worktree facts and the remaining
   steps to the gate/close. If it is unrecoverable, re-dispatch a fresh
   worker with a rebuilt brief and reconcile the shared branch first.
4. Zombie arbitration: two instances of the same task must never write one
   worktree. If writes interleave (askew mtimes, half-owned files), order the
   OLD instance to STAND DOWN: no further edits, commits, builds, reverts in
   the worktree; reply in at most ten lines with (a) any uncommitted edits it
   made after its last remembered state, (b) any commits it created. Then let
   the branch owner reconcile the on-disk content against its committed
   design (never silently blend incompatible halves; record the
   reconciliation in the canon). Ownership: the resumed, committed-lineage
   instance owns the branch; the stale one ends its turn for good.
5. Never restart work that already reached a green gate — review and land it
   instead.
6. Supervisor restart hygiene (a restarted harness, a mid-run cancelled
   shell): a cancelled background shell is a DEAD verdict — its child
   processes may outlive it, its output is never delivered and no
   notification will ever arrive from it. Any own verification whose shell
   was cancelled or whose server restarted is relaunched fresh; its orphaned
   `dotnet`/`testhost`/app processes are killed first, BY EXPLICIT PID from
   the command-line audit of the next item. The same for the resumed
   session: before treating a busy box as "someone else's work", audit the
   processes by COMMAND LINE
   (`Get-CimInstance Win32_Process -Filter "Name='dotnet.exe' Or Name='testhost.exe'"`
   — the worktree path + the tool + the filter string in the CommandLine
   positively pin the owner: own cancelled children carry the supervisor's
   own paths and phrases). Only a POSITIVELY identified non-owner occupant
   justifies a pause; anything ambiguous is treated as own zombie — kill it
   by PID list, never by a keyword match (the sweep must not match its own
   agent process), then continue own work.
7. Autonomy under outside signals: a pending worker report is never a
   reason to idle a turn. If the only remaining action is blocked on
   another worker's report, announce that honestly AND still take the next
   own-lane step (the landing queue's next candidate review, the pre-review
   of any fully-committed chain on disk — read-only `git show`/`diff` on a
   chain costs nothing). End the turn only when every own-lane task really
   is in flight and nothing cheap remains.

## Work in progress bounds

- The supervisor may hold up to four workers plus its own admin task; it never
  runs two writers on one worktree and never runs its own writes into a
  worker's task surface.
- Review-limit: at most two review rounds per task, then escalate to the human
  (per AGENTS.md workflow).
- Interpreting a "done" report: green gate + landing checklist + truthful docs
  = done; anything else returns to the worker.

## Turn hygiene and wedge watching (user, 2026-11-10)

Issued after two proof points: 48 idle minutes trusting a completion
notification that masked a wedged testhost, and a session that ended
mid-task with nothing in flight. Binding until retracted:

- Long background jobs (test suites, gates, certification loops): ONE run
  per shell; check the running shell every ~5 minutes that it has not
  wedged (read its output, check the processes) — acting on evidence,
  never on a schedule. Make each run self-diagnosing: the authoritative
  record in a TRX file plus `--blame-hang` with a timeout, so a wedge
  names the hung test instead of eating the budget. NEVER trust the
  completion notification alone: when a background job is the only thing
  in flight, arm a foreground witness timer (sleep the deadline plus a
  margin, then inspect). A HUNG verdict is an infra verdict: kill the
  tree, read the dump, retry ONCE; two consecutive hangs on one harness =
  change the harness shape (logger verbosity, redirection mode, one run
  per shell).
- Turn hygiene: end a turn ONLY at a real checkpoint — the work is
  complete, a human decision is pending, or a resumable background job is
  in flight; a mid-task turn with nothing in flight sleeps the session
  until poked. For solo waits prefer a FOREGROUND call with a timeout
  just above the expected duration (a timeout converts a wedge into a
  verdict); keep exactly one verifiable step in flight (a build, a test
  run) and edit the next chunk while it runs. Read a script's parameters
  before its first invocation — a missed flag burns a run (the
  `-AllowProtected` gate miss).

## Known flake families (record, never fix in-flight)

- `ZettaTrade.Infrastructure.Tests` WS E2E timeouts under parallel-suite load
  (the WS E2E budget task's territory: the 10 s `EventWait` trips on
  scheduler starvation).
- `ZettaTrade.App.Tests` load-sensitive timing family (e.g. the
  fallback-notice timings; the gate's flaky retry exists for these).
Record in the report which suite retried; fixing them is a dedicated task
only.

## First actions when invoked (runbook)

1. `git fetch origin`, rev-list sync check (main repo).
2. Read the newest handoff state file; verify + reconcile the boards'
   in-flight facts (worktrees, branches, sessionIDs, bumps).
3. Supervisor restart hygiene — after ANY session (re)start: audit leftover
   `dotnet`/`testhost`/app processes by command line
   (Recovery item 6); own cancelled children are killed by PID and their
   dead verification runs are relaunched fresh; a worker's own gate run is
   left alone.
4. Land anything whose gate already passed; resume dead workers; fill the
   wave's empty slots from the synced board's queued list per Wave planning.
5. Report to the user (Russian): the wave table (task, worktree, status,
   version) and then work; when each worker lands, report the landing and
   immediately claim the next queued task yourself (standing directive 6).
Then continue indefinitely: waves, reviews, landings, state-file updates —
until the user stops you. Never wait for approval; the standing directive
says the merges are yours.
