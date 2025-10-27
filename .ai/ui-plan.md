# UI Architecture for SlotBook

## 1. UI Structure Overview

SlotBook's UI is a server-rendered MVC application (ASP.NET Core MVC with Razor views) progressively enhanced with lightweight JavaScript for booking and cancellation operations. The primary interface is a weekly calendar grid displaying 7 days with time slots generated from configured working hours and slot length. The architecture prioritizes simplicity, immediate user feedback, and resilience under small concurrent loads (≤10 users).

Key architectural characteristics:
- **Server-side first**: Initial calendar rendering via Razor views with full HTML generation; subsequent interactions use Fetch API for non-blocking AJAX operations
- **Optimistic UI pattern**: Immediate visual feedback on user actions with server validation and rollback on errors; server remains the authoritative source of truth
- **Constrained navigation**: Week navigation limited to current week (offset 0) through 12 weeks future (offset 12); no backward navigation to past weeks
- **Four-state slot visualization**: Available (white), My Booking (green with cancel icon), Taken by others (gray), Disabled/past (light gray with diagonal stripes)
- **Layered feedback system**: Non-blocking toast notifications for standard outcomes; Bootstrap modals for critical errors (session expiration, server failures)
- **Desktop-first design**: Primary layout optimized for desktop; basic responsive adjustments for tablet/mobile as nice-to-have (no single-day mobile view in MVP)
- **UTC operation without UI indication**: All times stored and processed in UTC; no timezone labels displayed per planning session decision
- **Icon-based interactions**: Book actions represented by icon buttons; Cancel actions represented by delete/trash icon buttons; Loading states shown with spinner icons

### 1.1 Key Requirements Summary (extracted from PRD)
- Authentication: Google OAuth only; auto-redirect to weekly calendar post-login.
- Calendar: Weekly grid as primary view; show working days/hours from configuration; display up to 12 weeks in the future; current and past time slots are read-only/disabled.
- Booking: One-click booking; enforce one booking per user per day; only future slots; within working days/hours; idempotency to prevent duplicates; optimistic concurrency handling.
- Cancellation: One-click cancellation for own future bookings; past bookings cannot be canceled.
- Configuration: Slot length, working hours, working days, time display format defined in appsettings; validated on startup; requires restart to apply changes.
- Feedback & Errors: Immediate button-level feedback; clear error messages; automatic refresh on conflicts.
- Technical constraints: ≤10 concurrent users; modern browsers; desktop-first; no admin UI; UTC single timezone.

Notes aligning with session decisions:
- No visible timezone label/tooltips in the UI (despite UTC operation).
- No navigation to past weeks; previous button only navigates toward current week when viewing future weeks.
- Loading indication uses a simple spinner overlay for full refreshes.
- Toasts replace each other (no stacking).

### 1.2 API Endpoints Summary (for UI integration)
- GET `/` or `/Home/Index` — Landing view (unauthenticated); redirect to calendar if already authenticated.
- GET `/Auth/Login` — Initiate Google OAuth.
- GET `/Auth/GoogleResponse` — OAuth callback; then redirect to calendar.
- GET `/Auth/Logout` — End session; redirect to `/`.
- GET `/Calendar/Index?weekOffset={0..12}` — Render weekly calendar; returns full Razor view.
- POST `/Calendar/Book` — JSON: `{ slotDateTime, idempotencyKey }`; returns booking outcome.
- POST `/Calendar/Cancel` — JSON: `{ bookingId }`; returns cancellation outcome.
- GET `/Home/Error?statusCode=...` — Error view.

Compatibility guarantees:
- Week navigation uses `weekOffset` clamped to [0..12].
- Booking requests must send UTC datetimes aligned with configured slot length; client generates a GUID idempotency key per attempt.
- UI treats 409 Conflict as a signal to refresh the calendar data.

### 1.3 User Stories Coverage (mapping highlights)
All PRD user stories US-001 to US-030 are supported by the following view flows and components:
- Authentication (US-001–US-003): Landing, Auth redirects, session expiration modal, calendar auto-redirect.
- Calendar & Navigation (US-004–US-007): Calendar grid with color states; next/previous limited to [0..12]; past/current slots disabled.
- Booking (US-008–US-013): Clickable “Book” buttons with loading state, idempotency, optimistic UI, and rollback.
- Conflicts (US-014–US-015): Error toast on 409 + automatic refresh.
- Cancellation (US-016–US-018): “My Booking” cells provide cancel action; immediate availability after success; past bookings read-only.
- Config & Validation (US-019–US-023): Slots generated from configuration; only working days/hours displayed.
- Errors & Edge (US-024–US-028): Clear messages for invalid operations; OAuth failures handled.
- Limits & Timezone (US-029–US-030): Performance at small concurrency; UI intentionally omits timezone label while still operating in UTC.

A full story-by-story mapping to views and UI elements is provided in Section 2 per view details and in Section 4 navigation/flows notes.

## 2. View List

For each view, the following are specified: name, path, purpose, key information, key components, and UX/accessibility/security considerations.

### 2.1 Landing Page
- View name: Landing Page
- View path: `/` or `/Home/Index`
- Main purpose: Entry point for unauthenticated users; start Google OAuth.
- Key information to display:
  - App purpose summary (1–2 lines)
  - Primary call-to-action: Login with Google
  - Minimal branding
- Key view components:
  - Primary button: “Login with Google” → `/Auth/Login`
  - Conditional redirect: If authenticated, immediately redirect to `/Calendar/Index`
- UX considerations:
  - Clear, single-focus CTA; fast path to booking
  - Keep copy brief to minimize time-to-first-booking
- Accessibility considerations:
  - Button is keyboard-focusable; aria-label “Login with Google”
  - Visible focus outlines; sufficient contrast
- Security considerations:
  - No PII displayed; no sensitive data in query strings
  - Use HTTPS; standard cookie attributes via platform

### 2.2 Calendar View
- View name: Weekly Calendar
- View path: `/Calendar/Index?weekOffset={0..12}`
- Main purpose: Primary interface to view availability, book, and cancel.
- Key information to display:
  - Week range header (e.g., “October 27 – November 2, 2025”)
  - Navigation controls: Previous (only when weekOffset > 0) and Next (disabled at 12)
  - 7-day grid: Mon–Sun
  - Time slots for configured working hours at configured slot length
  - Slot states: Available (white), My Booking (green), Taken (gray), Disabled (light gray with diagonal stripes). Non-working days show disabled rows/cells.
  - User identity snippet in top navigation: “Welcome, {User Name} | Logout”
- Key view components:
  - Global navigation bar: Logo/title; user name; Logout link
  - Week header: Prominent date range
  - Week navigation buttons: Prev/Next with disabled states
  - Calendar grid (7 columns × N rows based on slot length & hours)
  - Slot cells:
    - Available: Book button/icon; disabled during request; shows spinner on click
    - My Booking: Cancel button/icon; disabled during request
    - Taken: Non-interactive label “Taken”
    - Disabled (past/current/non-working): Non-interactive label “Unavailable” and visual pattern
  - Feedback UI:
    - Toast notifications (top-right or top-center)
    - Loading overlay/spinner during full refreshes
  - Session expiration modal (triggered on 401)
- UX considerations:
  - Immediate button state changes on click; prevent double submissions
  - Auto-refresh calendar after 409 Conflict; highlight changed cell briefly
  - Do not allow booking on the current day or in the past
  - Do not navigate to weeks < current week; Previous is only enabled when returning toward current from a future week
  - Consistent time formatting per configuration (12h/24h)
- Accessibility considerations:
  - Semantic structure: <nav>, <main>, headings for week
  - Keyboard navigation across interactive cells (Tab/Shift+Tab); Enter/Space activate
  - ARIA labels on buttons (e.g., “Book slot for Tuesday October 28 at 10:00 AM”)
  - `aria-disabled="true"` for disabled slots; not just color reliance (use text/pattern)
  - Toast container uses `aria-live="polite"` for announcements
  - Maintain focus on the clicked control after AJAX completes
- Security considerations:
  - No exposure of other users’ data (only status, not identities)
  - Anti-forgery tokens may be added post-MVP; JSON endpoints authenticated via cookies
  - Respect secure cookie defaults; no inline unsanitized HTML in toasts

### 2.3 Error Page
- View name: Error Page
- View path: `/Home/Error?statusCode={400|403|404|409|500}`
- Main purpose: Display friendly error messages and recovery actions.
- Key information to display:
  - Error code and human-readable message
  - Suggested action (e.g., “Return to Calendar”, “Login Again”)
- Key view components:
  - Structured message area with code and description
  - Action buttons/links back to safe destinations
- UX considerations:
  - Clear language; avoid technical jargon
  - Do not show stack traces in production
- Accessibility considerations:
  - Logical heading levels; descriptive link text
  - Respect reduced motion preferences for any transitions
- Security considerations:
  - No sensitive diagnostic details; generic messages

### 2.4 Shared Layout & UI Components (cross-cutting)
- View name: Shared Layout
- View path: Applied via `_Layout.cshtml`
- Main purpose: Consistent header/navigation, scripts, and containers across views.
- Key information to display:
  - App title/logo
  - Authenticated user’s name; Logout link
- Key components:
  - Header/navbar with identity & logout
  - Toast container (positioned top-right or top-center)
  - Modal root element for session expiration
- UX considerations:
  - Keep header slim to maximize calendar space
- Accessibility considerations:
  - `<nav role="navigation">` and skip-to-content link
- Security considerations:
  - Ensure user name is HTML-encoded; logout is a properly authenticated route

## 3. User Journey Map

Primary journey: First-time user books an appointment
1) User visits `/` → clicks “Login with Google” → completes OAuth → redirected to `/Calendar/Index` (US-001).
2) Calendar shows current week; user scans for white (available) future slots (US-004, US-010).
3) User clicks a desired slot’s Book button; button disables and shows spinner (US-008, US-012, US-013).
4) Server validates and creates booking; success response turns slot green and shows success toast (US-012).
5) If conflict (409), show error toast and automatically refresh calendar; user selects another slot (US-014, US-015).

Secondary journey: Cancel a booking
1) On calendar, user locates green slot (my booking) (US-004, US-016).
2) Clicks Cancel; button disables and shows spinner.
3) Success: slot turns white; success toast appears (US-018). Past bookings remain read-only (US-017).

Additional flows
- Navigation: Next/Previous buttons move forward/back within [0..12] weeks; never before current week (US-005). Past weeks are not reachable; returning from future weeks to current week uses Previous (session decision vs. PRD US-006).
- Session expiration: Booking/cancel attempts on expired sessions trigger a modal prompting login; Login button routes to `/Auth/Login` (US-003).
- Network failure: Show error toast and revert UI state; user can retry (US-027).
- OAuth failure: Landing shows friendly error; retry option (US-028).

Wayfinding and feedback
- Prominent week range header anchors context.
- Disabled states for non-interactive cells reduce confusion.
- Toasts confirm all key actions; auto-dismiss in 3–5 seconds; newest toast replaces previous.

## 4. Layout and Navigation Structure

Global layout
- Top navbar: App title/logo (left); identity and Logout (right).
- Main content: Calendar view occupies the bulk of the page to minimize scrolling.
- Feedback layers: Toast container (z-top), modal root for session expiration, loading overlay with spinner during full refreshes.

Navigation model
- Entry points:
  - Unauthenticated: `/` → `/Auth/Login` → `/Auth/GoogleResponse` → `/Calendar/Index`
  - Authenticated: direct to `/Calendar/Index` (auto-redirect from `/`).
- Intra-app navigation:
  - Week navigation via Previous/Next buttons adjusting `weekOffset`:
    - `weekOffset = 0` is current week; Previous disabled.
    - `weekOffset ∈ [1..12]` enables both buttons; Next disabled at 12.
    - Negative offsets are not generated by UI and not supported by navigation controls.
- No deep-link subviews; slot actions are in-place interactions via AJAX.

Key UI elements per view (summary)
- Landing: Login CTA; concise explainer text.
- Calendar header: Week range; Previous/Next buttons with disabled states.
- Calendar grid: 7 columns; rows from working hours start to end in slot-length increments.
- Slot cell elements:
  - Label for time
  - Book button (available) with loading state and idempotency key generation
  - Cancel button (my booking) with loading state
  - Static status text for taken/disabled
- Feedback components: Toasts (`aria-live="polite"`), session expiration modal, loading spinner overlay.

Accessibility & usability
- Keyboard-accessible controls; visible focus rings; correct tab order.
- ARIA labels for slot actions; `aria-disabled` on non-interactive slots; do not rely on color alone.
- Sufficient color contrast and pattern usage for disabled state.
- Maintain focus on the triggered button after asynchronous updates.

Security & privacy
- No exposure of other users’ PII in the UI.
- Cookies `HttpOnly`, `Secure`, `SameSite=Strict` via platform defaults.
- Consider anti-forgery tokens for POST forms if used; authenticated JSON endpoints protected by cookie auth.

Edge cases and error states (selected)
- Conflict (409): Error toast + calendar refresh; highlight changed slot briefly.
- Validation (400): Clear toast messages (e.g., one-per-day, outside hours/days, misaligned slot time).
- Unauthorized (401): Session expiration modal with Login action.
- Forbidden (403): Attempt to cancel someone else’s booking shows error toast; no sensitive leakage.
- Not found (404): Booking not found during cancel; show toast; refresh view.
- Server error (500) or network failures: Modal for critical, toast for transient; allow retry.

Backend compatibility checklist
- Week navigation constrained to `weekOffset` [0..12].
- Slot datetimes sent as UTC; minute alignment to configured slot length.
- Generate a UUID per booking request; pass as `idempotencyKey`.
- Treat 409s as triggers for immediate UI refresh.

Requirement-to-UI mapping (high-level)
- FR-001/005 (Auth + redirect): Landing + auto-redirect to calendar.
- FR-006–FR-012 (Calendar): Weekly grid, header, prev/next, disabled past/current; time format applied.
- FR-013–FR-022 (Booking): Book buttons, disabled states, idempotency, validation messages.
- FR-023–FR-026 (Cancellation): Cancel buttons on green cells; past bookings non-interactive.
- FR-027–FR-033 (Config/Feedback): Grid generated from config; button loading states and toasts.
- FR-034–FR-036 (Conflicts): Error toasts, auto-refresh flow.
- FR-040–FR-046 (Tech constraints): Desktop-first; modern browser features only; no admin UI.

This UI architecture ensures a coherent, accessible, and secure experience aligned with the API plan and planning session decisions while fully supporting the MVP’s functional scope.