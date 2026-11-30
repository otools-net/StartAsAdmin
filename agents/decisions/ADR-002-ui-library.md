# ADR-002 — UI: WPF + WPF-UI (lepoco/wpfui)

**Status:** accepted (2026-11-30)

- WPF-UI 4.x (MIT) gives the Windows 11 Fluent look: `FluentWindow` + Mica, `NavigationView`,
  `InfoBar`, `Card`, `ToggleSwitch`, light/dark themes.
- Charts: simple WPF-templated bar charts (LiveCharts2 rejected: NU1701 warnings from .NET Framework-only dependencies).
- Markdown help: MdXaml.
- MVVM: CommunityToolkit.Mvvm source generators; DI via Microsoft.Extensions.Hosting.
- Alternatives considered: MaterialDesignInXAML (non-native look), HandyControl (less maintained),
  .NET built-in Fluent theme (fewer controls, no NavigationView).
