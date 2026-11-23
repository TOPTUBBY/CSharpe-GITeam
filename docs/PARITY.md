# Feature inventory — 1.0.0-dev.1

This inventory records the current implementation honestly. The approved design remains the v1.0.0 goal. This is **not a claim of complete GitHub Desktop parity**. A specific GitHub Desktop release still needs to be pinned and audited before the final claim.

| Area | Implemented in this development build | Remaining for final acceptance |
|---|---|---|
| Repository | Add/create/clone, Gitea list, private publish with local commit/branch/origin preflight, saved recent repositories, remove saved entries without deleting files, locate moved repository folders | Server-side capability checks and guided recovery if creating origin fails after remote creation |
| Changes | Status/watch, select files, stage/unstage, selected commit preserving unrelated staged snapshots | Complete rename/discard recovery UX; engineering preflight |
| Partial commit | Hunk and changed-line selection with an editable patch preview, per-file staged-state guard | Visual line selection directly in the main diff and full edge-case acceptance |
| Diff | Unified, basic aligned split preview, image pair, size limit, external editor, whitespace toggle and expanded context | Whole-file expansion, whitespace warning, full rendering parity |
| History | Search/load more up to 2,000, details, two-commit comparison, and Git graph with branch/remote labels and merge-parent lanes; dense graphs compact lanes to keep subjects readable | Squash/reorder, co-authors, graph filtering/focus and richer history management |
| Branch/merge | Create/switch/rename/delete, merge/rebase and continue/abort actions; side-by-side ours/theirs/working preview, explicit resolution with recovery copies, and contextual Continue/Abort | Conflict hunk editing, binary/submodule resolution in the app, and actual IT PC visual acceptance |
| Stash/tags | Save/apply/pop/drop/list, inspect tracked changes in a stash patch, restore staged state with apply --index; create/delete/list/push tags and delete a named remote tag with confirmation | Dedicated stash browser, explicit inspection of untracked stash contents and remote tag browsing |
| Synchronize | Fetch/prune, ff-only pull, push/publish branch and ahead/behind; long Clone/Fetch/Pull/Push operations allow up to 30 minutes, Clone shows transfer progress, and timeout is distinct from cancellation. User reports successful LAN Pull/Push, network-loss errors and successful cloning of the large public `morluto/rea` repository | Verify recovery/retry after reconnecting, rejected pushes, and transport under all target IT policies |
| Gitea | Account/password/token/OTP API flow; DPAPI optional remembered token; list/create/checkout PR, inspect PR files/reviews/commit checks and submit a review; draft release/list/open, list/upload assets and publish draft | Live Gitea 1.27.3 acceptance; complete PR diff/hunk review, release editing and native revoke/capability handling |
| LFS/submodules | Explicit local LFS initialization/status, show/track patterns in .gitattributes; submodule update action | Object failure diagnostics, migration of existing large blobs and complete submodule UX |
| Engineering | Ignore profile preview, baseline metadata | Metadata editor/release-baseline workflows/preflight expansion |
| Appearance | Delta palette, Light/Dark/System, designer-owned forms, per-control theme opt-out, responsive repository selector, and live recoloring of open history/split diffs | Actual VS Designer save/reopen round-trip; DPI/high-contrast/keyboard visual acceptance |
| Updates | Signed feed verification, optional startup notification, snooze/skip, package integrity and caught-error rollback primitives | Automatic replacement gated until interruption recovery/helper verification/compatibility checks are accepted; actual LAN update rollout |

GitHub-only account/Copilot services are outside the approved Gitea-equivalent provider scope. No paid/AI service is enabled automatically.
