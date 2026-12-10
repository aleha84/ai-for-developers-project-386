# Issue tracker: GitHub

Issues and specs for this repo live as GitHub issues. Use the `gh` CLI for all operations.

Repository: `aleha84/ai-for-developers-project-386` (https://github.com/aleha84/ai-for-developers-project-386).

## Running `gh` in this environment

`gh` is installed by mise and is **not on PATH**. Commands below are written as `gh ...`; run them with the prefix:

    mise exec -- gh issue view 12 --json number,title,body,labels,comments

- Bare `gh` fails with `CommandNotFoundException`. Do not probe the binary (`gh --version`, `Get-Command gh`); use the prefix on the first try.
- No prefix is needed inside `mise run <task>`: tasks already get the mise environment.
- `gh` is already authenticated (account `aleha84`); `gh auth status` / `gh auth login` are unnecessary.
- Bash heredoc (`<<'EOF'`) and `$(cat ...)` do not work in PowerShell 5.1. For multi-line bodies use a here-string in the same command:

      $body = @"
      ...
      "@
      mise exec -- gh issue create --title "..." --body $body

  or pass `--body-file <path>` (better for long bodies; create the file under `$env:TEMP` with the write tool).
- Quote `@me`: `--add-assignee '@me'`. Unquoted, PowerShell treats `@` as splatting and drops the argument.
- Don't use `&&`; PowerShell 5.1 has no chain operator — separate commands with newlines.
- **Never round-trip an issue body through a PowerShell variable.** `$body = ... gh api ... --jq .body`, `$body.Replace(...)`, then `gh issue edit --body-file` corrupts the body: PowerShell decodes the child process output with the console code page (Cyrillic turns into mojibake) and newlines collapse into spaces. This already happened: the body of map #1 was mangled this way and had to be rebuilt by hand. Rule: compose the **whole** new body in a file with the write tool (UTF-8, no BOM) and pass it via `gh issue edit <n> --body-file <path>`; do string surgery on a fetched body only in your head, not in PowerShell.
- To read a body for verification, send the raw output straight to a file through `cmd.exe` and open it with the read tool — no PowerShell string in between:

      cmd /c "mise exec -- gh api repos/<owner>/<repo>/issues/<n> --jq .body > %TEMP%\body.md"

  Use the same route to check a body after editing.

## Conventions

- **Create an issue**: `gh issue create --title "..." --body "..."`. Use `--body-file <path>` or a here-string for multi-line bodies — bash heredoc does not work in PowerShell (see **Running `gh` in this environment**).
- **Read an issue**: `gh issue view <number> --json number,title,body,labels,comments`.
- **List issues**: `gh issue list --state open --json number,title,body,labels,comments --jq '[.[] | {number, title, body, labels: [.labels[].name], comments: [.comments[].body]}]'` with appropriate `--label` and `--state` filters.
- **Make an issue a sub-issue of a parent**: `gh issue create --parent <parent> ...`, or `gh issue edit <parent> --add-sub-issue <child>` afterwards (`gh` 2.94+). Older `gh`: `gh api --method POST repos/<owner>/<repo>/issues/<parent>/sub_issues -F sub_issue_id=<child-db-id>` (database id, as in **Blocking** below). Without sub-issues, put `Part of #<parent>` at the top of the child body.
- **Blocking**: GitHub's **native issue dependencies**, the canonical, UI-visible representation. Add an edge with `gh issue create --blocked-by <n>,<n> ...` or `gh issue edit <child> --add-blocked-by <blocker>` (`gh` 2.94+). Older `gh`: `gh api --method POST repos/<owner>/<repo>/issues/<child>/dependencies/blocked_by -F issue_id=<blocker-db-id>`, where `<blocker-db-id>` is the blocker's numeric **database id** (`gh api repos/<owner>/<repo>/issues/<n> --jq .id`, _not_ the `#number` or `node_id`). Where dependencies aren't available, fall back to a `Blocked by: #<n>, #<n>` line at the top of the child body. A ticket is unblocked when every blocker is closed.
- **Count open blockers**: `gh api repos/<owner>/<repo>/issues/<n> --jq .issue_dependencies_summary.blocked_by` (open blockers only; 0 means startable). `gh issue view <n> --json blockedBy` also lists closed blockers, so filter it: `--jq '[.blockedBy.nodes[] | select(.state == "OPEN")] | length'`.
- **Comment on an issue**: `gh issue comment <number> --body "..."`
- **Apply / remove labels**: `gh issue edit <number> --add-label "..."` / `--remove-label "..."`
- **Close**: post the explanation with `gh issue comment <number> --body "..."`, then `gh issue close <number>`. On an already-closed issue, `gh issue close --comment` drops the comment and still exits 0.

Infer the repo from `git remote -v`; `gh` does this automatically when run inside a clone.

File issues only into the user's own repo. Never file into `mattpocock/skills` (the repo these skills come from) unless the user owns it. In a fork, `gh` can default to the upstream parent, so before the first `gh issue create` of a session, check the target with `gh repo view --json nameWithOwner` and confirm it with the user if it is not their repo.

## Pull requests as a triage surface

**PRs as a request surface: no.** _(Set to `yes` if this repo treats external PRs as feature requests; `/triage` reads this flag.)_

When set to `yes`, PRs run through the same labels and states as issues, using the `gh pr` equivalents:

- **Read a PR**: `gh pr view <number>`, then `gh pr view <number> --comments` (off a TTY, `--comments` prints only the comments, not the body), and `gh pr diff <number>` for the diff.
- **List external PRs for triage**: `gh api --paginate 'repos/{owner}/{repo}/pulls?state=open' --jq '.[] | select(.author_association | IN("OWNER","MEMBER","COLLABORATOR") | not) | {number, title, author: .user.login, author_association, labels: [.labels[].name]}'`.
- **Comment / label / close**: `gh pr comment`, `gh pr edit --add-label`/`--remove-label`, `gh pr close`.

GitHub shares one number space across issues and PRs, so a bare `#42` may be either: resolve with `gh pr view 42` and fall back to `gh issue view 42`.

## When a skill says "publish to the issue tracker"

Create a GitHub issue.

## When a skill says "fetch the relevant ticket"

Read it as in **Read an issue** above.

## Wayfinding operations

Used by `/wayfinder`. The **map** is a single issue with **child** issues as tickets.

- **Map**: a single issue labelled `wayfinder:map`, holding the Notes / Decisions-so-far / Fog body. `gh issue create --label wayfinder:map`.
- **Child ticket**: an issue linked to the map as a GitHub sub-issue (see **Make an issue a sub-issue of a parent**). Where sub-issues aren't enabled, add the child to a task list in the map body and put `Part of #<map>` at the top of the child body. Labels: `wayfinder:<type>` (`research`/`prototype`/`grilling`/`task`). Once claimed, the ticket is assigned to the driving dev.
- **Blocking**: see **Blocking** under Conventions.
- **Frontier query**: list the map's open sub-issues with no assignee and no open blocker, in map order; the first wins. `gh api --paginate repos/{owner}/{repo}/issues/<map>/sub_issues --jq '.[] | select(.state == "open" and (.assignees | length) == 0 and .issue_dependencies_summary.blocked_by == 0) | "#\(.number) \(.title)"'`. Without sub-issues, read the children from the map's task list instead, and drop any with an assignee or an open issue in its `Blocked by` line.
- **Claim**: `gh issue edit <n> --add-assignee '@me'`, the session's first write.
- **Resolve**: `gh issue comment <n> --body "<answer>"`, then `gh issue close <n>`, then append a context pointer (gist + link) to the map's Decisions-so-far.
