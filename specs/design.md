# Design System

The visual language of the Tasked web app: design tokens, primitives, components, and screens.
How the app is built is covered in [technical-requirements.md § 7](technical-requirements.md#7-frontend-angular).

## Principles

**Minimalist · professional · blue accent.**

1. **Quiet by default.** The interface is neutral greys and white. **Blue is the only accent** and is reserved for primary actions, focus, links, and the selected state. If everything is blue, nothing is.
2. **Content first.** Task titles and due dates carry the page. Chrome stays thin: no gradients, no decorative illustrations, no heavy shadows. Structure comes from spacing and 1 px borders.
3. **Colour has meaning.** Colours other than grey and blue appear only to signal state: red for overdue or destructive, green for completed, amber for warnings. Colour is never the only signal; there is always text or an icon too.
4. **Calm and predictable.** One primary action per screen, consistent placement, short subtle motion.
5. **Accessible by construction.** Every token pair used for text passes WCAG 2.1 AA.

---

## 1. Design tokens

Tokens are defined once in `src/styles/tokens.css` in a Tailwind v4 `@theme` block. Tailwind generates utilities from them (`bg-surface`, `text-fg-muted`, `border-border`, `rounded-md`, and so on).

**Rule:** the default Tailwind colour palette is **removed** (`--color-*: initial`). Components can only use semantic colours, so `bg-blue-600` can't creep in, and a future theme (such as dark mode) only has to change tokens.

### 1.1 Colour

#### Neutrals and surfaces

| Token | Value | Use |
|---|---|---|
| `--color-bg` | `#F8FAFC` | Page background |
| `--color-surface` | `#FFFFFF` | Cards, header, inputs, dialogs |
| `--color-surface-muted` | `#F1F5F9` | Hovered rows, segmented control track, skeletons |
| `--color-border` | `#E2E8F0` | Default 1 px borders and dividers |
| `--color-border-strong` | `#CBD5E1` | Input borders, hovered input borders |
| `--color-fg` | `#0F172A` | Primary text and headings |
| `--color-fg-muted` | `#475569` | Secondary text: descriptions, labels |
| `--color-fg-subtle` | `#64748B` | Tertiary text: hints, placeholders, metadata |
| `--color-fg-disabled` | `#94A3B8` | Disabled text (exempt from contrast rules) |

#### Accent (blue)

| Token | Value | Use |
|---|---|---|
| `--color-accent` | `#2563EB` | Primary buttons, links, selected state, focus ring |
| `--color-accent-hover` | `#1D4ED8` | Primary button hover, link hover |
| `--color-accent-active` | `#1E40AF` | Primary button pressed |
| `--color-accent-subtle` | `#EFF6FF` | Selected segment, "In progress" badge background, info banner |
| `--color-accent-subtle-fg` | `#1D4ED8` | Text on `accent-subtle` |
| `--color-on-accent` | `#FFFFFF` | Text and icons on `accent` |

#### Status

| Token | Value | Use |
|---|---|---|
| `--color-danger` | `#DC2626` | Destructive buttons, field error text, overdue icon |
| `--color-danger-hover` | `#B91C1C` | Destructive button hover |
| `--color-danger-subtle` | `#FEF2F2` | Error banner, overdue badge background |
| `--color-danger-subtle-fg` | `#B91C1C` | Text on `danger-subtle` |
| `--color-success` | `#15803D` | Success toast icon |
| `--color-success-subtle` | `#F0FDF4` | "Completed" badge background |
| `--color-success-subtle-fg` | `#15803D` | Text on `success-subtle` |
| `--color-warning` | `#B45309` | Warning icon |
| `--color-warning-subtle` | `#FFFBEB` | Conflict (412) banner |
| `--color-warning-subtle-fg` | `#B45309` | Text on `warning-subtle` |

#### Contrast check (WCAG 2.1 AA: 4.5:1 for normal text)

| Foreground on background | Ratio | Result |
|---|---|---|
| `fg` on `surface` | 17.9 : 1 | Pass |
| `fg-muted` on `surface` | 7.6 : 1 | Pass |
| `fg-subtle` on `surface` | 4.8 : 1 | Pass |
| `fg-subtle` on `bg` | 4.6 : 1 | Pass |
| `on-accent` on `accent` | 5.2 : 1 | Pass |
| `accent` on `surface` (links) | 5.2 : 1 | Pass |
| `accent-subtle-fg` on `accent-subtle` | 6.2 : 1 | Pass |
| `danger` on `surface` (error text) | 4.8 : 1 | Pass |
| `danger-subtle-fg` on `danger-subtle` | 5.9 : 1 | Pass |
| `success-subtle-fg` on `success-subtle` | 4.8 : 1 | Pass |
| `warning-subtle-fg` on `warning-subtle` | 4.8 : 1 | Pass |
| `fg-muted` on `surface-muted` (neutral badge, hovered row) | 6.9 : 1 | Pass |
| `fg-subtle` on `surface-muted` | 4.3 : 1 | **Fail: never use this pair for text** |

### 1.2 Typography

**Inter Variable**, self-hosted with `@fontsource-variable/inter` (no external font CDN), falling back to the system UI stack.

| Token | Size / line height | Weight | Use |
|---|---|---|---|
| `text-xs` | 12 / 16 px | 500 | Badges, metadata |
| `text-sm` | 14 / 20 px | 400 / 500 | Secondary text, labels (500), buttons (500), table content |
| `text-base` | 16 / 24 px | 400 | Body, inputs (16 px stops iOS zooming on focus) |
| `text-lg` | 18 / 28 px | 600 | Card and dialog titles |
| `text-xl` | 20 / 28 px | 600 | Page titles on mobile |
| `text-2xl` | 24 / 32 px | 600 | Page titles on desktop, the auth wordmark |

- Three weights only: **400** regular, **500** medium, **600** semibold. No bold (700).
- Headings use `tracking-tight` (−0.01em).
- Dates and counters use `tabular-nums`, so columns line up.
- Text is sentence case everywhere. No all-caps, except the optional `text-xs` section labels.

### 1.3 Spacing

A 4 px base (Tailwind `--spacing: 0.25rem`). Only these steps are used, to keep rhythm consistent:

| Step | 1 | 2 | 3 | 4 | 5 | 6 | 8 | 10 | 12 | 16 |
|---|---|---|---|---|---|---|---|---|---|---|
| px | 4 | 8 | 12 | 16 | 20 | 24 | 32 | 40 | 48 | 64 |

| Context | Spacing |
|---|---|
| Inside a control (button or input padding) | 8–12 px vertical, 12–16 px horizontal |
| Between a field's label, control, and hint or error | 6 px (`gap-1.5`) |
| Between form fields | 20 px |
| Card padding | 16 px on mobile, 24 px from `sm` up |
| Between page sections | 24–32 px |
| Page side padding | 16 px on mobile, 24 px at `sm`, 32 px at `lg` |

### 1.4 Radius, borders, and elevation

| Token | Value | Use |
|---|---|---|
| `--radius-sm` | 4 px | Badges, checkbox |
| `--radius-md` | 6 px | Buttons, inputs, selects, segmented control |
| `--radius-lg` | 8 px | Cards, dialogs, menus, toasts |
| `--radius-full` | 9999 px | Avatar, status dot, quick-complete button |

- **Borders, not shadows.** Cards and the header use a 1 px `border` and no shadow.
- Only **floating** elements (menus, dialogs, toasts) are raised:
  - `--shadow-overlay`: `0 10px 30px -10px rgb(15 23 42 / 0.20), 0 2px 6px rgb(15 23 42 / 0.06)`
- The dialog backdrop is `rgb(15 23 42 / 0.40)`, with no blur.

### 1.5 Motion

| Token | Value | Use |
|---|---|---|
| `--duration-fast` | 120 ms | Hover and focus colour changes |
| `--duration-base` | 180 ms | Menus, dialogs, toasts entering |
| `--ease-standard` | `cubic-bezier(0.2, 0, 0, 1)` | All transitions |

- Animate only `opacity`, `transform`, and colours. Never animate layout properties.
- Dialogs and menus fade in and scale from 98% to 100%. Toasts slide up 8 px.
- With `prefers-reduced-motion: reduce`, durations drop to 0 ms.

### 1.6 Layout and breakpoints

| Token | Value |
|---|---|
| `--container-content` | 960 px: the maximum content width |
| `--container-form` | 640 px: the maximum width of the create/edit form |
| `--container-auth` | 400 px: the width of the sign-in and register card |
| Header height | 56 px |
| Breakpoints | Tailwind defaults: `sm` 640, `md` 768, `lg` 1024 |
| Reference widths | **360** (phone), **768** (tablet), **1280** (desktop) |

### 1.7 Layering

| Layer | z-index |
|---|---|
| Sticky header | 10 |
| Menus and dropdowns | 20 |
| Dialog and backdrop | 40 |
| Toasts | 50 |

### 1.8 Icons

- **Lucide** (`@lucide/angular`, the successor of `lucide-angular`, which has no Angular 22 release): 16 px inline with text, 20 px standalone, stroke width 1.75, `currentColor`.
- The set used: `plus`, `pencil`, `trash-2`, `check`, `circle`, `circle-check`, `calendar`, `alert-circle`, `alert-triangle`, `info`, `x`, `chevron-down`, `log-out`, `loader-2`, `inbox`, `arrow-left`.
- Decorative icons are `aria-hidden="true"`. Icon-only buttons always have an `aria-label`.

### 1.9 `tokens.css` and `styles.css`

`styles.css` is the global stylesheet. It imports Tailwind, the font, and the tokens, and defines the base layer:

```css
/* src/styles/styles.css */
@import "tailwindcss";
@import "@fontsource-variable/inter";
@import "./tokens.css";

@layer base {
  html { @apply bg-bg text-fg font-sans antialiased; }
  :focus-visible { @apply outline-2 outline-offset-2 outline-accent; }
  @media (prefers-reduced-motion: reduce) {
    *, *::before, *::after { transition-duration: 0ms !important; animation-duration: 0ms !important; }
  }
}
```

`tokens.css` holds only the `@theme` block:

```css
/* src/styles/tokens.css */
@theme {
  --color-*: initial;               /* semantic colours only */

  --color-bg: #f8fafc;
  --color-surface: #ffffff;
  --color-surface-muted: #f1f5f9;
  --color-border: #e2e8f0;
  --color-border-strong: #cbd5e1;
  --color-fg: #0f172a;
  --color-fg-muted: #475569;
  --color-fg-subtle: #64748b;
  --color-fg-disabled: #94a3b8;

  --color-accent: #2563eb;
  --color-accent-hover: #1d4ed8;
  --color-accent-active: #1e40af;
  --color-accent-subtle: #eff6ff;
  --color-accent-subtle-fg: #1d4ed8;
  --color-on-accent: #ffffff;

  --color-danger: #dc2626;
  --color-danger-hover: #b91c1c;
  --color-danger-subtle: #fef2f2;
  --color-danger-subtle-fg: #b91c1c;
  --color-success: #15803d;
  --color-success-subtle: #f0fdf4;
  --color-success-subtle-fg: #15803d;
  --color-warning: #b45309;
  --color-warning-subtle: #fffbeb;
  --color-warning-subtle-fg: #b45309;

  --color-white: #ffffff;
  --color-transparent: transparent;
  --color-current: currentColor;

  --font-sans: "Inter Variable", ui-sans-serif, system-ui, -apple-system, "Segoe UI", sans-serif;

  --radius-sm: 4px;
  --radius-md: 6px;
  --radius-lg: 8px;

  --shadow-overlay: 0 10px 30px -10px rgb(15 23 42 / 0.2), 0 2px 6px rgb(15 23 42 / 0.06);

  --container-content: 60rem;
  --container-form: 40rem;
  --container-auth: 25rem;

  --ease-standard: cubic-bezier(0.2, 0, 0, 1);
}
```

### 1.10 Usage rules

- Components use **semantic utilities only** (`bg-surface`, `text-fg-muted`). No hex values, no arbitrary values (`bg-[#…]`, `p-[13px]`), and no inline `style`.
- Variants are expressed as a `computed()` map from input to class string inside each primitive. Feature code never rebuilds a button's look from raw utilities: it uses `<button tk-button variant="primary">`.
- Dark mode is **out of scope**. Because only semantic tokens are used, it could be added later as a `.dark { … }` token override without touching components.

---

## 2. Primitives (`shared/ui/`)

Primitives are presentational, generic, and know nothing about tasks. They use the `tk-` prefix. Native elements are enhanced with **attribute selectors** where possible (`<button tk-button>`, `<input tk-input>`), so native semantics, forms, and accessibility come for free.

### Button: `button[tk-button]`, `a[tk-button]`

| Input | Values | Default |
|---|---|---|
| `variant` | `primary` · `secondary` · `ghost` · `danger` | `secondary` |
| `size` | `sm` (32 px high, `text-sm`, 12 px horizontal padding) · `md` (40 px, `text-sm`, 16 px) | `md` |
| `loading` | boolean: shows a spinner in place of the leading icon, sets `aria-busy`, and blocks clicks | `false` |
| `fullWidth` | boolean | `false` |

| Variant | Rest | Hover | Pressed |
|---|---|---|---|
| `primary` | `bg-accent text-on-accent` | `bg-accent-hover` | `bg-accent-active` |
| `secondary` | `bg-surface text-fg border border-border-strong` | `bg-surface-muted` | `bg-border` |
| `ghost` | `text-fg-muted` | `bg-surface-muted text-fg` | `bg-border` |
| `danger` | `bg-danger text-on-accent` | `bg-danger-hover` | — |

Every variant: `rounded-md font-medium`, `inline-flex items-center gap-2`, and a colour transition of `--duration-fast`. When disabled: 50% opacity and `cursor-not-allowed`. **One `primary` button per view.**

### Icon button: `button[tk-icon-button]`

A square button (32 or 40 px), `ghost` style by default, with a required `aria-label`. It's used for row actions (edit, delete) and for closing dialogs.

### Text inputs: `input[tk-input]`, `textarea[tk-textarea]`, `select[tk-select]`

- 40 px high (a textarea starts at 4 rows), `text-base`, `bg-surface`, `border border-border-strong rounded-md`, 12 px horizontal padding.
- **Hover:** `border-fg-subtle`. **Focus:** `border-accent` plus the focus ring. **Invalid** (`aria-invalid="true"`): `border-danger`. **Disabled:** `bg-surface-muted text-fg-disabled`.
- Placeholders use `text-fg-subtle`. Placeholders are hints, never labels.
- Dates use a **native `<input type="date">`**, styled with the same tokens. It's accessible and gives a native picker on mobile.
- Selects use a native `<select>` with a `chevron-down` icon overlay.

### Field: `<tk-field>`

Wraps one control with its label, optional hint, and error:

```text
Title *                                     ← label: text-sm font-medium text-fg ("*" in fg-subtle, plus sr-only "required")
┌──────────────────────────────────────┐
│ Prepare Q1 budget                     │   ← projected control
└──────────────────────────────────────┘
⚠ Title is required.                        ← error: text-sm text-danger + alert-circle icon (replaces the hint)
```

- Inputs: `label`, `hint`, `error` (a string, or `null`), `required`.
- It generates IDs and wires up `for`, `aria-describedby` (hint and error), and `aria-invalid` on the projected control.
- The error appears only after the control is touched or the form is submitted.
- A `counter` option shows `120 / 2000` in `fg-subtle` (used for the description field).

### Segmented control: `<tk-segmented>`

A single-choice group with `role="radiogroup"` and arrow-key navigation.
- The track is `bg-surface-muted rounded-md p-1`. Each option is `text-sm font-medium text-fg-muted`.
- The selected option is `bg-surface text-fg` with a 1 px border, so it reads as raised without a shadow.
- Below 640 px it collapses into a `tk-select` with the same options.

### Toggle: `<tk-switch>`

A switch with `role="switch"` and a label on the right. When on, the track is `accent`; when off, it's `border-strong`. The thumb is white. Used for "Overdue only".

### Badge: `<tk-badge>`

| `tone` | Classes |
|---|---|
| `neutral` | `bg-surface-muted text-fg-muted` |
| `accent` | `bg-accent-subtle text-accent-subtle-fg` |
| `success` | `bg-success-subtle text-success-subtle-fg` |
| `danger` | `bg-danger-subtle text-danger-subtle-fg` |
| `warning` | `bg-warning-subtle text-warning-subtle-fg` |

All tones: `text-xs font-medium rounded-sm px-2 py-0.5`, with an optional 6 px status dot before the text.

### Card: `<tk-card>`

`bg-surface border border-border rounded-lg`, with 16 px padding (24 px from `sm` up). Optional `header` and `footer` slots are separated by a `border-border` divider.

### Banner: `<tk-banner>`

An inline, page-level message. `tone` is `info` (accent-subtle), `warning`, or `danger`. It has a leading icon, a title (`font-medium`), body text, and an optional action button on the right. It uses `role="status"`, or `role="alert"` for `danger`.

### Dialog: `TkDialogService` (built on `@angular/cdk/dialog`)

- A centred surface `rounded-lg shadow-overlay`, 440 px wide (full width minus 32 px on mobile), with 24 px padding.
- Structure: a title (`text-lg font-semibold`), a body (`text-sm text-fg-muted`), and actions aligned right (stacked full-width on mobile, primary on top).
- It traps focus, closes on `Esc` and on a backdrop click (except while an action is loading), and returns focus to the element that opened it.
- `confirm({ title, message, confirmLabel, tone })` returns `Promise<boolean>`.

### Toast: `ToastService`

- `success(message)` and `error(message)`. Toasts stack in the bottom right (bottom centre on mobile), at most 3.
- Each is a surface card with a `shadow-overlay`, a coloured leading icon (`circle-check` success, `alert-circle` danger), the text, and a close button.
- They auto-dismiss after 4 s for success, and stay until closed for errors. They use an `aria-live` region (`polite`, or `assertive` for errors).
- Used for **confirmation of completed actions** ("Task deleted") and **unexpected errors** (which include the `traceId`). Validation errors are **never** toasts; they appear on the fields.

### Menu: `<tk-menu>` (built on CDK overlay and CDK menu)

A dropdown surface (`rounded-lg shadow-overlay`, 4 px padding). Items are 36 px high with `text-sm` and hover `bg-surface-muted`. A `danger` item uses `text-danger`. It supports full keyboard navigation.

### Feedback

| Primitive | Spec |
|---|---|
| `<tk-spinner>` | A `loader-2` icon spinning, 16 or 20 px, `aria-label="Loading"` |
| `<tk-skeleton>` | A `bg-surface-muted rounded-md` block with a slow pulse (none under reduced motion) |
| `<tk-empty-state>` | Centred: a 40 px icon in `fg-subtle`, a title (`text-base font-medium`), text (`text-sm text-fg-muted`), and an optional action |

---

## 3. Components (feature-level)

### App shell: `core/layout`

```text
┌────────────────────────────────────────────────────────────┐
│ ▣ Tasked                                     Maya Lopez ▾ │  56 px, bg-surface, border-b, sticky
└────────────────────────────────────────────────────────────┘
          (page content, max 960 px, centred)
```

- **Wordmark:** a 20 px accent rounded square with a white `check`, followed by "Tasked" in `text-base font-semibold`. It links to `/tasks`.
- **User menu:** the display name and a `chevron-down`, opening a `tk-menu` with the email (in `fg-subtle`, not interactive) and **Sign out** (with a `log-out` icon).
- On mobile the name is replaced by a 32 px avatar circle showing initials (`bg-accent-subtle text-accent-subtle-fg`).

### Auth layout

The page background is `bg`. The wordmark sits centred above a `tk-card` 400 px wide, vertically centred with an offset of 15vh from the top. A footer link switches between "Sign in" and "Create account".

### Task filters: `task-filters`

```text
[ All | Not started | In progress | Completed ]   ( ) Overdue only        Sort: Due date ↑ ▾
```

- Status uses `tk-segmented`, overdue uses `tk-switch`, and sort uses a small `tk-select` (Due date ↑/↓, Created ↑/↓, Title A–Z/Z–A).
- It emits a single `filtersChange` with the whole filter state. `task-filter.ts` turns that state into the OData `filter` string.
- On mobile the filters stack: the status select at full width, then the overdue switch and the sort select on one row.

### Task list: `task-row` (≥ 768 px) and `task-card` (< 768 px)

Desktop row (a list of rows inside one `tk-card`, separated by `border-border` dividers, and highlighted with `bg-surface-muted` on hover):

```text
( ) Send meeting notes to the client                  [In progress]   ⚠ Overdue · Dec 2    ✎  🗑
    Include the action items from Thursday.
```

| Part | Spec |
|---|---|
| Quick complete | A 20 px circle button on the left: a `circle` icon, or a `circle-check` icon in `success` when completed. Clicking it toggles `completed` / `notStarted` with an optimistic update, which is rolled back with an error toast on failure. `aria-label="Mark as completed"`, or "Mark as not started". |
| Title | `text-sm font-medium text-fg`, on one line with an ellipsis. Completed: `text-fg-subtle line-through`. |
| Description | `text-sm text-fg-muted`, on one line with an ellipsis, hidden if empty. |
| Status | A `status-badge` (see below). |
| Due date | A `due-date` (see below), `tabular-nums`, right-aligned in a fixed-width column. |
| Actions | `tk-icon-button`s for edit (`pencil`) and delete (`trash-2`), always visible (with no reveal on hover, so they work on touch). |

Mobile card: the same content stacked inside its own `tk-card`, with the title on the first line and the badge and due date on a second line. The actions go in a `⋯` menu.

### Status badge: `status-badge`

| Status | Badge |
|---|---|
| `notStarted` | `neutral` · "Not started" |
| `inProgress` | `accent` · "In progress" |
| `completed` | `success` · "Completed" |
| Unknown value (extensible enum) | `neutral` · the raw value |

### Due date: `due-date`

| Case | Rendering |
|---|---|
| Today | "Today" in `text-fg font-medium` |
| Tomorrow | "Tomorrow" |
| Within 6 days | Weekday plus date: "Mon, Dec 8" |
| Later | "Dec 24", with the year added if it isn't the current one ("Jan 3, 2027") |
| **Overdue** (past and not completed) | `alert-circle` + "Overdue · Dec 2" in `text-danger`, plus a visually hidden full date |
| Completed and past | The plain date in `fg-subtle`, never shown as overdue |

All dates are formatted with Angular's `DatePipe` in the browser's locale and time zone.

### Task form: `task-form`

Used by both **New task** and **Edit task**. It sits inside a `tk-card` with a maximum width of 640 px.

| Field | Control | Notes |
|---|---|---|
| Title * | `tk-input` | Autofocused on the new page. Client checks: required, max 200. |
| Description | `tk-textarea` (4 rows) | With a counter out of 2000. |
| Status | `tk-select` | Defaults to "Not started". |
| Due date * | `input type="date"` | The minimum is today (local) for new tasks, or when the date is changed while editing. |

- Actions sit bottom right: **Cancel** (`secondary`, returns to the list, keeping its query string) and **Create task** or **Save changes** (`primary`, `loading` while saving). On mobile they stack at full width, primary on top.
- While a request is in flight the submit button is disabled, which prevents double posting.
- On `412`, a `warning` banner appears above the form: "This task was changed elsewhere. Reload to see the latest version." with a **Reload** action. The user's edits remain until they reload.

### Delete confirmation

`TkDialogService.confirm` with the title **"Delete task?"**, the message *"'{title}' will be permanently deleted."*, the confirm label **Delete** (`danger`), and **Cancel**. On success the row is removed and a "Task deleted" toast appears.

### Paging

Below the list, a centred `secondary` **Load more** button appears only while there is a `nextLink`. It shows `loading` while fetching. The new items are appended, and focus moves to the first new row.

---

## 4. Screens

| Route | Screen | Primary action | Page title |
|---|---|---|---|
| `/login` | Sign in: email, password, **Sign in**; "New here? **Create an account**" | Sign in | Sign in · Tasked |
| `/register` | Create account: display name, email, password (hint: "At least 8 characters, with a letter and a number"), **Create account**. On success it signs in automatically and goes to `/tasks`. | Create account | Create account · Tasked |
| `/tasks` | A header row with the title "My tasks" and **New task** (`primary`, with a `plus` icon), then the filters, then the list | New task | My tasks · Tasked |
| `/tasks/new` | A back link "← My tasks", the title "New task", and the form | Create task | New task · Tasked |
| `/tasks/:taskId/edit` | A back link, the title "Edit task", and the form, plus a **Delete** button (`ghost`, in `text-danger`) at the bottom left | Save changes | Edit task · Tasked |
| `**`, or a task that isn't found | An empty state: "Page not found", or "This task doesn't exist or was deleted.", with **Back to my tasks** | — | Not found · Tasked |

### Task list states

| State | What is shown |
|---|---|
| Loading (first load) | 5 skeleton rows inside the card. The filters stay interactive. |
| Empty, with no tasks at all | An empty state with the `inbox` icon, "No tasks yet", "Create your first task to get started.", and **New task** |
| Empty because of the filters | "No tasks match these filters" and a **Clear filters** button (`ghost`) |
| Error | A `danger` banner, "Couldn't load your tasks.", with a **Retry** action |
| Reloading after a filter change | The current rows stay at 60% opacity with a spinner in the card header. Nothing jumps. |

### Responsive behaviour

| Width | Behaviour |
|---|---|
| < 640 | 16 px side padding; filters stacked; task cards; full-width stacked form actions; avatar in the header |
| 640–767 | Segmented status control; still task cards |
| ≥ 768 | Task rows in a single card; inline form actions |
| ≥ 1024 | 32 px side padding; content capped at 960 px and centred |

Nothing scrolls horizontally at 360 px (AC-19).

---

## 5. Content and voice

- **Plain, short, and calm.** Use sentence case, no exclamation marks, and no blame ("Couldn't load your tasks", not "You caused an error").
- **Buttons are verbs that say what happens:** "Create task", "Save changes", "Delete", "Sign in". Avoid "OK", "Submit", and "Yes".
- **Errors say what's wrong and how to fix it:** "Due date must be today or later."
- Field error messages come from the API's ProblemDetails `errors` when present, so the UI and API wording match.
- Unexpected errors read "Something went wrong. Please try again.", with the reference `traceId` in smaller `fg-subtle` text so it can be quoted in support.

---

## Accessibility

Target: **WCAG 2.1 AA**.

| Area | Rule |
|---|---|
| Contrast | Only the token pairs in [§ 1.1](#11-colour) are used for text. |
| Focus | Every interactive element shows `:focus-visible`: a 2 px `accent` outline with a 2 px offset. The focus outline is never removed. |
| Target size | At least 32 px on desktop and 44 px on touch devices (`@media (pointer: coarse)` bumps `sm` buttons and icon buttons to 44 px). |
| Labels | Every control has a visible `<label>`. Placeholders are never used as labels. Icon buttons have an `aria-label`. |
| Colour independence | Status and overdue always come with text or an icon, never colour alone. |
| Forms | Errors are linked with `aria-describedby` and set `aria-invalid`. On a failed submit, focus moves to the first invalid field. |
| Keyboard | Every action is reachable with the keyboard. The segmented control uses arrow keys, dialogs trap and restore focus, and `Esc` closes overlays. |
| Announcements | Toasts and list updates ("12 tasks", "Task deleted") go through `aria-live`, using the CDK `LiveAnnouncer`. |
| Structure | One `<h1>` per page, landmarks (`<header>`, `<main>`, `<nav>`), and a skip link "Skip to content" before the header. |
| Page titles | Each route sets a unique `<title>` through the router's `title` property (see [§ 4](#4-screens)). |
| Motion | `prefers-reduced-motion` is respected ([§ 1.5](#15-motion)). |
| Zoom | The layout works at 200% browser zoom and 320 CSS px without loss of content. |
