# MediCare prototype design system

## Status and principles

This restrained interface system is a **visual design proposal**, not an approved clinic brand identity. The app is a React/Vite single-page front end. It uses CSS modules, React Bootstrap, Lucide icons, local Fontsource packages, and synthetic browser-local state; appearance and role navigation do not provide backend authorization.

1. Keep the four application roles distinct and hide irrelevant navigation/actions by role.
2. Separate appointment, visit, clinical-record and financial lifecycles in labels and layout.
3. Label scheduled and actual time distinctly, and scheduled fee / charge / collection / refund distinctly.
4. Explain boundary conditions before confirmation; preserve user input on failure.
5. Prefer readable lists and explicit text status over dense grids, color-only cues, or drag-only controls.
6. Disclose prototype simulation and data status wherever a user might infer a committed real operation.

## Tokens

| Token | Light | Dark |
|---|---|---|
| Brand primary / secondary | `#0F766E` / `#0E7490` | `#2DD4BF` / `#22D3EE` |
| Brand mint | `#5EEAD4` | `#5EEAD4` |
| Page / elevated surface | `#F2F9F9` / `#FFFFFF` | `#071719` / `#0E2528` |
| Primary / muted text | `#0B2A2C` / `#52706F` | `#E6F7F6` / `#8FB5B3` |
| Subtle border | `rgb(11 42 44 / 12%)` | `rgb(255 255 255 / 12%)` |
| Success / warning | `#047857` / `#92400E` | `#34D399` / `#FBBF24` |
| Danger / info | `#BE123C` / `#155E75` | `#FB7185` / `#22D3EE` |
| Focus | `#0E7490` | `#22D3EE` |
| Control / card / feature radius | `10px / 16px / 24px` | Same |

Status is always text plus a dot/icon; status colors are distinct from the brand primary. Text/status palette pairs target at least 4.5:1 contrast. Contrast values were checked for the default light/dark palette; this is not a formal WCAG certification.

### Typography and spacing

- Display font: local Bricolage Grotesque variable. Body font: local Cairo 400/500/600/700, with Segoe UI/sans-serif fallbacks. No remote font request is made.
- Body 16px / 1.5 line-height; compact labels minimum 12px; headings scale fluidly.
- Spacing basis: 4px; common increments 8, 12, 16, 24, 32px.
- Content max-width follows available viewport; desktop navigation rail is 264px; at 767px and below it collapses into a role-aware bottom bar with a More drawer. The top bar wraps up to 1000px.
- Component breakpoints are fluid; verified target viewports: 360px, 768px, and 1280px, with no page-wide horizontal overflow. Interactive controls have a 44px minimum target (checkbox labels provide the target area).

## Components

- **Navigation:** labeled MediCare header; role selector for demonstration; active-page state; role-specific nav; page title; theme control. Role switching is a demo convenience, not authentication. The Demo pill opens the About dialog; no persistent banner is used.
- **Buttons:** primary action for the next important step; secondary for navigation/neutral actions; danger for irreversible simulated actions; disabled state communicates unavailable action and has explanatory text where necessary.
- **Forms:** visible labels, native inputs/selects, inline associated error text, preserved values on failure, clear required indication; no placeholder-only labels.
- **Search and filters:** specialization, availability and local demo search; explicit clear/no-match states.
- **Cards and lists:** cards are primary mobile presentation; operational appointment and waiting records show scheduled and actual timestamps as separate labeled values.
- **Tables:** desktop-first only for analytical output; place wide data in a labeled, explicitly scrollable region. Never shrink into unreadable columns on mobile.
- **Status chips:** label plus dot includes lifecycle status; color is supplementary and separate from brand teal. Appointment, visit, clinical, financial and delivery states use distinct text.
- **Dialogs/panels:** named title, description, cancel/confirm order, Escape/close behavior and focus return; narrow viewport uses full-width, scrollable panel.
- **Alerts/toasts:** persistent inline result where action decisions are required; polite live region for completed demo outcomes; assertive region only for blocking error.
- **Calendar/list:** a plain agenda list is always available and primary for keyboard operation; no drag-and-drop dependency.
- **Chart/report:** value labels and textual summary alongside visual plot; filters update matching tables/summary; rate shows numerator and denominator, zero denominator displays N/A.
- **Empty/loading/unavailable:** explicitly distinguish no matching slots, loading simulation, and unavailable/stale data; never fabricate live availability.
- **Print view:** prescription content with patient/doctor/issue date/instructions/version/status; navigation and controls are hidden and the sheet prints with a white background and dark text.

## Interaction and accessibility decisions

- Semantic `header`, `nav`, `main`, `section`, headings, buttons and forms; all controls have accessible names.
- Keyboard-operable role selection, navigation, booking, cancellation, check-in and released-record viewing; visible `:focus-visible` ring.
- Associate error text with inputs using `aria-describedby`; update `aria-invalid`; announce outcomes using `aria-live`.
- Dialogs use `role="dialog"`, `aria-modal`, accessible title/description, Escape close, initial focus and focus restoration.
- Do not convey error/success/disabled state solely through color. Preserve adequate spacing and touch targets.
- Avoid displaying unauthorized clinical details in operational views and notification preview examples.
- Theme choice persists in `localStorage` as a browser demo preference only; there is no user/account persistence. Theme does not alter policy or data.
- Motion is limited to the landing entrance and action feedback; animated properties use transform/opacity only. Reduced-motion preferences disable animations and transitions.
- No real SMS/email, SignalR, SQL, Azure, uploads, account linking or exports occur. Any simulated completion is labeled as local demo behavior.

## Business rules versus visual choices

Business rules and role boundaries come only from the provided requirements baseline. Tokens, layout, component shapes, neutral wording and responsive breakpoints are design choices. INITIAL SETTING examples are shown as synthetic prototype values; they are not facts about an operating clinic. Open decisions remain open, especially the actual schedule/fees, identity-linking evidence, integration accounts and recovery controls.
