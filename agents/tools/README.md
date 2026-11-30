# Agent tools

Reusable helpers written by agents for later sessions. Each tool documents itself in its header
(`Get-Help ./agents/tools/<tool>.ps1 -Full`). Add every new tool to this table.

| Tool | What it does |
|---|---|
| [screenshots.ps1](screenshots.ps1) | Renders the app's pages and wizard steps with generic sample data (light + dark) into `docs/images` for the README. `-All` keeps every picture. Debug build, needs an interactive desktop. |

Build and release scripts that are part of the product (publish, smoke test, packaging) stay in `build/`.
