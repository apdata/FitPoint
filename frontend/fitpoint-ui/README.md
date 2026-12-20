# FitPoint UI

React-Oberfläche der FitPoint-Desktop-App (WPF-Host mit WebView2, Backend ASP.NET Core auf 127.0.0.1).

## Stack

Vite, React 19, TypeScript (strict), Tailwind CSS v4, shadcn/ui-Konventionen (Radix), lucide-react, react-router, TanStack Query.

## Befehle

- `npm install` - Abhängigkeiten installieren
- `npm run dev` - Dev-Server auf Port 5173, `/api` wird an `http://127.0.0.1:5180` weitergeleitet
- `npm run build` - Typprüfung und Produktions-Build nach `dist/`
- `npm run lint` / `npm run typecheck`

## Hinweise

- Der API-Token kommt zur Laufzeit aus `window.fitpoint.apiToken` (vom Host injiziert). Im reinen Browser zeigt die App deshalb die Fehlerseite. Zum Entwickeln im Browser vor dem Laden `window.fitpoint = { apiToken: '...' }` setzen (z. B. per Konsole/Userscript).
- Routing per Hash (`#/inbox`), da der Build mit relativer Basis (`./`) arbeitet.
- Struktur: `src/features/<bereich>` je Fachbereich, `src/components/{ui,layout,common,dashboard}` geteilte Bausteine, `src/services` API-Client, `src/hooks` TanStack-Query-Hooks.
- Neue Navigationseinträge: `src/components/layout/nav-items.ts` und Route in `src/App.tsx`.
