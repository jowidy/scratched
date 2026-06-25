# Scratched Credential Setup

Scratched keeps credentials local. Google OAuth client JSON, OpenAI API keys, and Anthropic API keys are stored under `%LocalAppData%\Scratched\secrets` with Windows DPAPI protection for the current Windows user.

## Google Gmail OAuth

Scratched needs a Google OAuth client with application type `Desktop app`.

1. Open Google's official credential guide: https://developers.google.com/workspace/guides/create-credentials
2. Create or select a Google Cloud project.
3. Enable the Gmail API for that project.
4. Configure the OAuth consent screen. For personal testing, keep the app in test mode and add the Gmail account as a test user.
5. Create an OAuth client ID with application type `Desktop app`.
6. Download the OAuth client JSON.
7. Open Scratched > Settings, paste the JSON into `Google OAuth desktop client JSON`, and choose `Save credentials`.
8. Open Accounts, add the Gmail address, select it, and choose `Connect/test selected`.

Useful Google references:

- OAuth overview: https://developers.google.com/identity/protocols/oauth2
- Gmail API reference: https://developers.google.com/workspace/gmail/api/reference/rest
- Google .NET client docs: https://developers.google.com/api-client-library/dotnet

## OpenAI

1. Create an API key from the OpenAI dashboard.
2. Open Scratched > Settings, paste the key into `OpenAI API key`, and choose `Save credentials`.
3. Select `OpenAI` as the provider and set the model. The bundled default is editable.

Official links:

- Quickstart and API key guidance: https://developers.openai.com/api/docs/quickstart
- API authentication overview: https://developers.openai.com/api/reference/overview/
- Models: https://developers.openai.com/api/docs/models

## Anthropic

1. Open the Claude Console.
2. Create an API key from Account Settings.
3. Open Scratched > Settings, paste the key into `Anthropic API key`, and choose `Save credentials`.
4. Select `Anthropic` as the provider and set the model. The bundled default is editable.

Official links:

- Claude Console: https://console.anthropic.com/
- API overview: https://docs.anthropic.com/claude/reference/getting-started-with-the-api
- Get started: https://docs.anthropic.com/en/docs/get-started

## Local Secret Files

Secrets are encrypted per Windows user. Moving the files to another machine or another Windows account will not decrypt them.

- Root: `%LocalAppData%\Scratched`
- Secret folder: `%LocalAppData%\Scratched\secrets`
- Google token cache: `%LocalAppData%\Scratched\google-tokens`
- Run ledger: `%LocalAppData%\Scratched\scratched.db`

To reset credentials, close Scratched and remove the relevant files under `%LocalAppData%\Scratched\secrets` and `%LocalAppData%\Scratched\google-tokens`.
