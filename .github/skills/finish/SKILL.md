---
name: finish
description: |
  Make sure changes in the current branch pass review.
  Don't use from a sub-agent.
---

- **Read `.github/copilot-instructions.md` before doing anything else**.
- **Identify files modified in the current branch**.
  - _Run `git diff --name-only --diff-filter=d $(git merge-base origin/HEAD HEAD)`_.
    It includes committed and uncommitted changes to tracked files and excludes deleted files.
  - _Run `git ls-files --others --exclude-standard --full-name :/`_.
    It includes untracked files, which `git diff` omits, and excludes ignored files.
  - _Combine both lists without duplicates_.
  - _Exclude `*-needs-human-review.md` files_. They are produced by this workflow.
  - _Include all files, regardless of their number_. User will stop processing if needed.
  - _`{target}` means the repo-root-relative file path_.
- **Record the content of each target file**.
  _`{blob}` means the output of `git -C "$(git rev-parse --show-toplevel)" hash-object "{target}"`_.
  It identifies file content, including uncommitted changes. `-C` resolves the root-relative `{target}` from any directory.
- **Run the `for-each` subagent** with this prompt; list the target files, one per line.
  ```md
  Make sure changes in `{target}` pass review.
  ***
  Targets:
  {targets}
  ***
  Start over: delete `tmp/TODO.md`, if it exists.
  ```
- **Deliver the `for-each` response to the user verbatim**.
  It is the deliverable, not tool output to be summarized.
- **Repeat for files changed during the `for-each` run**.
  The `iterator` edits and commits other files while fixing findings, so files reviewed earlier in the run may have changed.
  - _Stop if the `for-each` response has unfinished `- [ ]` entries_. `for-each` stopped early and the user needs to look.
  - _Rerun **Identify files modified in the current branch**_.
  - _Keep only files that are new to the list or whose `{blob}` differs from the recorded one_.
  - _Stop if none are left_. Otherwise, repeat from **Record the content of each target file** with these files as targets.
