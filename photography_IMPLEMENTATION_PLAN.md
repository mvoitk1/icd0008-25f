# Photography Studio Booking – Implementation Plan

## Purpose
This document defines the full implementation plan and constraints for a C# exam project.
Every code generation task MUST follow this document.

## Global Constraints
- Plain C# only
- No ASP.NET, no EF Core, no external frameworks
- No async/await
- No dependency injection frameworks
- No reflection
- Use in-memory collections (List<T>)
- Use decimal for money
- Use DateTime for time
- Explicit, readable code preferred over abstraction
- No invented requirements
- Business logic lives in services, not entities
- Entities contain properties only

## Domain Entities
- Client
- Booking
- StudioSpace
- Equipment
- Assistant
- ShootType
- BookingAssistant
- BookingEquipment

## Business Rules
- Full day = 8 hours → 10% discount
- Gold clients → 15% discount
- Premium hours: 08:00–10:00 in daylight studio → +€20/hour
- Studio assistants cost €25/hour
- Equipment can be rented per booking
- Equipment usage count increases after each booking
- Equipment requiring training cannot be rented to first-time clients without €30 orientation
- Equipment exceeding usage threshold must be flagged for restoration
- Client tiers:
    - Bronze < €500
    - Silver €500–2000
    - Gold > €2000

## Services To Implement
1. AvailabilityService
2. AssistantMatchingService
3. EquipmentService
4. PricingService
5. BookingService

## Implementation Order
1. Domain models
2. Enums & constants
3. Repositories
4. Services
5. Booking orchestration
6. Demo usage
