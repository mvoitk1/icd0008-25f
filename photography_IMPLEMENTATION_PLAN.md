# Photography Booking App – Implementation Plan (ASP.NET Core Razor Pages)

## Purpose

This document describes the implementation approach for a photography booking application that includes both backend domain logic and a working web UI built with ASP.NET Core Razor Pages. The UI is intentionally minimal and exists to demonstrate the architecture: Razor Pages PageModels interact with domain/application services to create and view bookings, surface validation feedback, and display availability/pricing outcomes without embedding business rules in the UI layer.

## 1) Global coding constraints

### 1.1 Architectural constraints
- Target platform: ASP.NET Core Razor Pages with Identity and EF Core.
- Use a layered, testable structure with clean separation of concerns:
  - UI layer: Razor Pages and PageModels (request handling, view orchestration, validation feedback).
  - Application layer: domain services (business rules and orchestration).
  - Persistence layer: EF Core DbContext and repositories (or DbContext directly when appropriate).
  - Domain layer: entity models and value types (domain state and invariants).
- Separation rules:
  - UI must not contain business logic (no pricing/availability/booking lifecycle rules in PageModels or views).
  - Business rules belong in domain/application services; data access belongs in repositories/DbContext.
- Prefer explicit, readable implementations over clever abstractions.
- Avoid adding requirements not stated in the task statement; document any assumptions in this plan before implementing.

### 1.2 Coding constraints and conventions
- Language: C# (modern .NET version as configured by the solution).
- Dependency injection: use the built-in ASP.NET Core DI container only.
- Asynchrony:
  - All UI-triggered data operations (PageModel handlers) must be async/await (including EF Core and Identity calls).
  - Domain services may remain synchronous for scope; synchronous domain service calls are allowed from async UI methods.
- Validation strategy:
  - UI-level validation: DataAnnotations for basic field validation and UX feedback.
  - Domain/service-level validation: enforce business rules and invariants; never rely solely on UI validation.
- Error handling:
  - Use model state errors for expected validation failures.
  - Use typed exceptions only for unexpected situations; log and return safe error pages/messages.
- Security:
  - Require authentication for all data-changing operations.
  - Use authorization policies/roles where business rules require separation of concerns.
  - Never trust client input; treat IDs and posted values as untrusted.
- Data access:
  - Use EF Core tracking intentionally; prefer no-tracking for read-only queries.
  - Use transactions for multi-entity workflows that must be atomic.
  - Use concurrency tokens (for example row version) for entities that may be edited concurrently.
- Auditing:
  - Track CreatedAt, UpdatedAt, CreatedByUserId, UpdatedByUserId for user-owned or business-critical records.
  - Prefer server-side timestamps and user IDs from the authenticated principal.
- Naming and organization:
  - Group features by domain area (for example Bookings, Photos, Clients) while aligning with Razor Pages folder conventions.
  - Keep DTO/view models separate from EF entities when UI requirements diverge.

### 1.3 Non-functional constraints
- Performance:
  - Avoid N+1 queries; prefer include/projection for list views.
  - Paginate list pages and avoid loading large blobs eagerly.
- Maintainability:
  - Document each business rule where implemented and reference the relevant section in this plan.
  - Use small, composable services with clear boundaries.

---

## 2) Domain entities

The following entities are expressed in business terms. Names may be adjusted to match existing solution conventions, but intent should remain.

### 2.1 Identity-related entities
- ApplicationUser (Identity user)
  - Purpose: authentication and linking ownership/auditing.
  - Key relationships: can own or manage domain data depending on authorization model.

### 2.2 Core booking and customer entities
- Client
  - Purpose: represents a customer (may be linked to a user account or managed separately).
  - Typical fields: name, contact info, notes, tier/status, lifetime spend, flags (for example isActive).
- Booking
  - Purpose: reservation for a photoshoot session.
  - Typical fields: start/end time, status, pricing summary, client reference, notes.
  - Relationships: belongs to a Client; may include optional add-ons such as equipment, assistants, locations.
- ShootType (or SessionType)
  - Purpose: categorizes bookings and drives pricing/duration rules.
  - Typical fields: name, base rate, default duration, constraints.

### 2.3 Resource entities
- StudioSpace (or Location/Room)
  - Purpose: where a booking occurs; impacts availability and pricing modifiers.
  - Typical fields: name, capacity, attributes (for example daylight), hourly rate.
- Equipment
  - Purpose: rentable items that can be attached to a booking.
  - Typical fields: name, hourly/day rate, requiresTraining flag, usage counters, maintenance thresholds.
- Assistant
  - Purpose: staff resource that can be assigned to bookings.
  - Typical fields: name, hourly cost, skills, availability.

### 2.4 Join/association entities (many-to-many)
Use explicit join entities to support additional metadata.
- BookingEquipment
  - Purpose: associates equipment with a booking and captures quantities, rates, or notes.
- BookingAssistant
  - Purpose: associates assistants with a booking and captures hours, role, or rate overrides.

### 2.5 Supporting entities (optional, as tasks require)
- Payment (or Invoice)
  - Purpose: capture payment attempts/receipts and accounting status.
- MaintenanceRecord
  - Purpose: track equipment maintenance and restoration events.
- AvailabilityBlock
  - Purpose: model closures/blackout times for studio spaces, equipment, or assistants.

---

## 3) Business rules

These rules define system behavior. If a future task introduces additional rules, append them here first, then implement.

### 3.1 Booking lifecycle rules
- Booking statuses should be explicit and finite (for example Draft, Confirmed, Cancelled, Completed).
- Only certain transitions are allowed; invalid transitions must be rejected with user-friendly errors.
- Cancellation policy (fees, cutoff times) must be implemented only when explicitly specified.

### 3.2 Availability and scheduling rules
- A booking must not overlap in time with another booking for the same StudioSpace.
- If equipment and assistants are assigned, they must also be available for the booking time window.
- If tasks require time granularity rules (for example 15-minute steps), enforce them consistently in validation and UI.

### 3.3 Pricing rules (general pattern)
- Pricing must be deterministic from:
  - Booking time window (duration, time-of-day modifiers)
  - StudioSpace rate and attributes
  - ShootType base pricing
  - Add-ons (equipment, assistants)
  - Client tier discounts or surcharges
- Monetary calculations:
  - Use decimal.
  - Store money values in a consistent currency; avoid floating calculations.
  - Persist both a calculated total and a breakdown (either normalized tables or a serialized structure) if auditability is required by tasks.

### 3.4 Client tier and eligibility rules
- If client tiers exist, define:
  - How tiers are computed (for example lifetime spend thresholds).
  - When tier changes take effect.
  - Whether tier is derived (computed) or stored (materialized) and how it is kept consistent.

### 3.5 Equipment rules
- If equipment can require training:
  - Define eligibility checks and any orientation fees/rules as tasks require.
- If equipment has usage/maintenance thresholds:
  - Increment usage counters on completion of a booking (or other explicit milestone).
  - Flag or block equipment above thresholds depending on the required behavior.

### 3.6 Authorization and ownership rules
- At minimum:
  - Only authenticated users can create/update/delete bookings and related resources.
  - Administrative actions (for example managing equipment catalog) should require an admin role/policy if required by tasks.
- Define whether clients can self-manage their bookings or if this is staff-only; implement only if requested.

### 3.7 Data integrity rules
- Deletion strategy:
  - Prefer soft delete for business entities that must remain auditable.
  - Restrict hard deletes for entities referenced by bookings unless explicitly required.
- Consistency:
  - Enforce foreign keys and required relationships at the database level where possible.
  - Use service-level guards for complex invariants.

---

## UI Layer Responsibilities (Razor Pages used; PageModels call domain services only; no pricing/availability/booking logic in UI; UI handles interaction + validation feedback)

- Razor Pages are the presentation layer for this application.
- PageModels:
  - Accept and bind user input to UI models/view models.
  - Perform request orchestration only (no pricing/availability/booking lifecycle rules).
  - Call domain/application services to execute business operations.
  - Map service outcomes to UI feedback (ModelState errors, success messages, confirmation flows).
- Views:
  - Render data and validation messages.
  - Use semantic HTML and existing styling conventions; no embedded business rules.
- Input validation in UI is for user feedback only; it does not replace domain/service enforcement.

## Validation Strategy (Data Annotations for simple UI model validation; FluentValidation or equivalent for cross-field/complex rules; domain services still enforce core business rules)

- Use DataAnnotations on UI-bound models for simple field-level constraints (required, range, string length, formats).
- Use FluentValidation (or an equivalent approach) for cross-field and complex rules where DataAnnotations are insufficient.
- Regardless of UI validation, domain services remain the source of truth and must enforce core business rules (availability, lifecycle transitions, pricing determinism, authorization checks as applicable).

## Async Strategy (all UI ops async/await; sync domain services invoked from async UI methods; no async logic required inside repositories for scope)

- Razor Pages handlers (OnGet/OnPost/etc.) should be async and use async/await for all data operations.
- Synchronous domain services may be invoked from async PageModel handlers; avoid blocking calls that wrap async APIs.
- For the current scope, repositories are not required to expose async methods beyond what EF Core already provides; keep the async boundary primarily in UI/data access.

## Minimal UI Scope (at least one complete UI flow: Create Booking; optional listing view; UI exists to demonstrate architecture not full completeness)

- Minimum deliverable UI: one complete end-to-end flow to Create Booking via Razor Pages (input, validation feedback, persistence, and confirmation).
- Optional: a simple listing and/or details view for created bookings to demonstrate read paths and formatting.
- The UI scope is intentionally minimal; completeness of all CRUD screens is not required unless explicitly requested.

## UX Considerations (Minimal Implementation) (responsive layout using existing CSS framework; inline validation messages; confirmation dialogs; toast-style feedback via UI messages; basic dark/light mode toggle; keyboard-accessible forms; accessibility via semantic HTML; acknowledge non-applicable UX requirements may not be implemented)

- Responsive layout using the existing CSS framework/assets already present in the solution.
- Inline validation messages using standard Razor Pages validation helpers.
- Confirmation dialogs where destructive or final actions exist (for example cancel/confirm).
- Toast-style feedback via UI messages (TempData or equivalent lightweight approach).
- Basic dark/light mode toggle if feasible within scope and existing styling; otherwise document as non-applicable for the minimal exam scope.
- Keyboard-accessible forms and sensible tab order.
- Accessibility baseline: semantic HTML, labels for inputs, and clear error messaging. If any UX requirement is not applicable or not implemented due to scope, explicitly acknowledge it in the final submission notes.

---

## 4) Services to implement

Services are grouped by responsibility. Implement the ones required by tasks; keep interfaces stable and cohesive.

### 4.1 AvailabilityService
Responsibilities:
- Determine if a StudioSpace is available for a requested time window.
- Validate availability of equipment and assistants for a booking.
- Return conflict details suitable for UI display (what conflicts, when, and why).

Key operations:
- CheckStudioAvailability
- CheckResourcesAvailability (equipment/assistants)
- SuggestAlternativeSlots (optional; only if requested)

### 4.2 PricingService
Responsibilities:
- Calculate booking price deterministically from inputs and business rules.
- Provide a breakdown for transparency and auditing.
- Recalculate price when booking details change (time, resources, client tier).

Key operations:
- CalculateQuote (pre-confirmation)
- FinalizePrice (upon confirmation, if different rules apply)
- ValidatePriceInputs (guard against inconsistent posted values)

### 4.3 BookingService
Responsibilities:
- Orchestrate booking creation and updates:
  - Validate inputs
  - Check availability
  - Compute pricing
  - Persist changes atomically
- Enforce booking lifecycle transitions.

Key operations:
- CreateBooking
- UpdateBooking
- ConfirmBooking
- CancelBooking
- CompleteBooking

### 4.4 EquipmentService
Responsibilities:
- Manage equipment catalog (CRUD) if required.
- Validate equipment constraints (training, maintenance).
- Track usage and maintenance flags.

Key operations:
- AddOrUpdateEquipment
- ValidateEquipmentForBooking
- IncrementUsageOnCompletion
- GetMaintenanceCandidates

### 4.5 AssistantService (or StaffMatchingService)
Responsibilities:
- Manage assistants and their skills (if needed).
- Match assistants to booking requirements.
- Validate assistant availability.

Key operations:
- FindAvailableAssistants
- ValidateAssistantAssignment

### 4.6 ClientService
Responsibilities:
- Manage client records.
- Compute and/or update client tier based on spend.
- Provide client lookup and history summaries for booking workflows.

Key operations:
- CreateOrUpdateClient
- RecalculateTier
- GetClientBookingHistory

### 4.7 ReportingService (optional)
Responsibilities:
- Produce operational reports (utilization, revenue, maintenance), only if requested.

---

## 5) Implementation order

Use this sequence for future tasks to reduce rework and keep migrations stable.

1. Confirm requirements and update this plan
   - Write down newly introduced rules, statuses, and pricing modifiers before coding.
   - Decide which entities are required versus optional.

2. Define domain model and persistence shape
   - Add/adjust entities and relationships in the EF Core model.
   - Decide on soft delete and auditing fields.
   - Add concurrency tokens where needed.

3. Add migrations and update database
   - Create a migration for the entity changes.
   - Validate that Identity schema remains intact and app starts cleanly.

4. Implement services in the application layer
   - Start with AvailabilityService and PricingService (pure logic first).
   - Implement BookingService orchestration and transaction boundaries.
   - Implement EquipmentService, AssistantService, ClientService as needed.

5. Build Razor Pages features incrementally
   - List pages: bookings, clients, equipment (with pagination).
   - Create/edit flows with validation and authorization.
   - Details pages with price breakdown and resource assignments.
   - UI Razor Pages (ensure at least one complete Create Booking flow exists to demonstrate end-to-end architecture).

6. Add authorization policies and secure defaults
   - Require authentication for write operations.
   - Add role/policy checks for catalog administration if required.

7. Add test coverage and verification
   - Validate business rule edge cases (overlaps, boundary times, tier thresholds).
   - Validate pricing determinism and rounding.
   - Validate concurrency scenarios for booking edits.
   - Validation (confirm UI model validation and service-level enforcement behave consistently).

8. UX hardening and operational readiness
   - Provide actionable error messages and conflict displays.
   - Add basic logging around booking workflows.
   - Validate performance of list pages and common queries.
   - UX feedback elements (inline validation messages, confirmation flows, and lightweight success/error notifications).
