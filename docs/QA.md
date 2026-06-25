# QA And Release Notes

Run these checks from the repo root before sharing a build:

```powershell
dotnet build Scratched.sln
dotnet test Scratched.sln
Set-Location .\landing
npx playwright install chromium
npm run build
npm run qa
Set-Location ..
.\build-release.ps1
.\release\publish\Scratched.exe --smoke-test
```

## Current Automated Coverage

- Gmail inbox query construction excludes trash and spam and applies the grace window.
- Scratched-owned label creation and sanitization.
- Archive safety guard rejects missing/foreign undo labels.
- Low-confidence archive decisions become review decisions.
- MIME reply composition and base64url encoding.
- OpenAI/Anthropic-style structured JSON parsing, including malformed confidence clamping.
- DPAPI protected secret round trip on Windows.
- SQLite run ledger storage for runs and per-thread decisions.
- JSON state-store persistence for open loops.
- Reply drafting remains local and does not create a Gmail draft during generation.
- Sweep notifications fire only after live runs when notifications are enabled.
- Landing QA asserts all 20 designed delight moments, checks mobile/tablet/desktop overflow, exercises core interactions, and writes screenshots to `landing\qa-artifacts`.

## Manual QA Needed With Real Credentials

- Add Google OAuth JSON, connect a test Gmail account, and confirm the browser OAuth grant returns successfully.
- Run `--dry-run` against a seeded test inbox and confirm no Gmail labels change.
- Run a live sweep on test messages and verify the undo label appears before the messages leave Inbox.
- Restore the undo label and verify messages return to Inbox.
- Generate a draft, edit it, send it, and verify the reply appears in Gmail while the learning note is stored locally.
- Install and remove the scheduled task, then inspect Windows Task Scheduler.
- Confirm Windows notification behavior on the target release machine.
- Review landing page at mobile, tablet, and desktop widths for overlap.

## Release Output

`build-release.ps1` creates:

- `release\publish\Scratched.exe`
- `release\Scratched-win-x64.zip`
- `release\Scratched-win-x64.zip.sha256.txt`
