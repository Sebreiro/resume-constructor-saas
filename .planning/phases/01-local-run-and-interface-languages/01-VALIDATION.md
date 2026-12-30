---
phase: "1"
slug: "local-run-and-interface-languages"
# status lifecycle: draft (seeded by plan-phase) → validated (set by validate-phase §6)
# audit-milestone §5.5 distinguishes NOT-VALIDATED (draft) from PARTIAL (validated + nyquist_compliant: false) (#2117)
status: draft
nyquist_compliant: false
wave_0_complete: false
created: "2026-12-30"
---

# Phase 1 — Validation Strategy

> Per-phase validation contract for feedback sampling during execution. The source is the section
> "Validation Architecture" of `01-RESEARCH.md`; the per-task map is filled from the plans.

---

## Test Infrastructure

| Property | Value |
|----------|-------|
| **Framework** | Backend: xUnit v3 on Microsoft.Testing.Platform, with Shouldly. Frontend: Vitest (projects `tooling` and `component`) and Playwright (three engines) |
| **Config file** | `global.json`, `src/backend/resume-constructor-core/Directory.Packages.props`, `src/frontend/user-app/vitest.config.ts`, `src/frontend/user-app/playwright.config.ts` |
| **Quick run command** | Backend: `dotnet test --project src/backend/resume-constructor-core/<TestProject> -c Release --filter-class "*<Class>"`. Frontend, from `src/frontend/user-app`: `corepack pnpm exec vitest run --project <tooling or component> <path>` |
| **Full suite command** | `dotnet test --solution src/backend/resume-constructor-core/ResumeConstructor.Core.slnx -c Release --no-build`, then from `src/frontend/user-app`: `corepack pnpm check` and `corepack pnpm run test:e2e` |
| **Estimated runtime** | Quick: under 60 seconds. Full: several minutes |

---

## Sampling Rate

- **After every task commit:** the narrowest command of the changed area, from the table "Narrowest command per area" of `01-RESEARCH.md`.
- **After every plan wave:** the test class or folder of every area the wave touched. Never the full suite.
- **Once, at the end of the phase:** the full suite, in the order of "Phase gate" in `01-RESEARCH.md`. After a fix, only the tests that failed run again.
- **Max feedback latency:** 120 seconds for a quick run.

---

## Per-Task Verification Map

| Task ID | Plan | Wave | Requirement | Threat Ref | Secure Behavior | Test Type | Automated Command | File Exists | Status |
|---------|------|------|-------------|------------|-----------------|-----------|-------------------|-------------|--------|
| (filled from the plans) | | | I18N-01 | | | | | | ⬜ pending |

*Status: ⬜ pending · ✅ green · ❌ red · ⚠️ flaky*

---

## Wave 0 Requirements

- [ ] Chromium for Playwright on the developer machine, before any component or e2e task
- [ ] `ResumeApiFactory` with one SQLite file per host, before any test that starts a host with the DAL
- [ ] The backend test classes for the status route, the database start failure, the contract copy and the EF Core reference rule
- [ ] `src/shared/i18n/**` tests and a render helper with the translation provider
- [ ] `tooling/eslint-rules/<rule>.test.ts`, `tooling/check-translations.test.ts`, their proof entries and samples
- [ ] The e2e file that replaces `e2e/app.spec.ts`

No test framework is installed: xUnit, Vitest and Playwright are already there.

---

## Manual-Only Verifications

| Behavior | Requirement | Why Manual | Test Instructions |
|----------|-------------|------------|-------------------|
| The documented start works on a fresh checkout | Success criterion 1 | It is the README as a person reads it | Follow the steps of the root `README.md`: start the backend, start the web app, open the one local address, see "ready" |

---

## Validation Sign-Off

- [ ] All tasks have `<automated>` verify or Wave 0 dependencies
- [ ] Sampling continuity: no 3 consecutive tasks without automated verify
- [ ] Wave 0 covers all MISSING references
- [ ] No watch-mode flags
- [ ] Feedback latency < 120s
- [ ] `nyquist_compliant: true` set in frontmatter

**Approval:** pending
