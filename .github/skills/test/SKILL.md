---
name: test
description: |
  Test public and internal types in a given scope.
  Use when asked to write, complete or restructure unit tests for a type, namespace, or project.
  Don't use from a sub-agent.
argument-hint: "(type|namespace|folder|project)"
---

- **Read `.github/copilot-instructions.md` before doing anything else**.
- **Identify top-level `public` and `internal` types in the target scope**.
  - _Include all types, regardless of their number_. User will stop processing if needed.
  - _Include sub-namespaces and sub-folders by default_. User will instruct otherwise if needed.
  - _Include every top-level type in a file_. Each top-level type needs to be tested separately.
  - _Exclude compiler-generated types and types without observable behavior_. They don't need to be tested.
    Constructors, properties and events have behavior too, e.g. exception types with only constructors need tests.
  - _`{target}` means `{namespace-name}.{type-name} in {repo-root-relative-file-paths}`_,
    e.g. `Microsoft.ServiceFabric.Services.Common.TaskDone<T> in src/Services/Common/TaskDone{T}.cs`.
    `for-each` compares target names when resuming, so spell them the same way every time.
  - _Write file paths with forward slashes and no `./` prefix on every OS_.
  - _Write generic type names in C# syntax with their declared type parameter names_.
  - _List a `partial` type once, with all of its file paths sorted alphabetically and comma-separated_.
    It has a single test class.
  - _Sort target types alphabetically, by first file path then by type name_.
- **Run the `for-each` subagent** with this prompt; list the sorted targets, one per line.
  ```md
  Test `{target}`.
  Bug fixes, testability improvements in `{target}` are out of scope.
  Restructure existing, eliminate redundant tests as needed.

  Targets:
  {targets}
  ```
- **Deliver the `for-each` response to the user verbatim**.
  It is the deliverable, not tool output to be summarized.
