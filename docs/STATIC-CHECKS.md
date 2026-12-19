# Operations static checks

- Project files and solution XML parsed; all JSON files parsed. Seven projects preserved.
- `node --check` passed on site.js and theme.js.
- Browser checks used representative static HTML with the actual CSS, JavaScript and SVG icon definitions, not rendered Razor pages or SQL data.
- Four static screens (overview, chemical containers, container details, toolkit) checked at 360, 768 and 1440 CSS pixels: no document-level horizontal overflow after fixing overview grid sizing. Tables intentionally scroll horizontally within their own region.
- Browser theme switch, mobile drawer Escape behavior, molarity example (1 mol/L), and manual atom placement / bond connection passed. No browser JavaScript exceptions during these representative checks.
- No .NET SDK or SQL Server in the build environment; compilation, Razor rendering, migrations, account flow, SQL persistence, concurrency and authorization integration tests are not executed. Source is supplied with local build instructions and test cases. These are not certification results.
