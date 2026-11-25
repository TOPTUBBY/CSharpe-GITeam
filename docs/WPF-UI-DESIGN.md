# WPF preview UI

The preview uses the existing GITeam wordmark and a compact desktop layout. Repository, branch and theme selection have visible labels. History has separate Commit list and Git graph views; selecting either uses the same commit details and diff. The two separators in History can be dragged to give more space to long commit subjects or paths. Commit subjects wrap, and full names remain available on hover. The graph uses Git commit parents and the same lane ordering as the WinForms implementation; WPF draws continuous colored strokes, circles and merge rings. The graph limits its default lane width and offers Show all lanes for a scrollable full topology. Color is secondary to the line and node shapes.

| Role | Light | Dark |
| --- | --- | --- |
| Window | `#F5F8FB` | `#101B28` |
| Surface | `#FFFFFF` | `#172635` |
| Text | `#17324D` | `#F2F7FC` |
| Muted text | `#4E6579` | `#BCCFDF` |
| Accent | `#006A9A` | `#087CB2` |
| Selected row | `#DAEFF9` | `#24435A` |

Normal text and the accent buttons use at least 4.5:1 contrast with their backgrounds. Light and Dark are preview-only selections; System follows the existing GITeam Windows application theme preference and uses Windows system brushes in High Contrast mode. Theme switching rerenders open diffs and graph lanes without requiring a repository reload. The WinForms theme setting is read but not modified.

The repository, branch and theme dropdowns use dark text on an explicit white input surface in both normal themes, including editable text and popup choices. Dropdown text is vertically centered; theme and branch labels are centered within their fields. Popup choices have explicit selected and highlighted colors. Buttons, tabs, and graph checkboxes use WPF templates that honor the active palette for normal and selected states, including a clearly visible check mark in Dark mode. High Contrast uses Windows system window/text brushes for inputs. One colored operation banner provides idle, busy, success, and failure messages; no second status bar repeats its text. The header wordmark is larger without changing the toolbar height. Each workspace column has a themed heading to identify changed files, working tree diff, commit history, files in commit, and commit diff. Stage and Unstage buttons activate only for applicable selected file states.

Before promoting this preview, check keyboard focus and Tab order, DPI scaling at 100/150/200%, both themes, High Contrast, narrow windows, long paths, and dense Git graphs on a real Windows desktop.
