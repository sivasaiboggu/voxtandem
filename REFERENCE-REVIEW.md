# Windows app interaction: reference review

The product target is not “voice command in, launcher out.” A voice-first desktop interaction needs observable feedback from the app after an action. It also needs a way to interrupt while the work is in progress.

| Reference | What to learn from it | Why it is not itself a Windows implementation |
| --- | --- | --- |
| [OpenDive](https://github.com/zicojiao/opendive/tree/18806c6) | A small always-visible companion separates listening, working, and talking. App observations feed back into the result. | Its current implementation uses native macOS capture and input, plus a remote model for planning. |
| [Freefall, walidboulanouar](https://github.com/walidboulanouar/freefall/tree/38935eb) | Separating planning, execution, and confirmation makes state easier to observe and interrupt. | The implementation is macOS-first; Windows and Linux builds are listed as planned. |
| [Freefall, kendrekaran](https://github.com/kendrekaran/freefall/tree/6155843) | App controls and explicit review are more useful than guessing based on where a button happened to be. | The shell is a macOS menu-bar app with macOS permissions and accessibility APIs. |
| [Skydive](https://openai.com/index/meet-skydive/) | Keep the current action visible, and let the user stop or redirect it immediately. | The linked launch experience is macOS; a clone is not implied by sharing a visual style. |
| [Microsoft UFO app agents](https://github.com/microsoft/UFO/blob/main/documents/docs/ufo2/app_agent/overview.md) | Application-specific adapters are a useful boundary on Windows. | VoxTandem does not adopt the framework, broad action surface, or model orchestration. |

The next Windows milestone is deliberately testable: approve a single task in a named app, act through that app’s own controls, and show the result actually observed from the app. An unknown target, ambiguous control, missing readable result, or cancellation is reported as such, not converted to a success screen. There is no screen recording, remote agent, generic click or shell tool, or claim of full Skydive parity.

No third-party reference code, logos, screenshots, or model credentials are included in this project. The sources above were reviewed for design and platform constraints, not executed.
