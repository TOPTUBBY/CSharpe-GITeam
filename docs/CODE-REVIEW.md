# Development review record

Independent read-only review: baseline 7d515aa2a07cf2be1413f6b3a2b12e8e1faeb059 to d7f9cc784b42f9c93e75f3af304ed0f24ef2c1bb.

The reviewer considered the foundation substantial and identified Important issues before preview distribution. Corrections are covered by focused regressions and the subsequent full suite:

| Finding | Resolution |
|---|---|
| Alternate-index selected commit could finish a resolved merge without all incoming changes | Selected/partial commits reject merge/rebase/cherry-pick/sequencer state; continuation uses the real index |
| Opening an imported repo could invoke fsmonitor/filters | Fsmonitor disabled; hooks disabled by default; local executable filter/merge/transport config gated behind explicit per-repo trust, including inspection |
| Same-origin credential could escape configured Gitea base path through a different push URL | Validate effective push URL, path-aware credential requests, decoded base-path validation at credential release |
| Cancellation killed only the parent Git process | Separate process host joins a Windows kill-on-close Job before starting Git; killing host terminates descendant helpers; regression proves child does not continue |
| Update rollback did not survive forced interruption | Automatic replacement disabled in preview; the remaining recovery work is an explicit release gate |
| Git wildcard pathspec could include a sibling file | Central literal pathspec mode; regression uses a[1].txt and a1.txt |
| New repo ignored selected Git path | Create overload accepts selected executable |
| Publish checked origin only after creating remote | Check local origin before API mutation |

No final-release readiness is claimed. The reviewer declined to judge actual Visual Studio round-trip, DPI/keyboard/high-contrast appearance, live LAN/OTP/SSO/permissions, local transport under host MSYS restrictions, IT policy and full Desktop parity. These remain in VALIDATION.md/PARITY.md.


## Post-review lifecycle correction — 2026-11-23

The owned process host originally terminated descendants when an operation completed or was cancelled, but it did not observe the lifetime of the GITeam application process. A crash or forced application exit could therefore leave `DqtGit.ProcessHost.exe` orphaned and lock the build output. GitRunner now passes its owner PID, ProcessHost monitors both owner and child, and the Windows Job closes the entire helper tree if the owner exits. The Windows regression and the full **107-test** CI suite pass.
