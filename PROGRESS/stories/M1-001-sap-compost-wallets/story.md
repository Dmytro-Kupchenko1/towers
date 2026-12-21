---
story-key: M1-001-sap-compost-wallets
state: done
depends-on: [M0-002-flow-field-enemy-march]
branch: sdlc/M1-001-sap-compost-wallets
pr: https://github.com/Dmytro-Kupchenko1/towers/pull/6
---

# User Story: Sap/Compost wallets + trickle — the economy exists

## Story

As a developer, I want SapWallet/CompostWallet/FertilityMeter wired into the run with the
§7.1 numbers loaded from `data/fertility.json`, so planting and feeding have real costs
and income and the economy is testable.

## Context

- ARCHITECTURE §3.6 (economy), §3.14 (determinism). GDD §7, §7.1 (trickle 1 Sap/8s combat-only,
  ~7–11 Sap/wave; wave rewards; Leech conversion capped 8 Sap/wave/hybrid — cap enforced later).
- Current state: `RunState.Sap/Compost/Fertility` exist as raw fields; no trickle, no rewards.

## Acceptance criteria (draft — refined in step 1)

- [ ] `SapWallet`/`CompostWallet`/`FertilityMeter` in `Bloomfall.Sim/Economy/`, owned by `RunState`.
- [ ] Sap trickle 1/8s **during combat only**; frozen during tending (zero tick advancement).
- [ ] Wave reward hook (+30 at wave 1; full table lands in M3-002).
- [ ] All constants read from `data/fertility.json` (`sap_trickle_seconds` etc.) — none hardcoded.
- [ ] Soft constants: Fertility clamped 0–100%.
- [ ] Tests: trickle yields 7–11 Sap over a 60–90s combat window; no trickle while frozen;
  reward grant; wallet floor at 0.

## Constraints / notes

- Spending Sap never touches Sap Level (§7 naming rule) — keep the pools distinct.