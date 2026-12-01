# Dashboard

The dashboard shows how long starting up took, similar to Task Manager.

## Tiles

| Tile | Meaning |
|---|---|
| **Last boot** | The total boot time that Windows measured for the last start, and when the desktop appeared. |
| **All programs ready** | The time from your last logon until the last managed program was ready. |
| **Enabled tasks** | The number of managed tasks that start at every logon. |
| **Failures (7 days)** | The number of launches that did not succeed in the last week. |

## Programs after the last logon

Each managed program has one bar. The bar shows how long after logon the program was **ready**, which means
that its window could respond to input.
Programs without a window count as ready when they start. The longest bar is the slowest program.

Tip: if logon feels slow, increase the delay of programs that you do not need immediately.

## Boot duration history

This history shows the last boots that Windows recorded. These numbers come from Windows' own
*Diagnostics-Performance* log (event 100). Windows does not record every boot, for example after a fast startup,
so gaps are normal.

## Recent launches

This list shows every start of a managed task, including **Test run**s. For each start, it shows when the start
happened, how long the program took to become ready (*Start time*), how long after logon the program was ready,
and the result. When a launch fails, the
*Result* column tells you why (for example a wrong password or a program blocked for safety).
