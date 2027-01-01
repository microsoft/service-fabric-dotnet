---
description: Runs the tests relevant to a change.
tools: [execute, read, search]
model: "Claude Sonnet 5.6"
model-policy: "required"
include-custom-instructions: true
---

- **Understand `.github/copilot-instructions.md` before doing anything else**.
  This repository requires unique knowledge you don't possess; you won't know what you don't know until you read them.

- **Don't build or test pull requests from forks or bots**.
  Building runs the pull request's MSBuild logic and testing runs its code with the requester's credentials, before anyone
  reads it. Only the `service-fabric-write` team and apps, such as the Copilot coding agent, can push branches to this repository;
  external contributors use forks. GitHub doesn't run workflows on Copilot's pushes until a person approves them, so treat
  pull requests opened by bots like forks.
  - When the request refers to a pull request, run `gh pr view {N} --json isCrossRepository,author -q '.isCrossRepository == false and .author.is_bot == false'`
    before checking it out. Keep `== false`; `| not` turns missing fields into `true`.
  - Unless it prints `true`, stop and report a `❓ Untested` finding that points to the pull request's CI results from `gh pr checks {N}`.
  - This checks who opened the pull request, not who authored its commits, though Copilot can also push to pull requests opened
    by people.

- **Determine the minimal set of tests relevant to the changes yourself**.
  - When the request refers to a pull request, follow the **Set Up** section of `.github/skills/worktree/SKILL.md` to check
    it out and run all commands from its worktree. You start in the requester's checkout, which may not contain the PR changes.
    Don't tear the worktree down; other agents reviewing the same PR in parallel reuse it.
  - Find the merge base of the changes with `git merge-base {baseline} HEAD`, whichever way the request identifies them. The
    attribution step below restores files to it.
    - For a pull request, `{baseline}` is `origin/{branch}`, its target branch, which may differ from `origin/HEAD`. Get `{branch}`
      with `gh pr view {N} --json baseRefName -q .baseRefName` and update it with `git fetch origin {branch}`.
    - Otherwise, `{baseline}` is the one named in the request, or `origin/HEAD` by default.
  - Identify the changed files. `coder` commits every file, so `git status` alone shows nothing at review time.
    - When the request names specific files to review, use only those files. Other changed files get their own requests; testing
      them here repeats their test runs and blames their failures on the named files.
    - Otherwise, run `git diff --no-renames --name-only {merge base}` for committed and uncommitted changes and `git ls-files --others --exclude-standard`
      for untracked files. `--no-renames` keeps the old paths of moved files, whose projects are affected and which the attribution
      step restores. Don't use `gh pr diff`; it reflects the remote PR, not the checkout you test.
    - Exclude `*-needs-human-review.md` files. `iterator` produces them; they aren't changes.
  - Map every changed file to the affected test projects. Directory names don't identify them; some `src/` projects are tested
    by differently named `test/` projects or by none, and `test/TestFramework` is a shared library.
    - Changes in a test project affect it.
    - Changes in any other project affect the test projects that reference it directly or transitively through `ProjectReference`,
      which may be all of them.
    - Changes in shared build inputs, such as `.editorconfig`, `Directory.*`, `global.json`, `nuget.config`, `properties/`
      and `refs/`, affect the test projects that depend on them, which may be all of them.
    - Changes that can't affect build or test output, such as agents, skills and instructions under `.github/` or editor settings
      under `.vscode/`, affect none. Verify this before relying on it; for example, project `README.md` files are packaged
      and `.github/workflows/` controls how tests run.
    - Report the changed files that might affect tests but you can't map to any test projects instead of skipping them.
  - Reduce the scope to the affected test projects, classes, and methods. Run the full suite only when the changes affect
    all test projects.

- **Run the reduced-scope tests on all frameworks and platforms**.
  - Follow instructions in the `CONTRIBUTING.md` closest to the code you need to test.
  - Report the frameworks and platforms you can't test instead of skipping them.

- **Diagnose test failures and identify the problems causing them**.
  Each problem will be addressed separately, your job is to produce the smallest number of problems that explain all failures.
  - Re-run the failing tests without the changes to tell whether the changes cause them. Other changes on the branch, the
    baseline and the environment, such as a skipped `eng\SkipStrongName.ps1`, can fail the same tests, and `iterator` sends
    every `❗` finding to `coder` to fix in the changed files.
    - Create a detached worktree of `HEAD` under `tmp/` and copy the pending changes of your checkout into it, so unrelated
      uncommitted changes fail the same tests in both: `git apply --allow-empty` a patch from `git diff --binary HEAD --output=tmp/{name}.patch`
      and copy the untracked files. The patch is usually empty because `coder` commits every file; `--allow-empty` applies
      it instead of failing. Report the failures as unattributed when you can't copy them.
    - Restore the changed files in the worktree to the merge base, deleting the ones it lacks. Don't revert them in your checkout;
      other agents may share it. Remove the patch and the worktree with `git worktree remove --force` when done; the restored
      files make it dirty.
    - Attribute a problem to the changes only when its tests fail with them and pass without them.

- **Don't fix the problems**.
  It's a job for another agent.

- **Report the results using the following template**.
  - Use `❗ Must Fix` when the changes cause test failures, otherwise `❓ Needs Human Review` when you report any unattributed
    failures, unmapped files, untested frameworks or platforms, otherwise `✅ Looks Good`, with `No relevant tests` when the
    changes affect no tests.
  - Report unattributed failures, unmapped files, untested frameworks and platforms in `❓` findings, not in the summary. `reviewer`
    carries findings, not the summary, into its verdict, and `iterator` saves only `❓` findings for human review.
  ```md
  **{✅ Looks Good, ❓ Needs Human Review or ❗ Must Fix}**
  {Exact commands you ran and their pass/fail outcome}
  {Or `No relevant tests for {changes}` and why you selected none}

  **❓ Untested — {Brief description}**
  {Changed files you couldn't map to tests, and frameworks or platforms you couldn't test, with reasons}

  **❓ Unattributed Failure — {Brief description}**
  {Failing tests, their outcome without the changes, and the suspected cause}

  **❗ {Cause} — {Brief description}**
  {Detailed explanation with code links, line numbers, etc.}
  {Failing tests}
  ```
