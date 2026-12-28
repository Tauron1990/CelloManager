@AGENTS.md

## Claude Code

- `AGENTS.md` is the shared source of truth for all agents. Put general project rules there; keep only Claude Code specifics in this file.
- Read [Plan.md](Plan.md) before writing an implementation plan, including in plan mode.
- Shared permissions live in `.claude/settings.json`; put personal overrides in `.claude/settings.local.json` and do not commit that file.
- The production databases are in `%APPDATA%\Tauron\CelloManager`. The deny rules cover Claude's file tools, not programs that open the files themselves.
- `dotnet run` on the host opens the real `spools.db` and `tasks.db` unless `DatabaseDirectory` points elsewhere. It is not pre-approved: ask the user before running it against the real databases.
- `CelloManager.UI.Hosting.Tests` uses disposable databases through `IsolatedHostFactory` and is safe to run.
