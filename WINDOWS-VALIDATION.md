# Windows preview validation

Use a normal Windows 11 desktop session. The hosted build environment can compile the executable and verify logic but cannot certify the behavior of a real microphone, Windows voice package, desktop overlay, or app handoff.

| Test | Expected result |
| --- | --- |
| Open VoxTandem and inspect the compact voice bar | The listening state and Stop are visible without a browser. Nothing listens until prompted. |
| Request “Draft in Notepad: Thank you for the update” | VoxTandem shows a two-step plan. The first approval saves one local draft, and the second opens that draft in Notepad. |
| Stop between those approvals | Notepad does not open. The already-approved draft remains, with an explicit undo option. |
| Request a calendar file | The full review shows the all-day date and title. An approved file can be inspected before importing it. No calendar account event, invite, or message is created. |
| Cancel speech or deny microphone permission | Listening ends without taking an action. Typed input and direct approval remain available. |
| Readback followed by silence or unrelated speech | No approval is inferred from silence, the assistant's own readback, or a partial phrase. |
| Open 2048, then approve a move | The real browser tab updates the local board; other tabs are untouched. After closing VoxTandem the tab reports a disconnect. |
| Approve a Calculator calculation | On a supported Windows Calculator version and Standard mode, verify the expression appears and VoxTandem reports only the observed answer. Switch focus mid-run and verify no subsequent buttons are pressed. |
| Use Windows scaling at 125% and a second monitor | Verify the compact bar and expanded review are readable, reachable, and do not steal focus during app handoff. |

Android is deliberately out of scope for this iteration.
