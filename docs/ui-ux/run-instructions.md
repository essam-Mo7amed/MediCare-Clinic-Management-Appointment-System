# Run instructions

## Prerequisites

- A modern browser (or VS Code's integrated browser) with JavaScript enabled.
- No package manager, dependencies, backend, database, build tool, credentials, or network connection are required for the static prototype.

## Open

1. Open the project folder in VS Code.
2. Open the root `index.html` in a browser using VS Code's **Open in Browser** action / the browser integration, or open the file directly from the file manager.
3. Use **Demo role** to switch among Patient, Receptionist, Doctor, and Manager. Role switching is for design review; it is not sign-in or authorization.

The repository contains no `package.json`, project task configuration, README run script, ASP.NET solution/project, or backend. Therefore no `npm`, `dotnet`, database, or server command is claimed or required. I verified the static root page loaded in the integrated browser from the local file URL and its role-aware patient screen rendered. No automated test command exists in the inspected repository.

## Manual validation performed

- Loaded the static page and navigated every role's visible screens in the integrated browser.
- At 360px, 768px and 1280px browser viewport widths, checked every role's visible screen for page-wide horizontal overflow; none was detected. This is a manual browser review, not a responsive test suite.
- Exercised booking conflict and changed-terms/reconfirmation paths, successful simulated confirmation, late cancellation denial, failed reschedule preserving the original, manager stale-impact refresh, and early check-in denial.
- Reviewed patient view to confirm drafts are not rendered, and tried finalizing note with missing content / missing not-assessed reason.
- Checked editor diagnostics for the active JavaScript and HTML; no diagnostics were reported. No formal automated, security, accessibility, integration, or backend tests were run.

## Prototype data and persistence

All UI records and actions are synthetic/local and may reset on page reload; theme preference alone is stored in browser `localStorage`. No external requests or service integrations are made. Do not enter real patient information or credentials. A success message describes only a simulated design interaction, never a real booking or saved record.
