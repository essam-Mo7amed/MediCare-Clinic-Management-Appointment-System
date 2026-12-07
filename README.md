# MediCare front-end prototype

MediCare is a responsive, multi-role clinic interface prototype for Patient, Receptionist, Doctor, and Manager workflows. It demonstrates patient journeys, operational scheduling, clinical workspace examples, reports, settings, and finance screens using synthetic data only.

**This is a front-end prototype, not a clinic service.** There is no backend, authentication, authorization enforcement, database, persistence for workflow actions, real messaging, file storage, payment processing, or real export generation. Do not enter real patient information or credentials.

## Stack

- React 18, React Router 7, and Vite 6.
- React Bootstrap, CSS Modules, and Lucide icons.
- Local Fontsource fonts: Bricolage Grotesque (display) and Cairo (body).
- ESLint 9 and Vitest 5.

## Requirements and commands

Use Node.js **22.12.0+ on a supported line** (`^22.12.0`, `^24.0.0`, or `>=26.0.0`) and npm.

```sh
npm install
npm run dev
```

Run checks and create a production build:

```sh
npm run lint
npm test
npm run build
```

`npm run preview` serves the built `dist/` output locally. See [docs/ui-ux/run-instructions.md](docs/ui-ux/run-instructions.md) for UI review notes.

## Project structure

```text
src/
  app/                 Roles and React contexts/providers
  components/
    layout/            Shell, navigation, top bar, role workspace
    ui/                Shared buttons, cards, fields, badges, dialogs
  data/                Synthetic fixture data
  features/
    auth/ landing/     Access and landing screens
    patient/           Patient profile, directory, booking, records
    reception/         Desk, registration, queue, collections
    doctor/            Schedule, consultation, clinical workspace
    manager/           Operations, reports, settings, finance
  hooks/               Shared UI/workflow hooks
  logic/               Pure business rules and unit tests
  styles/              Tokens, Bootstrap overrides, motion, print

docs/ui-ux/            Inventory, flows, design system, run guide
```

The `@/` import alias points to `src/`.

## Conventions and adding a screen

- Put each screen/component in a PascalCase `.jsx` file and pair it with a same-name `.module.css` file; keep files near or below 200 lines.
- Keep synthetic fixtures in `src/data/`. Put business rules and validation in `src/logic/`, with focused `.test.js` coverage.
- Use shared components, tokens, hooks, and the `@/` alias. Avoid inline styles except data-driven runtime values.
- To add a role screen: add its navigation entry in `src/app/roles.js`, implement the component and CSS module in the matching `src/features/<role>/` folder, then connect the route ID in `src/components/layout/WorkspaceContent.jsx`.
- Preserve role boundaries and keep Appointment, Visit, and Clinical record lifecycles separate. Keep accessible labels, associated errors, keyboard operation, visible focus, and reduced-motion behavior.

## Scope

All people, appointments, schedules, reports, settings, and workflow outcomes are synthetic. Workflow state is local/in-memory and may reset on reload; only the theme preference is stored in browser `localStorage`. A successful demo message never represents a real booking or saved record.
