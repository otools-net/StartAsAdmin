# Agent tools

Reusable helpers written by agents for later sessions. Each tool documents itself in its header
(`Get-Help ./agents/tools/<tool>.ps1 -Full`) or in its folder's README. Add every new tool to this table.

| Tool | What it does |
|---|---|
| [screenshots.ps1](screenshots.ps1) | Renders the app's pages and wizard steps with generic sample data (light + dark) for the READMEs: English into `docs/images`, Spanish and Russian into `docs/images/es` and `docs/images/ru` (`-Language` to pick). `-All` keeps every picture. Debug build, needs an interactive desktop. |
| [texts/](texts/README.md) | `node agents/tools/texts/find-hard-sentences.mjs [file…]` lists the English user texts' sentences that may be hard to read (long, chained, asides, no verb, missing "that"). Serves the `user-texts` skill. `npm install --prefix agents/tools/texts` once. |

Build and release scripts that are part of the product (publish, smoke test, packaging) stay in `build/`.
