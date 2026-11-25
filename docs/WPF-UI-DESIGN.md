# WPF preview UI

The preview uses the existing GITeam wordmark and a compact desktop layout. Repository and branch selection have visible labels, and theme selection uses a labeled sun/moon switch. History has separate Commit list and Git graph views; selecting either uses the same commit details and diff. The two separators in History can be dragged to give more space to long commit subjects or paths. Commit subjects wrap, and full names remain available on hover. The graph uses Git commit parents and the same lane ordering as the WinForms implementation; WPF draws continuous colored strokes, circles and merge rings. The graph limits its default lane width and offers Show all lanes for a scrollable full topology. Color is secondary to the line and node shapes.

| Role | Light | Dark |
| --- | --- | --- |
| Window | `#F5F8FB` | `#101B28` |
| Surface | `#FFFFFF` | `#172635` |
| Text | `#17324D` | `#F2F7FC` |
| Muted text | `#4E6579` | `#BCCFDF` |
| Accent | `#006A9A` | `#087CB2` |
| Selected row | `#DAEFF9` | `#24435A` |

Normal text and the accent buttons use at least 4.5:1 contrast with their backgrounds. The switch starts from the existing GITeam theme preference: System reads the Windows application theme and uses Windows system brushes in High Contrast mode. Clicking the switch selects Light or Dark for the current preview session and rerenders open diffs and graph lanes without requiring a repository reload. The narrower switch has a 40 px round thumb and a 34 px high track. Its face gives the thumb room above and below the track so neither end clips; a 210 ms eased slide and delayed label fade animate each click. The WinForms theme setting is read but not modified. The switch is a real Button with keyboard activation, accessible mode/action name, visible focus border and a hover description.

The repository and branch dropdowns use dark text on an explicit white input surface in both normal themes, including editable text and popup choices. Dropdown text is vertically centered, and the branch label is centered within its field. Popup choices have explicit selected and highlighted colors. Buttons, tabs, and graph checkboxes use WPF templates that honor the active palette for normal and selected states, including a clearly visible check mark in Dark mode. High Contrast uses Windows system window/text brushes for inputs. One colored operation banner provides idle, busy, success, and failure messages; no second status bar repeats its text. The header wordmark is larger without changing the toolbar height. Each workspace column has a themed heading to identify changed files, working tree diff, commit history, files in commit, and commit diff. Stage and Unstage buttons activate only for applicable selected file states.

Before promoting this preview, check keyboard focus and Tab order, DPI scaling at 100/150/200%, both themes, High Contrast, narrow windows, long paths, and dense Git graphs on a real Windows desktop.
