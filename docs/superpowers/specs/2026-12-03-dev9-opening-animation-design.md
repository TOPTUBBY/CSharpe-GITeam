# Dev.9 Opening Animation Design

## Intent

Use the supplied three-second GITeam car animation as the opening artwork for Windows Setup EXE/MSI and for the packaged GITeam application. It must play exactly once and must never leave startup blocked if the splash cannot load.

## Goals

- Preserve the supplied 512×512, 150-frame, 50 fps GIF without re-rendering it.
- Replace the Windows installer loading artwork with this animation.
- Show a frameless application splash on packaged Windows launches.
- Reveal the main window only after both the renderer is ready and the single animation pass has completed.
- Fail open: missing or failed splash content must never prevent the main window from appearing.
- Release as `1.0.0-dev.9`.

## Non-goals

- Do not show the splash in development builds, on Squirrel maintenance events, or when activating an already-running instance.
- Do not redesign the main application window or change installer technology.
- Do not modify, regenerate, resize, or add artificial transparency to the supplied animation.

## Constraints

- The GIF contains 150 frames with 2-centisecond delays: exactly 3,000 ms.
- The GIF has no application loop extension; adding one would cause unwanted repetition.
- Squirrel/electron-winstaller consumes a GIF through `loadingGif`.
- The application splash uses a locked-down local renderer with no Node integration.

## Approaches

1. **Shared GIF plus a dedicated Electron splash window (selected).** Place the source GIF in the packaged static assets, point the installer to the same file, and coordinate a frameless splash with main-renderer readiness. This preserves the exact animation and gives deterministic fail-open behavior.
2. Put the animation inside the main React renderer. Rejected because the main renderer is not visible until it finishes loading, which defeats the purpose of an opening splash.
3. Extract all 150 frames and animate them in code. Rejected because it enlarges and complicates the build while risking timing and visual changes.

## Behavior

At a production-compiled, packaged Windows startup, a 512×512 frameless splash loads local HTML containing the supplied GIF. The controller verifies that the image decoded before showing it, then begins the playback timer. The main application loads in parallel but remains hidden until the three-second pass finishes. The splash closes itself after that single pass even if the main renderer is still loading, preventing an always-on-top splash from hiding startup diagnostics. If the renderer finishes first, it waits for playback. A load failure, invalid image, early window close, or safety timeout releases the gate and closes the splash.
