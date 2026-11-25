# WPF preview UI

The preview uses the existing GITeam wordmark and a compact desktop layout. Repository selection and the theme control have visible labels. History has separate Commit list and Git graph views; selecting either uses the same commit details and diff. The two separators in History can be dragged to give more space to long commit subjects or paths. Commit subjects wrap, and full names remain available on hover. Branch paths are drawn from Git's graph output; color is secondary to the line and node shapes.

| Role | Light | Dark |
| --- | --- | --- |
| Window | `#F5F8FB` | `#101B28` |
| Surface | `#FFFFFF` | `#172635` |
| Text | `#17324D` | `#F2F7FC` |
| Muted text | `#4E6579` | `#BCCFDF` |
| Accent | `#006A9A` | `#087CB2` |
| Selected row | `#DAEFF9` | `#24435A` |

Normal text and the accent buttons use at least 4.5:1 contrast with their backgrounds. Light and Dark are preview-only selections; System follows the existing GITeam Windows application theme preference and uses Windows system brushes in High Contrast mode. Theme switching rerenders open diffs and graph lanes without requiring a repository reload. The WinForms theme setting is read but not modified.

Before promoting this preview, check keyboard focus and Tab order, DPI scaling at 100/150/200%, both themes, High Contrast, narrow windows, long paths, and dense Git graphs on a real Windows desktop.
