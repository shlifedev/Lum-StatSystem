# Lumera StatSystem

- Use English for package maintenance, code comments, commit messages, and default documentation.
- Keep the Korean README and Unity guide alongside their English originals. Link both languages in each edition.
- Write English Starlight pages in `docs/src/content/docs/` and mirror their paths under `ko/`. Keep both examples and API names in sync.
- Start guides with a task and show the expected result. Keep examples small enough to try directly.
- From `docs/`, run `npm ci` once, `npm run dev` to preview, and `npm run build` to verify both languages.
- The docs site is dark only and follows the Unity Editor dark theme of the Stat Graph window (`docs/src/styles/theme.css`).
- Draw diagrams as Stat Graph nodes, wires, and formulas. Edit `docs/tools/diagrams.py` and run `python3 tools/diagrams.py` from `docs/`. The script also draws the window illustrations (`stat-graph-window.svg`, `diagram-overview.svg`), so update it when the Stat Graph window changes.
- Run every documented snippet against `dotnet/Lumera.Stats` before publishing a number.
