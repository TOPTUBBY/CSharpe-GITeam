# Dev.9 Opening Animation Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Use the supplied one-shot three-second GIF for Windows installer and packaged application startup in GITeam 1.0.0-dev.9.

**Architecture:** Move the exact GIF into the application's common static resources so build output and Windows packaging share one asset. Add a small main-process splash controller whose completion promise gates the existing `AppWindow.show()` call without delaying renderer loading.

**Tech Stack:** Electron BrowserWindow, TypeScript, Node test runner, electron-winstaller/Squirrel.Windows, GIF89a metadata parsing

**Spec:** `docs/superpowers/specs/2026-12-03-dev9-opening-animation-design.md`

## Global Constraints

- Preserve the exact 512×512, 150-frame source GIF bytes.
- Playback duration is 3,000 ms and the GIF must contain no loop extension.
- Splash failures release the main window rather than blocking startup.
- Splash is limited to packaged Windows first-instance startup.
- Version is `1.0.0-dev.9`.

## Review Focus

- A GIF with a loop extension must fail asset validation.
- A changed frame count or total delay must fail asset validation.
- Splash load failure or manual close must release the startup gate.
- Main renderer readiness before animation completion must not reveal early.
- Squirrel maintenance launches and development builds must not create the application splash.

---

### Task 1: Validate and package the one-shot animation

**Files:**
- Move: `src/opening/GITeam_Opening_3s_50fps.gif` to `app/static/common/giteam-opening.gif`
- Modify: `script/windows-installer-splash-test.ts`
- Modify: `script/package.ts`
- Modify: `.github/workflows/giteam-windows.yml`

**Interfaces:**
- Produces: exact GIF in application static output and installer `loadingGif`

- [ ] Extend the asset test to require 512×512, 150 frames, 3,000 ms, visible pixels, and no loop extension.
- [ ] Run the test against the dev.8 splash and verify the expected metadata failure.
- [ ] Move the supplied GIF into common static resources without transforming its bytes.
- [ ] Point electron-winstaller at the shared animation and run the asset test green.

### Task 2: Gate packaged Windows startup on one playback

**Files:**
- Create: `app/static/common/startup-splash.html`
- Create: `app/src/main-process/startup-splash.ts`
- Create: `app/test/unit/main-process/startup-splash-test.ts`
- Modify: `app/src/main-process/main.ts`

**Interfaces:**
- Produces: `createStartupSplash(): StartupSplash` with `finished: Promise<void>` and `close(): void`
- Consumes: existing `AppWindow.onDidLoad()` lifecycle

- [ ] Write failing tests for completion after 3,000 ms, load failure, early close, and idempotent cleanup.
- [ ] Implement the isolated BrowserWindow controller with locked-down web preferences and a safety timeout.
- [ ] Gate `window.show()` on `finished` only in packaged Windows non-Squirrel startup.
- [ ] Run the controller and relevant main-process tests green.

### Task 3: Version and release verification

**Files:**
- Modify: `app/package.json`
- Modify: `app/package-lock.json`

**Interfaces:**
- Produces: dev.9 package metadata and Windows artifact names

- [ ] Update version to `1.0.0-dev.9`.
- [ ] Run targeted tests, TypeScript, ESLint, formatting, production build, and artifact checks.
- [ ] Review the full diff and secret scan, then commit a coherent dev.9 change.
- [ ] Request explicit approval before pushing to `origin/develop/electron-v1.0.0`.
