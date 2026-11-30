# Dashboard

The dashboard shows how long starting up took, similar to Task Manager.

## Tiles

| Tile | Meaning |
|---|---|
| **Last boot** | Total boot time Windows measured for the last start (and when the desktop appeared). |
| **All programs ready** | Time from your last logon until the last managed program was ready. |
| **Enabled tasks** | Managed tasks that start at every logon. |
| **Failures (7 days)** | Launches that did not succeed in the last week. |

## Programs after the last logon

One bar per managed program: how long after logon it was **ready** (its window could respond to input).
Programs without a window count as ready when they start. The longest bar is the slowest program.

Tip: if logon feels slow, increase the delay of programs you do not need immediately.

## Boot duration history

The last boots Windows recorded. These numbers come from Windows' own *Diagnostics-Performance* log
(event 100). Windows does not record every boot — for example after fast startup — so gaps are normal.

## Recent launches

Every start of a managed task, including **Test run**s: when it happened, how long the program took to
become ready (*Start time*), how long after logon it was ready, and the result. When a launch fails, the
*Result* column tells you why (for example a wrong password or a program blocked for safety).
