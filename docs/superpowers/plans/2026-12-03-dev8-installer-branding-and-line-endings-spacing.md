# Dev.8 Installer Branding and Line Endings Spacing Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Release GITeam 1.0.0-dev.8 with a transparent GITeam wordmark installer splash and improved Line endings spacing.

**Architecture:** Keep the existing electron-winstaller `loadingGif` boundary and replace its asset in place. Add an artifact-level GIF validation test, then apply a scoped repository-settings class using the existing SCSS token system.

**Tech Stack:** TypeScript, React, SCSS, Node test runner, ImageMagick asset preparation, electron-winstaller/Squirrel.Windows

**Spec:** `docs/superpowers/specs/2026-12-03-dev8-installer-branding-and-line-endings-spacing-design.md`

## Global Constraints

- The installer splash remains `app/static/logos/win32-installer-splash.gif` at 400×400.
- Background transparency must be encoded in the GIF rather than simulated with white.
- Git-config behavior and saved values must not change.
- Version is `1.0.0-dev.8`.

## Review Focus

- A GIF flattened on white must fail the artifact validation test.
- A GIF without a Graphics Control Extension must fail safely.
- Changed splash dimensions must fail before packaging.
- Added spacing must remain scoped to repository settings.
- Existing line-ending selection and save behavior must continue passing its integration tests.

---

### Task 1: Transparent Windows installer splash

**Files:**
- Modify: `app/static/logos/win32-installer-splash.gif`
- Create: `script/windows-installer-splash-test.ts`
- Modify: `.github/workflows/giteam-windows.yml`

**Interfaces:**
- Consumes: electron-winstaller `loadingGif` path in `script/package.ts`
- Produces: validated 400×400 transparent GIF used by EXE and MSI packages

- [ ] Write a failing test that reads the real GIF and requires 400×400 geometry plus an enabled transparent color flag.
- [ ] Run the test and confirm the current white-background GIF fails transparency validation.
- [ ] Prepare the supplied GITeam wordmark as a transparent palette GIF at the existing path.
- [ ] Run the test and confirm it passes.
- [ ] Add the new test to the Windows workflow targeted test command.

### Task 2: Line endings spacing

**Files:**
- Modify: `app/src/ui/repository-settings/git-config.tsx`
- Modify: `app/styles/ui/dialogs/_repository-settings.scss`
- Test: `app/test/unit/ui/repository-settings-test.tsx`

**Interfaces:**
- Consumes: existing `Select` and repository settings dialog styles
- Produces: `.line-endings-settings` grouping with token-based top spacing

- [ ] Add a failing component assertion for a distinct Line endings section wrapper.
- [ ] Run it and confirm the wrapper is absent.
- [ ] Wrap the heading, select, and description in `.line-endings-settings`.
- [ ] Add scoped `margin-top: var(--spacing)` styling.
- [ ] Run repository settings tests and confirm behavior remains green.

### Task 3: Version and release verification

**Files:**
- Modify: `app/package.json`
- Modify: `app/package-lock.json`

**Interfaces:**
- Produces: dev.8 package metadata and Windows artifact names

- [ ] Change package version to `1.0.0-dev.8`.
- [ ] Run targeted tests, TypeScript, lint, formatting, production build, and package checks.
- [ ] Inspect the diff and secret scan, then commit the coherent dev.8 change.
- [ ] Request explicit approval before pushing the commit to `origin/develop/electron-v1.0.0`.
