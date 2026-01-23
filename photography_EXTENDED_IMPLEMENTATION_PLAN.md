# Photography Studio Booking Platform — Extended Implementation Plan (Product Architecture)

## 1. Product Vision & Goals

### 1.1 Vision
Build a role-based photography studio booking platform that enables customers to self-serve discovery, quoting, and booking while enabling employees to operate the studio efficiently (manage resources, resolve conflicts, support customers, and ensure equipment readiness). The platform must keep pricing and availability deterministic and consistent by centralizing business rules in domain services.

### 1.2 Primary goals
- **Reliable booking creation**: prevent double-bookings for studio spaces and staff, and prevent invalid reservations.
- **Transparent pricing**: show customers an explainable quote with a breakdown and clear “final price” rules.
- **Role-based experiences**: customers and employees see only what they need, with strict authorization boundaries.
- **Operational readiness**: track equipment usage and maintenance triggers; ensure staff scheduling and matching is respected.
- **Low business logic in UI**: Razor Pages and PageModels orchestrate interaction; business rules live in domain services.

### 1.3 Non-goals (explicitly out of scope unless added later)
- Payment processing integrations (only capture intent or record payments in persistence when implemented).
- Marketing website CMS, complex promotions engine, or multi-location franchise tooling.
- Real-time collaboration between multiple employees (can be added later via optional enhancements).

### 1.4 Single source of truth principle
The system has established domain services that must be treated as authoritative:
- **`AvailabilityService`**: authoritative for time-window availability checks (studio and assistants).
- **`PricingService`**: authoritative for pricing quote computation and breakdown.
- **`BookingService`**: authoritative for booking creation orchestration and lifecycle outcomes (including calling availability and pricing).
- Repositories: authoritative for persistence access patterns and domain storage.

UI must **not infer** or reimplement pricing/availability rules; it must call services and present results.

---

## 2. User Roles & Identity Model

### 2.1 Roles
Define roles as first-class authorization boundaries:
- **Anonymous**: can browse general marketing content (optional), view studio overview, and initiate sign-in/sign-up.
- **Customer**: can create and manage their own bookings, view quotes, and see their booking history.
- **Employee**: can view and manage all bookings, operate calendars, assist customers, assign assistants/equipment, manage availability blocks, and handle operational tasks.
- **Admin** (optional extension of Employee): can manage catalogs (studio spaces, shoot types, equipment, assistants) and system settings.

### 2.2 Identity model
- Authentication via ASP.NET Identity (user accounts).
- Domain “Client” concept:
  - Customers typically map to a domain `Client` record (may be 1:1 with user or linked by `UserId`).
  - Employees may also have user accounts but not necessarily a `Client` record.

### 2.3 Authorization boundaries (explicit)
- **Customer-only**
  - Booking wizard (create booking draft, preview quote, finalize booking).
  - Customer booking list and details (only own bookings).
  - Profile & tier view (read-only tier status).
- **Employee-only**
  - Staff calendar and booking operations (view all, edit status, cancel/complete).
  - Availability management (blocks/closures).
  - Resource management for bookings (assign assistants/equipment).
  - Operations dashboards (maintenance candidates, utilization).
- **Shared (Customer + Employee)**
  - Booking details page (same page shell, but different capabilities).
  - Quote preview component (same breakdown display).
  - Support messaging or notes (if implemented; visibility rules apply).

### 2.4 Policy strategy
- Role-based authorization at the page boundary (Razor Pages).
- Domain enforcement remains mandatory:
  - UI authorization prevents access, but domain services enforce invariants and reject invalid operations.
  - Never trust client input (IDs, posted time ranges, selected resources).

---

## 3. High-Level Architecture

### 3.1 Layered structure
- **UI layer (Razor Pages)**
  - Pages, PageModels, form binding, UX orchestration.
  - Calls domain services and repositories for read models where appropriate.
  - Contains *no business logic* for pricing/availability/lifecycle.
- **Domain/Application services**
  - `AvailabilityService`, `PricingService`, `BookingService` as orchestration and rules engines.
  - Optional supporting service: assistant matching logic (conceptually via `AssistantMatchingService`).
- **Persistence layer**
  - EF Core via `ApplicationDbContext` and repositories.
  - Repositories encapsulate entity access patterns and allow service-layer orchestration.

### 3.2 Key data flows (conceptual)
1. Customer builds a booking in a multi-step wizard backed by UI-only `BookingDraft`.
2. UI calls:
   - `AvailabilityService` for availability checks at relevant steps.
   - `PricingService` for quote preview whenever inputs change.
3. At final step, UI invokes `BookingService.CreateBooking(...)` once, using the aggregated draft data.
4. `BookingService` re-validates:
   - time range validity,
   - entity existence and “active” constraints,
   - availability via `AvailabilityService`,
   - assistant suitability via `AssistantMatchingService`,
   - final price via `PricingService`,
   - then persists atomically via repositories.

### 3.3 Architecture diagram
```mermaid
flowchart TD
  U[User] --> UI[Razor Pages UI]

  UI --> AD[BookingDraft in session scoped state]

  UI --> AV[AvailabilityService]
  UI --> PR[PricingService]

  UI --> BK[BookingService]

  BK --> AV
  BK --> PR
  BK --> AM[AssistantMatchingService]

  BK --> REP[Repositories]
  AV --> REP
  PR --> REP
  AM --> REP

  REP --> DB[(Database)]
```

### 3.4 Boundaries and invariants
- **Invariants belong to services**, not UI.
- **UI must always re-check** at critical transitions:
  - Before advancing steps that depend on availability.
  - At final confirmation (call `BookingService.CreateBooking`).
- **Service methods may throw** for invalid operations; UI converts to user-friendly errors.

---

## 4. Booking Draft & Multi-Step Flow

### 4.1 BookingDraft (UI-only, non-persistent)
Introduce a `BookingDraft` model stored in **session/scoped state**:
- Not persisted to the database.
- Exists only during the wizard flow.
- Contains all user selections required to create a booking.
- Supports partial completion and forward/back navigation.

**Draft fields (conceptual)**
- Customer context: `ClientId` (derived from logged-in user) or selected by employee.
- Core booking:
  - `ShootTypeId`
  - `StudioSpaceId`
  - `StartTime`, `EndTime`
- Add-ons:
  - `SelectedAssistantIds[]`
  - `EquipmentRequests[]` (equipmentId, quantity)
- Notes:
  - `CustomerNotes`
  - `InternalNotes` (employee-only)
- Derived (UI caches only):
  - Last quote breakdown (from `PricingService`)
  - Last availability snapshot (from `AvailabilityService`)

### 4.2 Wizard steps (explicit)
The wizard is a multi-step flow. The steps below are *required* and should map to distinct pages or sub-areas within one page:

1. **Step 1 — Session Basics**
   - Inputs: shoot type, studio space, start/end time.
   - Service calls:
     - `AvailabilityService.IsStudioSpaceAvailable(...)` whenever time/space changes.
     - `PricingService.CalculatePrice(...)` for initial quote preview (without assistants/equipment).
   - Transition rule:
     - Cannot proceed unless time range valid and studio availability check passes.

2. **Step 2 — Assistants**
   - Inputs: assistant selection (optional).
   - Service calls:
     - `AvailabilityService.IsAssistantAvailable(...)` for each selected assistant and the time range.
     - `AssistantMatchingService.GetAvailableAssistantsForShoot(...)` to show eligible assistants.
     - `PricingService.CalculatePrice(...)` with assistants list included to preview updated quote.
   - Transition rule:
     - Cannot proceed if any selected assistant is unavailable or not eligible for the shoot type.

3. **Step 3 — Equipment**
   - Inputs: equipment selection and quantities.
   - Service calls:
     - (If equipment availability constraints exist later) call `AvailabilityService` extension; until then, treat as pricing-only but still validate entity existence.
     - `PricingService.CalculatePrice(...)` with equipment list included to preview updated quote.
   - Transition rule:
     - Quantities must be positive; equipment must exist; any training/orientation implications must be surfaced (see pricing strategy).

4. **Step 4 — Review & Confirm**
   - Read-only summary of the draft: schedule, resources, notes, full price breakdown.
   - Service calls:
     - Re-run `AvailabilityService` checks for studio and assistants to ensure no changes since last step.
     - Re-run `PricingService` to show “latest preview quote”.
   - Transition rule:
     - If preview differs materially from what user last saw, prompt user to accept updated quote (e.g., “Price updated due to discount/surcharge rules and latest selections”).

5. **Step 5 — Finalize Booking**
   - Single submission action.
   - **Only here** the UI calls `BookingService.CreateBooking(...)`.
   - The domain service is responsible for final enforcement and persistence.
   - On success: draft is cleared from session; redirect to confirmation/details page.

### 4.3 When `BookingService.CreateBooking` is invoked
- **Never invoked** during steps 1–4.
- **Invoked once** at step 5.
- Any quote/availability checks prior are informational and gating for UI progression, but not persisted.

### 4.4 Concurrency and “last-minute conflicts”
Even if earlier steps were valid, the final call may fail due to a race (another booking created in the meantime). The UI must handle:
- Conflict error returned/thrown by `BookingService` and display:
  - which resource conflicted (studio or assistant),
  - suggested user action: return to step 1 or 2 to pick another time/resource.

---

## 5. Customer Experience

### 5.1 Customer navigation (role-based)
Customer navigation should prominently include:
- **Book a session** (wizard entry)
- **My bookings**
- **My profile & tier**
- **Support/FAQ** (optional)

### 5.2 Customer pages/areas
- **Home/Studio overview**
  - Studio spaces, shoot types, high-level pricing explanation (not computed).
- **Booking wizard**
  - Multi-step, progressive disclosure.
  - Inline quote preview panel and availability indicators.
- **My bookings list**
  - Filters: upcoming/past, status.
  - List shows date/time, studio space, total price, status.
- **Booking details**
  - Read-only: full schedule, resources, price breakdown, notes.
  - Allowed actions: cancel (if policy exists) and add notes (optional).

### 5.3 Customer trust signals
- Explain pricing adjustments clearly (“discount applied”, “premium hours surcharge”).
- Show availability checks as authoritative (“Availability confirmed by studio schedule”).

---

## 6. Employee Experience

### 6.1 Employee navigation (role-based)
Employee navigation should include:
- **Bookings**
- **Calendar**
- **Availability blocks**
- **Assistants**
- **Equipment**
- **Maintenance**
- **Clients** (if employees manage clients)
- Admin-only: **Catalog management** (shoot types, studio spaces)

### 6.2 Employee pages/areas
- **Bookings list**
  - View all bookings, search by client/date/status.
  - Quick actions: view details, change status, cancel/complete.
- **Calendar view**
  - Studio-space calendar and assistant calendar overlays.
  - Clicking an event opens booking details.
- **Create booking on behalf of customer**
  - Same wizard, but allows selecting a client and adding internal notes.
- **Availability management**
  - Create/edit `AvailabilityBlock` records (studio closure, assistant unavailability).
  - These blocks must be enforced via `AvailabilityService` (see strategy).
- **Maintenance dashboard**
  - Shows equipment approaching thresholds, and maintenance records.

### 6.3 Employee operational principles
- Employees need **conflict visibility**: when availability checks fail, show the conflicting booking window(s) and resource.
- Employees need **auditability**: who created booking, updates, and why (notes).

---

## 7. Pricing Strategy

### 7.1 Pricing as a service-owned contract
Pricing computation must be deterministic and centralized in `PricingService`:
- UI requests pricing quotes for preview.
- Domain uses `PricingService` to compute final price during booking creation.

### 7.2 Preview pricing vs final pricing
- **Preview pricing**
  - Computed repeatedly during wizard steps.
  - Used for transparency and decision-making.
  - Displayed as “Estimated total” with breakdown.
- **Final pricing**
  - Computed in `BookingService.CreateBooking` just before persistence.
  - Must be persisted into the booking (total + optional breakdown).
  - Final price may differ if:
    - availability conflicts force changes,
    - customer tier changed since draft started,
    - underlying studio/equipment rates changed by an admin (optional future scenario).

UI should clearly communicate:
- “Final price confirmed at checkout step.”
- “If your membership tier or rates change, we will show updated totals before you confirm.”

### 7.3 Pricing inputs
Pricing depends on:
- client tier status,
- studio space rate and attributes,
- time range and duration,
- assistant hours,
- equipment rentals and quantities,
- orientation/training requirement signals.

UI must not post a “total”; it posts selections only. Totals are always computed by the service.

### 7.4 Pricing rules (explicit list)
Implement and document the following rules; `PricingService` is the single source of truth.

1. **Hourly base price**
   - Base = `StudioSpace.HourlyRate * durationHours`.
2. **Full-day discount**
   - Applied when `durationHours >= fullDayHoursThreshold`.
   - Discount rate reduces current total (after base, before or after other modifiers per service definition; keep consistent).
3. **Gold tier discount**
   - Applied when client is Gold tier.
4. **Premium time surcharge**
   - Applies for “premium hours” overlap (e.g., morning window in daylight studios).
   - Surcharge = premiumHours * surchargeAmountPerHour.
   - Rule is attribute-driven (e.g., daylight studio).
5. **Assistant fee**
   - Based on assistant hours total times assistant hourly rate.
   - Assistant selection must pass availability + matching rules before pricing is trusted.
6. **Equipment fees**
   - Equipment rental cost per item:
     - Hourly rate for short sessions, day rate for full-day sessions when configured.
     - Multiply by quantity.
   - Rate override can be supported per booking equipment entry (employee-only).
7. **Orientation/training fee**
   - If any selected equipment requires training, apply a one-time orientation fee.

### 7.5 Price breakdown UX
Expose breakdown with categories:
- Base studio
- Discounts: full-day, tier
- Surcharges: premium hours, assistant, equipment rental, orientation fee
- Final total (rounded to currency precision)

---

## 8. Availability Strategy

### 8.1 Availability is never inferred by UI
UI must never implement overlap logic; it must call `AvailabilityService` for authoritative results:
- Studio availability: `IsStudioSpaceAvailable(studioSpaceId, start, end)`
- Assistant availability: `IsAssistantAvailable(assistantId, start, end)`

### 8.2 Availability checks per wizard step
- Step 1: studio availability gating.
- Step 2: assistant availability gating for each selected assistant.
- Step 4: re-check studio + assistants (protect against races).
- Step 5: `BookingService` re-checks (final authority).

### 8.3 Assistant availability and suitability
- Availability: enforced by `AvailabilityService`.
- Suitability: enforced by `AssistantMatchingService` (skills/shoot type fit).
- UI presents assistant list filtered by suitability (and optionally by availability).

### 8.4 Optional enhancements (explicitly optional)
These enhancements improve UX but keep services authoritative:
- **Alternative slot suggestions**
  - Add an `AvailabilityService` method to suggest nearest free windows for a chosen studio space and duration.
- **Availability blocks enforcement**
  - Expand `AvailabilityService` to consider `AvailabilityBlock` records for studio spaces and assistants (e.g., closures, vacations).
- **Capacity constraints**
  - If studio space has capacity constraints, validate in service.
- **Equipment availability**
  - Add equipment availability checks (quantity-based reservations) via `AvailabilityService` extension.

---

## 9. Validation & Error Handling

### 9.1 Multi-layer validation model
1. **UI validation (fast feedback)**
   - DataAnnotations for required fields, ranges, and formats.
   - FluentValidation (or equivalent) for cross-field validation (e.g., end after start, minimum duration, disallow past times).
2. **Domain enforcement (authoritative)**
   - `BookingService` rejects invalid states and missing entities.
   - `AvailabilityService` rejects invalid time ranges.
   - `PricingService` rejects invalid inputs and missing entities.
3. **Persistence constraints**
   - Database constraints for referential integrity and required fields.

### 9.2 Expected vs unexpected failures
- **Expected validation failures**
  - Surface as ModelState errors or step-level messages:
    - “Studio is not available”
    - “Assistant not available”
    - “Invalid quantity”
- **Unexpected failures**
  - Logged with correlation ID.
  - User sees safe generic message and guidance to retry.

### 9.3 Error taxonomy and handling patterns
- **Input errors** (UI)
  - Prevent step advancement.
  - Highlight fields and show summary.
- **Domain rule violations** (service)
  - Map exceptions to user-friendly messages.
  - Provide next action: go back to a specific step.
- **Concurrency conflicts**
  - Treat as domain validation and guide user to re-check availability.
- **Logging**
  - Log at service boundaries:
    - booking create attempts,
    - availability failures,
    - pricing computations when finalizing.

---

## 10. UX & Interaction Design

### 10.1 Navigation and role-based menus
- Shared layout renders navigation items based on role:
  - Customer links vs employee links.
- Employee-only actions inside shared pages must be conditionally available and enforced by authorization.

### 10.2 Wizard interaction principles
- Persistent step indicator (1–5).
- Back/Next actions, with server-side validation at each transition.
- Draft summary sidebar:
  - Current schedule
  - Selected assistants/equipment
  - Quote preview with breakdown
- “Recalculate quote” should be automatic on change; on postback, re-run `PricingService`.

### 10.3 Displaying availability and conflicts
- Availability results shown near date/time selection:
  - “Available” / “Not available”
- Conflict message should be actionable:
  - “This studio space is booked between X and Y”
  - “Assistant A is unavailable; choose another assistant or time”

### 10.4 Accessibility and clarity
- Semantic labels and validation messages.
- Avoid jargon in customer-facing messages; keep employee messages more operational.

---

## 11. Data Persistence & Lifecycle

### 11.1 Persistence model (conceptual)
Persisted entities include:
- Booking (status, time range, total price, notes, timestamps)
- Client (tier status, lifetime spend, active flag)
- StudioSpace (hourly rate, attributes)
- Assistant (skills, active flag)
- Equipment (rates, requires training, usage counters, maintenance thresholds)
- BookingAssistant, BookingEquipment (join records)
- AvailabilityBlock (closures/unavailability)
- MaintenanceRecord (equipment service events)
- Payment (if/when used)

### 11.2 Lifecycle: booking
- Created via `BookingService.CreateBooking` (final step).
- Status transitions (employee-driven or customer-driven per policy):
  - Confirmed → Cancelled
  - Confirmed → Completed
- Completion triggers operational updates (see equipment usage).

### 11.3 Lifecycle: client tiers
- Tier is updated by the domain when bookings are created and spend is accumulated.
- Tier changes should be:
  - deterministic based on thresholds,
  - applied consistently in service logic,
  - reflected in pricing on the next quote/finalization.

### 11.4 Lifecycle: equipment usage tracking
- Usage counters should be incremented at a clear milestone:
  - Recommended: increment on booking completion (not on creation) to avoid inflating usage for cancellations.
- For each completed booking:
  - increment equipment usage count by quantity * duration (or by a defined usage unit).
- Store usage in Equipment and/or a usage log table (optional enhancement).

### 11.5 Lifecycle: maintenance thresholds
- Equipment has maintenance thresholds (e.g., usage count limit).
- When threshold is reached:
  - Flag as “maintenance required”.
  - Optional: prevent future bookings with that equipment until a `MaintenanceRecord` is logged.
- Maintenance record creation resets or adjusts counters depending on policy.

### 11.6 BookingDraft lifecycle
- Exists only in session/scoped state.
- Created at wizard entry.
- Updated on each step postback.
- Cleared on:
  - successful booking creation,
  - explicit cancel draft action,
  - session expiration (must handle gracefully by restarting wizard).

---

## 12. Implementation Phases

### Phase 1 — Foundation and role-based navigation
- Define roles and authorization policies.
- Implement role-based navigation layout and protected page routing.
- Establish shared UI components for quote breakdown and availability messaging.

### Phase 2 — BookingDraft wizard (customer-first)
- Implement the 5-step wizard with session/scoped `BookingDraft`.
- Implement step gating using `AvailabilityService` and UI validation.
- Implement quote preview via `PricingService` at steps 1–4.
- Finalize booking only at step 5 via `BookingService.CreateBooking`.

### Phase 3 — Employee operations tooling
- Employee booking list, details, calendar views.
- Employee flow to create bookings on behalf of customers (same wizard with extra fields).
- Availability block management UI; ensure services enforce blocks once supported.

### Phase 4 — Operational lifecycle and maintenance
- Equipment usage tracking on booking completion.
- Maintenance dashboard: threshold candidates, maintenance record creation.
- Refine assistant matching UX for employees and conflict resolution tooling.

### Phase 5 — Hardening, observability, and UX polish
- Improve error taxonomy and user messages.
- Add structured logging and correlation IDs for booking workflows.
- Optimize list pages and reduce N+1 queries in read models.
- Add optional enhancements (alternative slot suggestions, equipment availability quantities) as prioritized.