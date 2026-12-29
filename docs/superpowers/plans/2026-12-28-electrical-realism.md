# Electrical Realism Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans.

**Goal:** True-to-hardware numbers for the power system: hybrid inverter with MPPT, real losses and idle draw, 51.2 V battery bank, split-phase 120/240 V, breaker amp ratings with tripping lighting circuits, feeder voltage drop, and monitoring.

**Spec:** `docs/superpowers/specs/2026-12-28-electrical-realism-design.md`

## Global Constraints
- ArrayEfficiency 0.85, MpptEfficiency 0.98, PvInputWatts 8000, InverterEfficiency 0.94, InverterIdleWatts 50, ChargerEfficiency 0.92.
- BusVoltsNominal 51.2, ModuleAh 100; volts curve (0, 48.0), (0.1, 50.4), (0.2, 51.2), (0.5, 52.0), (0.9, 53.2), (1, 54.4).
- BranchAmps 15 (trip > 1800 W, warn > 1440 W); FeederAmps 60; 6 AWG Cu 0.491 ohm/kft; drop warning above 3%.

## Review Focus
1. An old save loads with no per-building load lists (null) without errors.
2. A tripped circuit darkens only its own lights (both switches of a 3-way pair) and resets at that building's panel.
3. The generator hour keeps the old 3,500 W case, and the gallons stay right.
4. Solar is clipped at the MPPT's input, not per rack.
5. The voltage drop is 0 with no load and no run.

### Task 1: Rules
`PowerRules` (efficiencies, SolarWh, ClipToMppt, Hour with idle and inverter losses, PowerHour.dcWh), new `CircuitRules` (volts curve, Ah, DC amps, breakers, drop), `LightWiring` (tripped circuits: CircuitWatts, TripOverloaded, ResetBreakers, Live checks the trip). Tests: update PowerE1Tests; new CircuitRulesTests; LightWiringTests trip cases.

### Task 2: PowerManager
`AddLoadWh(wh, buildingId)`; per-building loads last hour (PowerState.lastLoads, pendingLoads); trip check each hour; SolarWhNow clipped; `BuildingWatts`, `DropPercent`, `ResetBreakers`. Callers pass their building.

### Task 3: Monitoring
Shed Summary rows; the building panel prompt's second line; E on a panel resets a tripped breaker first.

### Task 4: Know-how, item description, full suite, review.
