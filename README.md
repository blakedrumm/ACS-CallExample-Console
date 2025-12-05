# CallExample-Console

A .NET 8 C# console app demonstrating outbound PSTN calls with Azure Communication Services (ACS) Call Automation. It supports CLI args, environment variables, and interactive prompts; persists ACS settings; and displays call state transitions.

## Features
- Outbound PSTN call via ACS Call Automation
- Config via CLI args or environment variables
- Interactive prompts for missing values
- Persists ACS settings to user-level environment variables
- Monitors call state until `Connected`, then exits gracefully

## Prerequisites
- .NET 8 SDK
- Azure Communication Services resource
- ACS-acquired phone number
- HTTPS callback endpoint for ACS events

## Project
- Project: `CallExample-Console`
- Entry: `Program.cs`

## Build
```bash
dotnet build
```

## Run
Examples:
```bash
dotnet run --project CallExample-Console -- \
  --conn "<ACS_CONNECTION_STRING>" \
  --callback "https://your-endpoint" \
  --source "+15551230000" \
  --target "+15551239999"
```
```bash
CallExample-Console.exe -c "<ACS_CONNECTION_STRING>" -u "https://your-endpoint" \
  -s "+15551230000" -t "+15551239999"
```
If args or env vars are missing, the app prompts for values and saves ACS settings to the user environment.

## Arguments
- `--conn`, `-c`: ACS connection string
- `--callback`, `-u`: HTTPS callback URL for ACS call events
- `--source`, `-s`: Source phone number (E.164, ACS-acquired)
- `--target`, `-t`: Target phone number (E.164)
- `--help`, `-h`, `-?`: Show help and exit

## Environment variables
- `ACS_CONNECTION_STRING`
- `ACS_CALLBACK_URL`
- `ACS_SOURCE_PHONE`
- `ACS_TARGET_PHONE`

Phone numbers must be E.164 format (e.g., `+15551230000`).

## Behavior notes
- `Connected` indicates the server call connection was created; it does not guarantee the callee answered.
- For definitive outcomes (answered, rejected, busy, no-answer), handle ACS events at the `ACS_CALLBACK_URL` using `CallAutomationEventParser`.

## Security
- Treat the ACS connection string as a secret. Prefer secure storage (env vars, secret managers).

## License
MIT

## Author
Blake Drumm (blakedrumm@microsoft.com)
