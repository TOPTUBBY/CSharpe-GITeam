# Dev.8 Installer Branding and Line Endings Spacing Design

## Intent

Ship GITeam 1.0.0-dev.8 with the supplied GITeam wordmark on the Windows installer splash screen, using real transparency instead of a white background, and give the repository Git-config “Line endings” controls clearer vertical separation from the author fields.

## Goals

- Use a transparent 400×400 installer splash asset for both EXE and MSI packaging.
- Preserve the established GITeam icon, product name, and Gitea Manager subtitle in the new wordmark.
- Verify the splash asset has transparency and is not flattened onto white.
- Add standard design-token spacing above the Line endings group without altering Git behavior.
- Release the result as `1.0.0-dev.8` on `develop/electron-v1.0.0`.

## Non-goals

- No changes to application icons, Gitea authentication, or line-ending semantics.
- No installer framework replacement or redesign of the full repository settings dialog.

## Constraints

- Squirrel/electron-winstaller consumes a GIF through `loadingGif`; the transparent artwork therefore remains a GIF at the existing path.
- The splash must remain 400×400 so installer layout does not change.
- UI spacing uses existing SCSS spacing variables.

## Approaches

1. **Replace the existing splash GIF and test its decoded metadata (selected).** Keeps the packaging interface stable and protects transparency/dimensions in CI.
2. Change packaging to consume PNG. Rejected because `electron-winstaller` exposes `loadingGif` and compatibility is less certain.
3. Patch the generated installers after packaging. Rejected because it duplicates packaging logic and is harder to verify.

## Design

The artwork is prepared as a palette GIF with a transparent background and replaces `app/static/logos/win32-installer-splash.gif`, already shared by EXE and MSI generation. A small Node test decodes the real GIF and asserts its dimensions, transparent corner pixels, and visible artwork. The Git-config component receives a semantic wrapper class around the Line endings controls; repository-settings SCSS applies one standard spacing unit above it. Component behavior and form values remain unchanged.
