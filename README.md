<img width="1104" height="617" alt="image" src="https://github.com/user-attachments/assets/c1d2739f-e877-466b-b9f3-31f236b22828" />

# :telephone_receiver: CallExample-Console

A .NET 8 C# console app demonstrating outbound PSTN calls with Azure Communication Services (ACS) Call Automation. It supports CLI args, environment variables, and interactive prompts; persists ACS settings; and displays call state transitions.

## :sparkles: Features
- :outbox_tray: Outbound PSTN call via ACS Call Automation
- :gear: Config via CLI args or environment variables
- :left_speech_bubble: Interactive prompts for missing values
- :floppy_disk: Persists ACS settings to user-level environment variables
- :satellite: Monitors call state until `Connected`, then exits gracefully

## :white_check_mark: Prerequisites
- :cd: .NET 8 SDK
- :cloud: Azure Communication Services resource
- :telephone: ACS-acquired phone number
- :globe_with_meridians: HTTPS callback endpoint for ACS events

## :file_folder: Project
- :paperclip: Project: `CallExample-Console`
- :checkered_flag: Entry: `Program.cs`

## :hammer_and_wrench: Build
`dotnet build`

## :arrow_forward: Run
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

## :symbols: Arguments
- :key: `--conn`, `-c`: ACS connection string
- :globe_with_meridians: `--callback`, `-u`: HTTPS callback URL for ACS call events
- :calling: `--source`, `-s`: Source phone number (E.164, ACS-acquired)
- :dart: `--target`, `-t`: Target phone number (E.164)
- :question: `--help`, `-h`, `-?`: Show help and exit

## :seedling: Environment variables
- :key: `ACS_CONNECTION_STRING`
- :globe_with_meridians: `ACS_CALLBACK_URL`
- :calling: `ACS_SOURCE_PHONE`
- :dart: `ACS_TARGET_PHONE`

## :memo: Behavior notes
- :arrows_counterclockwise: `Connected` indicates the server call connection was created; it does not guarantee the callee answered.
- :mailbox_with_mail: For definitive outcomes (answered, rejected, busy, no-answer), handle ACS events at the `ACS_CALLBACK_URL` using `CallAutomationEventParser`.

## :lock: Security
- :no_entry_sign: Treat the ACS connection string as a secret. Prefer secure storage (env vars, secret managers).

## :page_facing_up: License
**MIT**

## :bust_in_silhouette: Author
Blake Drumm (<blakedrumm@microsoft.com>)
