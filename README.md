# VoxTandem for Windows

A local voice-first assistant for Windows, inspired by OpenDive and Freefall. It has a floating status bar, visible approvals, and two bounded interactive workflows: its own browser-based 2048 game and Microsoft Calculator. No desktop capture, arbitrary clicking, account, or model API.

## Launch

Extract the ZIP and open **out/VoxTandem.exe** on Windows 10/11 with .NET Framework 4.8. This is an unsigned build, not an installer. Optional: compile the source with **Build-VoxTandem.cmd** and the .NET Framework 4.8 compiler. No account or API key is used.

1. Choose **Float bar** for the compact always-on-top view, or stay in the full window. Click **Start listening** or press **Ctrl+Alt+Space**. A waveform and status show when the microphone is open. Type and press Enter if you prefer.
2. Ask for a supported task, such as **“Draft in Notepad: Thank you for the update”**. VoxTandem previews the plan without executing it.
3. Review each step. In voice mode, VoxTandem reads the step aloud, opens a brief confirmation window, and accepts **“approve step”** or **“stop”**. You can always use **Approve step** from the screen. Ambiguous recognition does not run an action.
4. Press **Esc**, **Ctrl+Alt+Space**, or **Stop** to cancel pending work. Already-completed actions aren't undone. **Undo last note** can remove a note or draft created in the active session if its contents haven't changed.

| Example | Real local action |
| --- | --- |
| Open 2048 in the browser | Opens a real local browser tab with VoxTandem’s own 2048 game. It is not the third-party game shown in the reference clip. |
| Move left in 2048 | Updates the live board after approval. Try right, up, or down as well. |
| Calculate in Calculator: 12 + 7 | Tries the fixed Microsoft Calculator controls after approval and reports only an observed and validated result. Requires Calculator in Standard mode. |
| Open Wi-Fi settings | Opens the Windows settings page without changing a setting |
| Save a note: Call at 3 pm | Writes a new text file, never replaces an existing note |
| Draft in Notepad: Thank you for the update | First approval saves a new local file; second opens that file only in Notepad |
| Event Design review on 2027-01-15 | Exports an all-day .ics file to the local notes folder. No calendar accounts are changed and no one is invited |

VoxTandem uses a local Windows English speech recognizer and the system text-to-speech voice. A supported Windows English speech pack and microphone access may need to be enabled. If native recognition isn't available, type or use **Win+H**; Windows Voice Typing has its own processing and privacy terms. VoxTandem never enables background listening, sends a message, or reads the desktop.

New installations save under `%LOCALAPPDATA%\VoxTandem\Notes`. Existing Sayline and older Relay folders are reused in place if the VoxTandem notes folder does not exist. Nothing is moved or overwritten.

### Voice settings

Open **Voice settings** in the main window. Select an installed Windows speech-synthesis voice, adjust **Reply pace** from –3 to +3, then use **Preview voice**. The microphone and pending automatic confirmation are stopped before the dialog opens. **Esc** stops playback. Choose **Use this voice** to save the local preferences. The settings only change playback, not the speech recognizer. If an installed voice disappears, VoxTandem falls back to Windows default. No accounts, network voice providers, or paid service is required.

## Development

- `dotnet run --project tests/Sayline.Tests.csproj` runs core tests on .NET 8 or compatible SDK.
- 64 checks cover planning, approvals and Stop, local writes, a real loopback browser endpoint and board moves, and a mocked Calculator UI Automation surface. Windows Calculator UI Automation, microphone and the floating bar still need testing on a Windows device.

## Open source

VoxTandem is an independent implementation, formerly shown as Sayline. The Windows source in this repository is released under [MIT](LICENSE). It does not use Freefall or OpenAI source code. No Android source or earlier private project history is included.

Run the [device checklist](WINDOWS-VALIDATION.md) to verify the overlay, voice, and Notepad behavior on Windows.

See the [reference review](REFERENCE-REVIEW.md) for what is implemented and why it is not Skydive parity. Closing VoxTandem disconnects the 2048 tab. Nothing touches other browser tabs.
