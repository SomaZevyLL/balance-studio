# Balance Studio Design System (`Web/DESIGN_SYSTEM.md`)

Unified desktop-grade dark UI specification for both **Admin Studio (`7075` / `index.html`)** and **Guest Portal (`7076` / `portal.html`)**.

---

## 1. Semantic Design Tokens (`Web/styles.css` `:root`)

### Surfaces (Strictly 3 Dark Levels)
| Token | Legacy Alias | Value | Usage |
|---|---|---|---|
| `--surface-0` | `--bg` | `#0d1016` | Page canvas, recessed inputs, code blocks |
| `--surface-1` | `--panel` | `#151922` | Cards, sticky header, modals, dialogs, floating bars |
| `--surface-2` | `--panel2` | `#1d222e` | Nested fields, table headers, secondary buttons, chips |

### Accents & Functional Status
| Token | Role | Usage |
|---|---|---|
| `--accent` / `--accent-hi` | Warm Gold (`#d8a956` / `#e7bc6d`) | Sole interactive accent (primary CTA, active tabs, focus rings) |
| `--ok` / `--ok-hi` | Functional Green (`#3fb950` / `#56d364`) | Buffs, online status, saved/success indicators |
| `--danger` / `--danger-hi` | Functional Red (`#e5534b` / `#ff7b72`) | Nerfs, destructive actions, validation errors |
| `--info` (`--accent2`) | Neutral Blue (`#6aa9f8`) | Informational chips, neutral diffs |

### PoE Domain Colors (Strictly for items, gems, sockets, monsters)
- `--poe-normal`, `--poe-magic`, `--poe-rare`, `--poe-unique`, `--poe-gem`, `--poe-currency`
- `--str`, `--dex`, `--int`, `--white`

### Concentric Radii (`outer − padding = inner`)
- `--r-lg` (`12px`, `--radius-card`): Cards, modals, dialogs, floating docks
- `--r-md` (`8px`, `--radius-ctrl`): Nested fields, standard buttons/inputs (`34px`), subtab tracks
- `--r-sm` (`5px`): Compact buttons (`.btn-sm`), `.input-sm`, `.subtab`, badges
- `--r-pill` (`999px`): Filter pills, counters, status dots

### Depth & Shadows
- `--highlight-top`: `inset 0 1px 0 rgba(255, 255, 255, 0.05)`
- `--shadow-card`: Multi-layer subtle elevation + `--highlight-top`
- `--shadow-pop`: Popovers, toasts, autocomplete dropdowns
- `--shadow-modal`: Modals and top-layer dialogs

---

## 2. Core Primitives & Utilities

- **Buttons (3 Tiers):** `.btn.primary` (gold CTA), `.btn` (secondary `--surface-2`), `.btn.ghost` (transparent), plus `.danger` and `.btn-sm` / `.btn.sm` (`28px`).
- **KPI Tiles:** `.kpi-tile` (`.kpi-lbl`, `.kpi-val`) with `font-variant-numeric: tabular-nums`.
- **Headings:** `text-wrap: balance` applied to section, card, and modal headings.
- **Zero CLS:** `.bs-ico` (`28×28`, `.sm` `22×22`, `.lg` `40×40`, `.xl` `64×64`), `.pn-icon`, `.cs-curr-frame`, `.pd-slot` reserve fixed `aspect-ratio: 1 / 1` and explicit `width`/`height` on `<img>`.
- **Layout Utilities:** `.u-row`, `.u-between`, `.u-col`, `.u-wrap`, `.u-gap-4/6/10/12`, `.u-flex-1`, `.u-muted`, `.u-xs`, `.u-sm`, `.u-right`, `.u-nowrap`, `.u-mt-4/8/12`, `.u-mb-6/8/12`.

---

## 3. Shared Polish APIs (`Web/js/ui-polish.js`)

- `bsToast(msg, tone?)`: Bottom-right stacked toast (`ok` / `err` / `warn` / `info`).
- `bsConfirm(message, opts?)`: Async dark `<dialog>` confirmation modal (`Esc` / `Enter` / backdrop).
- `bsView(key, renew = false)` returns the visible tab's AbortSignal. Switch tabs synchronously and use the signal for reads, timers and observers. Keep writes independent of tab changes.
- `bsDelayedSkeleton(host, kind, delayMs = 120)`: Delayed pulsing skeleton (`ladder`, `mtx`, `character`, `builder`) that never flashes on fast local responses.
- **Forgiving Inputs:** Automatic comma-to-dot decimal conversion and non-destructive `blur` validation.
- **7075 Admin QoL:** Floating `#bsUnsavedBar` (`studioNav.discard` / `studioNav.save`) and `#densitySwitch` (`localStorage.bs_density`).

---

## 4. Strict Rules (Enforced by `Tools/verify-web.js`)

1. **No native dialogs:** Never call `alert(...)` or `confirm(...)` in `Web/js/*.js`. Always use `await bsConfirm(...)` or `bsToast(...)`.
2. **No serif fonts:** Never use `Georgia`, `Times New Roman`, or `serif` in `Web/*.css` (use `var(--font-sans)` or `var(--font-mono)`).
3. **Tokens only:** New surfaces, borders, radii, and shadows must reference `:root` tokens.
4. **100% Offline & Tab Counts:** Zero external URLs/CDNs; keep exactly **15** tabs on `7075` and **6** tabs on `7076` (`GET`-only).
