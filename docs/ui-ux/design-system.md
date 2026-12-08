# MediCare prototype design system

## Status and principles

This restrained interface system is a **visual design proposal**, not an approved brand identity. The repository has no usable logo, clinic brand, typeface, or existing design tokens. MediCare wordmark treatment, colors, spacing and type are therefore neutral proposal choices. It uses existing static HTML/CSS/JavaScript conventions and adds no framework or external service. The UI is a synthetic, local-only demo; appearance and role navigation do not provide backend authorization.

1. Keep the four application roles distinct and hide irrelevant navigation/actions by role.
2. Separate appointment, visit, clinical-record and financial lifecycles in labels and layout.
3. Label scheduled and actual time distinctly, and scheduled fee / charge / collection / refund distinctly.
4. Explain boundary conditions before confirmation; preserve user input on failure.
5. Prefer readable lists and explicit text status over dense grids, color-only cues, or drag-only controls.
6. Disclose prototype simulation and data status wherever a user might infer a committed real operation.

## Tokens

| Token group | Light proposal | Dark proposal / use |
|---|---|---|
| Page / elevated surface | `#F4F7FA` / `#FFFFFF` | `#101923` / `#182431` |
| Secondary surface | `#EAF0F4` | `#223342` |
| Primary text / muted text | `#172B3A` / `#526575` | `#EDF4F7` / `#B6C5CE` |
| Border / focus | `#D5E0E7` / `#0B73A8` | `#354A59` / `#75C9F0` |
| Primary action | `#087E8B` | `#63D0D0` |
| Success | `#176B4D` | `#77D4A8` |
| Warning | `#805500` | `#F5C568` |
| Danger | `#A52E43` | `#FF8797` |
| Info | `#185C86` | `#8CCCF2` |

Status colors are always paired with readable status text or an icon/shape label. Token contrast requires visual review; no formal WCAG conformance or accessibility certification is claimed.

### Typography and spacing

- System stack: `system-ui`, Segoe UI, sans-serif; no remote font.
- Body 16px / 1.5 line-height; compact labels minimum 12px; headings scale fluidly.
- Spacing basis: 4px; common increments 8, 12, 16, 24, 32px.
- Content max-width follows available viewport; desktop navigation rail is approximately 248px; mobile collapses into horizontal role-aware navigation.
- Breakpoints: 720px (single-column forms/cards), 980px (navigation/layout transition), with fluid behavior between and beyond. Review target widths: 360px and 1280px.

## Components

- **Navigation:** labeled MediCare prototype header; role selector for demonstration; active-page state; role-specific nav; page title; theme control. Role switching is a demo convenience, not authentication.
- **Buttons:** primary action for the next important step; secondary for navigation/neutral actions; danger for irreversible simulated actions; disabled state communicates unavailable action and has explanatory text where necessary.
- **Forms:** visible labels, native inputs/selects, inline associated error text, preserved values on failure, clear required indication; no placeholder-only labels.
- **Search and filters:** specialization, availability and local demo search; explicit clear/no-match states.
- **Cards and lists:** cards are primary mobile presentation; operational appointment and waiting records show scheduled and actual timestamps as separate labeled values.
- **Tables:** desktop-first only for analytical output; place wide data in a labeled, explicitly scrollable region. Never shrink into unreadable columns on mobile.
- **Status chips:** label includes lifecycle status; color is supplementary. Appointment, visit, clinical, financial and delivery states use distinct text.
- **Dialogs/panels:** named title, description, cancel/confirm order, Escape/close behavior and focus return; narrow viewport uses full-width, scrollable panel.
- **Alerts/toasts:** persistent inline result where action decisions are required; polite live region for completed demo outcomes; assertive region only for blocking error.
- **Calendar/list:** a plain agenda list is always available and primary for keyboard operation; no drag-and-drop dependency.
- **Chart/report:** value labels and textual summary alongside visual plot; filters update matching tables/summary; rate shows numerator and denominator, zero denominator displays N/A.
- **Empty/loading/unavailable:** explicitly distinguish no matching slots, loading simulation, and unavailable/stale data; never fabricate live availability.
- **Print view:** prescription content with patient/doctor/issue date/instructions/version/status; navigation controls omitted by print stylesheet.

## Interaction and accessibility decisions

- Semantic `header`, `nav`, `main`, `section`, headings, buttons and forms; all controls have accessible names.
- Keyboard-operable role selection, navigation, booking, cancellation, check-in and released-record viewing; visible `:focus-visible` ring.
- Associate error text with inputs using `aria-describedby`; update `aria-invalid`; announce outcomes using `aria-live`.
- Dialogs use `role="dialog"`, `aria-modal`, accessible title/description, Escape close, initial focus and focus restoration.
- Do not convey error/success/disabled state solely through color. Preserve adequate spacing and touch targets.
- Avoid displaying unauthorized clinical details in operational views and notification preview examples.
- Theme choice persists in `localStorage` as a browser demo preference only; there is no user/account persistence. Theme does not alter policy or data.
- No real SMS/email, SignalR, SQL, Azure, uploads, account linking or exports occur. Any simulated completion is labeled as local demo behavior.

## Business rules versus visual choices

Business rules and role boundaries come only from the provided requirements baseline. Tokens, layout, component shapes, neutral wording and responsive breakpoints are design choices. INITIAL SETTING examples are shown as synthetic prototype values; they are not facts about an operating clinic. Open decisions remain open, especially the actual schedule/fees, identity-linking evidence, integration accounts and recovery controls.
