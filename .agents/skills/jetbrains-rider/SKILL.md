---
name: jetbrains-rider
description: Use JetBrains Rider through its MCP server to work on the CelloManager solution - find symbols, usages and implementations, check files for errors, rename or safely delete symbols, change signatures, build, and debug. Use when Rider MCP tools (execute_tool, search_symbol, find_usages, rename_refactoring, ...) are available and the task reads or changes C# or Razor code. Covers the command syntax and the project-specific traps, such as test projects that Rider does not see.
---

# JetBrains Rider

Rider resolves symbols semantically, so it finds references that text search confuses or misses. Follow `AGENTS.md` first; this skill only adds how to use Rider in this repository.

## Requirements

- Rider is running with `CelloManager.slnx` open.
- Its MCP server is enabled and connected to your client (in Rider: Settings, search for "MCP Server"). The user does this, not you.

If no Rider tool is available or a call cannot reach the IDE, use text search, normal edits and the `dotnet` commands from `AGENTS.md`, and say so in your report.

## Know these traps first

1. **Rider does not see the test projects.** `CelloManager.Core.Tests`, `ColloManager.Services.Tests` and `CelloManager.UI.Hosting.Tests` are not in the solution.
   - `find_usages`, `rename_refactoring`, `safe_delete` and `change_api_signature` ignore usages in tests. "No usages" does not mean unused.
   - Before you delete, and after you rename or change a signature, search the old name as text in the test folders. Fix the tests by hand.
   - Run tests with `dotnet test`, not with `test_run_start`.
2. **Starting the host opens production data.** The run configuration `CelloManager.UI.Hosting: http` sets no `DatabaseDirectory`, so running or debugging it opens the real databases. Do not start it with `execute_run_configuration` or `xdebug_start_debugger_session` unless the user has agreed.
3. **Do not use Rider's database tools** (`execute_sql_query`, `preview_table_data`, `create_database_connection`, ...) on the user's databases.
4. **A whole-solution build fails** because of `Test\ConsoleApp1`. Build single projects with `dotnet build` as listed in `AGENTS.md`.

## Calling a tool

Your client may offer the tools directly (often prefixed, for example `mcp__<server>__find_usages`) or only through `execute_tool`. Direct tools: follow their schema. `execute_tool` takes two arguments:

- `command`: tool name, then `--name value` pairs.
- `rootFolder`: absolute path of the repository root. Pass it on every call.

```json
{"rootFolder": "<repository root>", "command": "search_symbol --q SpoolManager --limit 20"}
```

Rules for `command`:

- Every flag needs a value: `--preview true`, not `--preview`.
- Name every argument; positional values are not reliable.
- Pass lists as a JSON array in single quotes, even for one entry: `--paths '["NewUI/CelloManager.Core/**"]'`.
- Use paths relative to the repository root, with `/`.

Tool names and flags differ between Rider versions. If a call is refused, trust the error message and the live schema over this file, and correct the call once instead of guessing repeatedly.

## Find code

| Question | Command |
|---|---|
| Where is it declared? | `search_symbol --q <name> --limit 20` (also matches name parts) |
| Who uses it? | `find_usages --filePath <declaring file> --symbolName <Type or Type.Member>` |
| Who implements or overrides it? | `find_implementations --filePath <declaring file> --symbolName <name>` |
| Signature and documentation? | `get_symbol_info --filePath <file> --line <n> --column <n>` |
| Where is this text? | `search_text --q <text> --paths '["<glob>"]'` |
| Where is this file? | `search_file --q <glob>` |

Get the declaring file from `search_symbol` first. `"more": true` means the list was cut: raise `--limit` or narrow `--paths`. Text search does cover the test folders:

```text
search_text --q ImportFileResolver --paths '["NewUI/CelloManager.Core.Tests/**","NewUI/ColloManager.Services.Tests/**","NewUI/CelloManager.UI.Hosting/CelloManager.UI.Hosting.Tests/**"]' --limit 50
```

## Refactor

| Change | Command |
|---|---|
| Rename | `rename_refactoring --filePath <declaring file> --symbolName <old> --newName <new>` |
| Delete if unused | `safe_delete --filePath <declaring file> --symbolName <name>` |
| Change parameters | `change_api_signature` (read its schema first) |

1. Run with `--preview true` and read the affected files and `conflicts`.
2. Search the test folders for the name (trap 1).
3. Run again without `--preview`. Only `"applied": true` means that files changed.
4. After a timeout, check whether the change was made before you repeat it.
5. Fix the tests, then review `git diff`.

Renaming can change behavior here: JSON property names, API routes and EF Core column names may come from C# names. Check these before renaming a contract or entity member, and never rename inside existing migrations. Keep the `ColloManager` spelling.

## Check your change

1. `get_file_problems --filePath <file> --errorsOnly true` for each edited file. Use `--errorsOnly false` to include warnings. Test files are outside the solution, so rely on `dotnet build` for them.
2. `dotnet build` for the affected project.
3. `dotnet test` for the affected test project.

`reformat_file` rewrites the whole file. Skip it if that would mix unrelated formatting into your diff.

## Debug

Use the debugger only when code, logs and tests do not explain the behavior.

1. `xdebug_get_debugger_status`: do not disturb a session the user has started.
2. `xdebug_list_breakpoints`: leave breakpoints with owner `user` alone.
3. Start a session only within trap 2. If the user starts the app, set breakpoints first with `xdebug_set_breakpoints --breakpoints '[{"filePath":"<file>","line":<n>}]'`.
4. When paused, read `xdebug_get_stack` and `xdebug_get_frame_values`.
5. Afterwards remove only your own breakpoints and stop only a session you started.
