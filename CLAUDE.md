@AGENTS.md

## Claude Code

- `AGENTS.md` is the shared source of truth for all agents. Put general project rules there; keep only Claude Code specifics in this file.
- Read [Workflow.md](Workflow.md) before starting a change, and also [planning.md](docs/workflow/planning.md) and [Plan.md](Plan.md) before writing an implementation plan, including in plan mode.
- General-purpose subagents load this file and `AGENTS.md` by themselves; do not tell them to read `AGENTS.md` again.
- Shared permissions live in `.claude/settings.json`; put personal overrides in `.claude/settings.local.json` and do not commit that file.
- The production databases are in `%APPDATA%\Tauron\CelloManager`. The deny rules cover Claude's file tools, not programs that open the files themselves.
- Run the host only with an explicit `--DatabaseDirectory`; "Data safety" in `AGENTS.md` explains when `dotnet run` opens the real `spools.db` and `tasks.db`. Ask the user before running it against the real databases.
- `CelloManager.UI.Hosting.Tests` uses disposable databases through `IsolatedHostFactory` and is safe to run.
