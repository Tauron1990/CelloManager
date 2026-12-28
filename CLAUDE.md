@AGENTS.md

## Claude Code

- `AGENTS.md` is the shared source of truth for all agents. Put general project rules there; keep only Claude Code specifics in this file.
- Read [Plan.md](Plan.md) before writing an implementation plan, including in plan mode.
- Shared permissions live in `.claude/settings.json`; put personal overrides in `.claude/settings.local.json` and do not commit that file.
- The production databases are in `%APPDATA%\Tauron\CelloManager`. The deny rules cover Claude's file tools, not programs that open the files themselves.
- `dotnet run` on the host opens the real `spools.db` and `tasks.db`. `CelloManager.UI.Hosting.Tests` skips `RepositoryStartUp` but still configures EverTask with the real `tasks.db`. Neither is pre-approved: ask the user before running them.
