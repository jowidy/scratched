# Scratched

> **Archived:** Scratched was a separate Windows inbox-agent experiment and is no longer the Zero for Windows implementation path. It is preserved for historical reference only. Do not build new Zero features here, do not reuse this product direction, and do not treat its branding, labels, prompts, landing page, or architecture as canonical.

Scratched is an original Windows-native inbox agent. It keeps Gmail focused on mail that still needs you, and every live archive operation leaves a dated recovery label before the Inbox label is removed.

This repo is clean-room code. It does not import Zero code, prompts, assets, CSS, or copy.

## What works

- WPF tray app for Windows 11 with Windows 10 fallback styling.
- Direct Gmail API adapter in C#.
- Multi-account registry stored under `%LocalAppData%\Scratched`.
- DPAPI-protected local secrets for Google OAuth client JSON and AI provider keys.
- SQLite run ledger at `%LocalAppData%\Scratched\scratched.db`.
- Dry-run and live sweep commands.
- Scratched-owned labels for undo and categories.
- Provider chooser for OpenAI or Anthropic.
- Plain-English policy editor.
- Windows scheduled task install/remove.
- Best-effort Windows tray balloon notification after live runs.
- Static React landing page under `landing/`.

## Safety model

Scratched has no delete or trash method in its app-facing mail interface. A live archive requires a `Scratched/Undo/YYYY-MM-DD/<run-id>` label, and category labels must live under `Scratched/Category/`. If the AI response is malformed, low-confidence, or points at the wrong thread, the thread is kept for review.

## Run from source

```powershell
dotnet build
dotnet .\src\Scratched.App\bin\Debug\net9.0-windows\Scratched.dll --smoke-test
dotnet run --project .\src\Scratched.App
```

Useful commands after build:

```powershell
.\src\Scratched.App\bin\Debug\net9.0-windows\Scratched.exe --dry-run
.\src\Scratched.App\bin\Debug\net9.0-windows\Scratched.exe --run-now
.\src\Scratched.App\bin\Debug\net9.0-windows\Scratched.exe --run-scheduled
.\src\Scratched.App\bin\Debug\net9.0-windows\Scratched.exe --open-settings
```

## Setup

1. Create a Google OAuth client with application type `Desktop app` and enable the Gmail API.
2. Open Scratched, paste the downloaded OAuth JSON in Settings, and save.
3. Add an OpenAI or Anthropic API key in Settings.
4. Add one or more Gmail accounts in Accounts.
5. Select each account and choose `Connect/test selected` to complete Google OAuth.
6. Run a dry preview before the first live sweep.

Credential walkthrough: [docs/AUTH.md](docs/AUTH.md)

Current Zero-parity status: [docs/PARITY.md](docs/PARITY.md)

QA/release checklist: [docs/QA.md](docs/QA.md)

Landing publish notes: [docs/PUBLISH.md](docs/PUBLISH.md)

## Test and package

```powershell
dotnet test
.\build-release.ps1
```

The package script writes a self-contained Windows x64 zip under `release/`.
