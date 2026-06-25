# Zero-Parity Ledger

Scratched is a clean-room Windows implementation. Zero was used only as a product reference for capability shape; no Zero code, copy, prompts, assets, icons, CSS, or screenshots are imported.

## Implemented

- Windows-native WPF tray app with Mica/glass styling and Windows 10 fallback.
- Commands: `--smoke-test`, `--dry-run`, `--run-now`, `--run-scheduled`, and `--open-settings`.
- Multi-account Gmail registry.
- Direct Gmail API adapter in C#.
- Google OAuth through a desktop-app client JSON file.
- DPAPI-protected local storage for Google OAuth client JSON, Google tokens, OpenAI keys, and Anthropic keys.
- Local SQLite run ledger.
- Local JSON app state for open loops, settings, categories, policy, account registry, and learning notes.
- Dry-run preview before live sweeping.
- Live archive by adding a Scratched-owned undo label before removing `INBOX`.
- Undo by restoring threads with a selected Scratched undo label.
- No delete/trash method in the app-facing mail interface.
- Safety guard that keeps uncertain or malformed AI decisions for review.
- Category labels under `Scratched/Category/<name>`.
- Today view with open loops, recent runs, open-in-Gmail, set-aside, and draft reply actions.
- Draft workspace that creates no Gmail draft until the user chooses `Send reviewed draft`.
- Draft edit learning notes.
- Rules/policy editor.
- Provider chooser for OpenAI and Anthropic with editable model IDs.
- OpenAI Responses API adapter with structured-output schema and `store:false`.
- Anthropic Messages API adapter with validated JSON parsing.
- Windows scheduled task install/remove for daily runs.
- Best-effort Windows tray balloon notifications after live runs.
- Landing page in `landing/` with a distinct graphite command-center aesthetic and 20+ interaction/animation details.
- Self-contained Windows x64 zip package script.

## Partial Or Needs Live-Account Validation

- Gmail authentication flow is implemented, but full end-to-end validation requires the user's Google OAuth client and test Gmail accounts.
- Live provider calls require user-supplied OpenAI or Anthropic keys.
- Gmail send uses explicit review and send, but signature mirroring is not implemented yet.
- Learning is local edit-note based. It does not yet ingest historic sent-mail examples to infer voice automatically.
- Undo querying works through Gmail labels, but the local Undo tab currently loads points on demand instead of maintaining a full searchable local undo timeline.
- Notifications are best-effort tray balloons; richer branded toast notifications can be improved after packaging assets are finalized.

## Not In This MVP Yet

- Local HTTP API compatible with Zero's app/server split.
- Job cancel endpoint or visible busy/cancel job monitor.
- Label populate/delete management commands.
- Archive-before-date command separate from the policy sweep.
- Provider status endpoint/view with quota or key diagnostics.
- OAuth onboarding wizard that creates the account record automatically after the browser grant.
- Outlook/Microsoft 365 support.
- Code signing or MSIX installer.

## Design Position

Scratched should not feel like Zero on Windows. Its intended feel is sharper and more operational: graphite glass, etched marks, precise recovery trails, and a Windows command-center rhythm. The product promise is also intentionally explicit: Scratched may set mail aside, but it leaves a recoverable trail every time.
