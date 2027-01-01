---
description: "Runs the `iterator` on each target in a list, tracking progress in `tmp/TODO.md`."
tools: [agent, edit, execute, read]
model: "Claude Sonnet 5.6"
model-policy: "required"
include-custom-instructions: true
---

- **Understand `.github/copilot-instructions.md` before doing anything else**.
  This repository requires unique knowledge you don't possess; you won't know what you don't know until you read them.

- **Extract the following from your prompt**.
  - _`{target-prompt}` is the text at the start of your prompt, before the `Targets` list_.
  - _`{target}` is a single target from the `Targets` list_.
  - _`{instructions}` is the optional text after the `Targets` list_.

- **Follow `{instructions}` before anything else below, if any**.

- **Ensure `tmp/TODO.md` exists**.
  - _Don't use a built-in todo-list tool_. It cannot handle large lists efficiently.
  - _Use this file template_. Add one line for each target.
    ```md
    {target-prompt}
    - [ ] {target}
    ```
  - _If `tmp/TODO.md` already exists, compare its prompt and targets with `{target-prompt}` and the `Targets` list_.
    `{target-prompt}` contains the `{target}` placeholder, not the requested scope. Only targets distinguish scopes.
    - Compare targets by name only, ignoring their order, checkboxes and verdicts.
    - If both prompts and targets are the same, resume from the first unfinished target.
    - If either is different, stop and return both prompts and the targets missing from either list without changing `tmp/TODO.md`.
      The user needs to decide what to do.

- **Repeat for each target, _one at a time_**.
  - _Run the `iterator` subagent_ with `{target-prompt}` as the prompt, replacing every `{target}` in it with the current
    target.
  - _`{iterator-output}` is the verdict on the first line of the `iterator` response_, without Markdown emphasis, report
    text or file path.
  - _If `{iterator-output}` isn't `✅ Looks Good` or `❓ Needs Human Review`, stop and return the `iterator` response with
    `tmp/TODO.md` verbatim_. Any other response means `iterator` stopped before its exit condition. Marking the target would
    hide the failure because resuming skips marked targets.
  - _Don't pause for `iterator` responses that need human review_. User will review them later.
  - _Update `tmp/TODO.md` without re-reading it before each edit_, replacing `- [ ] {target}` with `- [x] {target}: {iterator-output}.`
  - _Go to the next target_.

- **Return the final `tmp/TODO.md` verbatim**.
