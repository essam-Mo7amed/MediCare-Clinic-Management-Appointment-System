# Run instructions

## Prerequisites

- Node.js **22.12.0 or later on a supported line**: `^22.12.0`, `^24.0.0`, or `>=26.0.0` (Vitest 5 engine requirement).
- npm (bundled with Node.js).
- A modern browser.

## Install and run

From the Medicare project root:

```sh
npm install
npm run dev
```

Open the local URL printed by Vite (normally `http://localhost:5173`). The app uses hash-based routes; select a role from the landing screen or use the role switcher in a workspace.

## Verification commands

```sh
npm run lint
npm test
npm run build
```

`npm test` runs Vitest unit tests for the pure business-rule helpers in `src/logic/`. `npm run build` writes the production bundle to `dist/`. `npm run preview` serves that bundle locally. No credentials, database, or backend service are needed.

## Manual UI review

Responsive checks were performed at 360px, 768px, and 1280px for every role route. The review covered light/dark theme rendering, the mobile bottom navigation and More drawer, keyboard-accessible dialogs, booking conflict and changed-terms behavior, failed reschedule preservation, early check-in denial, and the prescription print sheet. These checks complement the unit suite; they are not a formal accessibility, security, or production-readiness certification.

## Prototype data and persistence

All people, appointments, settings, reports, and outcomes are synthetic. Workflow changes are local/in-memory and may reset on reload; only the theme preference is stored in browser `localStorage`. No appointments are truly reserved, records are not persisted, notifications are not sent, files are not uploaded, and payment/export actions are simulations. Do not enter real patient information or credentials.
