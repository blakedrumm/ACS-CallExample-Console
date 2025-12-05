// ============================================================================
// CallExample-Console
//
// Purpose:
//   Demonstrates placing an outbound PSTN call using Azure Communication Services
//   Call Automation SDK from a console app with a user-friendly setup experience.
//
// Features:
//   - Accepts configuration via command-line args and environment variables.
//   - Interactive prompts for missing values (ACS connection string, callback URL,
//     source/target phone numbers).
//   - Persists provided ACS settings to user-level environment variables.
//   - Initiates an outbound call and monitors connection state until Connected
//     (or times out provisioning).
//   - Gracefully exits after showing final status.
//
// Usage (examples):
//   dotnet run --project CallExample-Console -- \
//     --conn "<ACS_CONNECTION_STRING>" \
//     --callback "https://your-endpoint" \
//     --source "+15551230000" \
//     --target "+15551239999"
//
//   CallExample-Console.exe -c "<ACS_CONNECTION_STRING>" -u "https://your-endpoint" \
//     -s "+15551230000" -t "+15551239999"
//
// Author: Blake Drumm (blakedrumm@microsoft.com)
// Created: December 5th, 2025
// Version: 1.0.0
// License: MIT
// ============================================================================
using Azure;
using Azure.Communication;
using Azure.Communication.CallAutomation;
using Azure.Communication.PhoneNumbers;
using PhoneNumbers;

namespace CallExample
{
    class Program
    {
        static async System.Threading.Tasks.Task Main(string[] args)
        {
            // Parse optional command-line arguments
            // Supports: --conn/-c, --callback/-u, --source/-s, --target/-t, --help/-h/-?
            string? argConn = GetArg(args, "--conn", "-c");
            string? argCallback = GetArg(args, "--callback", "-u");
            string? argSource = GetArg(args, "--source", "-s");
            string? argTarget = GetArg(args, "--target", "-t");
            bool showHelp = HasFlag(args, "--help", "-h") || HasFlag(args, "-?", "-?");

            if (showHelp)
            {
                // Print help and exit before any prompts
                Console.WriteLine("Usage: CallExample-Console [options]");
                Console.WriteLine();
                Console.WriteLine("Options:");
                Console.WriteLine("  --conn, -c <connectionString>   Azure Communication Services connection string");
                Console.WriteLine("  --callback, -u <url>            HTTPS callback URL for ACS call events");
                Console.WriteLine("  --source, -s <phone>            Source phone number (E.164, ACS-acquired)");
                Console.WriteLine("  --target, -t <phone>            Target phone number (E.164)");
                Console.WriteLine("  --help,  -h, -?                 Show this help and exit");
                Console.WriteLine();
                Console.WriteLine("Environment variables also supported:");
                Console.WriteLine("  ACS_CONNECTION_STRING, ACS_CALLBACK_URL, ACS_SOURCE_PHONE, ACS_TARGET_PHONE");
                Console.WriteLine();
                Console.WriteLine("If values are missing, you will be prompted interactively.");
                return;
            }

            // Endpoint info first (arguments override environment variables)
            string? envConn = Environment.GetEnvironmentVariable("ACS_CONNECTION_STRING");
            string? envCallback = Environment.GetEnvironmentVariable("ACS_CALLBACK_URL");
            string? connectionString = argConn ?? envConn;
            string? callbackUrl = argCallback ?? envCallback;

            Console.WriteLine("Azure Communication Services Endpoint Configuration:");
            Console.WriteLine($"- ACS_CONNECTION_STRING: {(string.IsNullOrWhiteSpace(connectionString) ? "(not set)" : "(set)")}");
            Console.WriteLine($"    Source: {(argConn != null ? "argument (--conn/-c)" : (envConn != null ? "environment (ACS_CONNECTION_STRING)" : "prompt"))}");
            Console.WriteLine($"- ACS_CALLBACK_URL:      {(string.IsNullOrWhiteSpace(callbackUrl) ? "(not set)" : callbackUrl)}");
            Console.WriteLine($"    Source: {(argCallback != null ? "argument (--callback/-u)" : (envCallback != null ? "environment (ACS_CALLBACK_URL)" : "prompt"))}");
            Console.WriteLine();

            // Prompt for missing endpoint configuration before phone prompts
            // If missing, ask the user and mark so we can persist to env vars afterwards
            bool setConnEnv = false;
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                Console.Write("Enter ACS connection string: ");
                connectionString = Console.ReadLine();
                setConnEnv = true;
            }

            bool setCallbackEnv = false;
            if (string.IsNullOrWhiteSpace(callbackUrl))
            {
                Console.Write("Enter HTTPS callback URL: ");
                callbackUrl = Console.ReadLine();
                setCallbackEnv = true;
            }

            // Accept phone via args, environment, or interactive prompt
            // Arguments take precedence over environment variables
            string? sourcePhone = argSource ?? Environment.GetEnvironmentVariable("ACS_SOURCE_PHONE");
            string? targetPhone = argTarget ?? Environment.GetEnvironmentVariable("ACS_TARGET_PHONE");

            if (string.IsNullOrWhiteSpace(sourcePhone))
            {
                Console.Write("Enter source phone (E.164, e.g., +15551230000): ");
                sourcePhone = Console.ReadLine();
            }

            if (string.IsNullOrWhiteSpace(targetPhone))
            {
                Console.Write("Enter target phone (E.164, e.g., +15551239999): ");
                targetPhone = Console.ReadLine();
            }

            if (string.IsNullOrWhiteSpace(sourcePhone) || string.IsNullOrWhiteSpace(targetPhone))
            {
                Console.WriteLine("Source and target phone numbers are required.");
                return;
            }
            else if (string.IsNullOrWhiteSpace(connectionString) || string.IsNullOrWhiteSpace(targetPhone))
            {
                Console.WriteLine("ACS Connection String is required.");
                return;
            }

            // libphonenumber-csharp validation/normalization
            var phoneUtil = PhoneNumberUtil.GetInstance();
            try
            {
                // Parse using unknown region; library can infer from leading '+'
                var parsedSource = phoneUtil.Parse(sourcePhone, null);
                var parsedTarget = phoneUtil.Parse(targetPhone, null);

                if (!phoneUtil.IsValidNumber(parsedSource))
                {
                    Console.WriteLine("Source phone number is not valid.");
                    return;
                }
                if (!phoneUtil.IsValidNumber(parsedTarget))
                {
                    Console.WriteLine("Target phone number is not valid.");
                    return;
                }

                // Normalize both to E.164
                sourcePhone = phoneUtil.Format(parsedSource, PhoneNumberFormat.E164);
                targetPhone = phoneUtil.Format(parsedTarget, PhoneNumberFormat.E164);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Phone number parsing failed: {ex.Message}");
                return;
            }


            if (string.IsNullOrWhiteSpace(connectionString))
            {
                Console.WriteLine("Missing ACS connection string.");
                return;
            }

            if (string.IsNullOrWhiteSpace(callbackUrl))
            {
                Console.WriteLine("Missing callback URL.");
                return;
            }

            // Verify sourcePhone is an ACS purchased number via Phone Numbers API
            try
            {
                var pnClient = new PhoneNumbersClient(connectionString);
                var purchased = pnClient.GetPurchasedPhoneNumbersAsync();
                bool sourceIsPurchased = false;
                await foreach (var pn in purchased.ConfigureAwait(false))
                {
                    if (string.Equals(pn.PhoneNumber, sourcePhone, StringComparison.Ordinal))
                    {
                        sourceIsPurchased = true;
                        break;
                    }
                }

                if (!sourceIsPurchased)
                {
                    Console.WriteLine("Source phone is not an ACS purchased number. Update --source or ACS_SOURCE_PHONE.");
                    return;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to verify source phone against ACS: {ex.Message}");
                return;
            }

            // Carrier lookup removed as requested

            // Create the Call Automation client
            var client = new CallAutomationClient(connectionString);

            // Build the call invite (from source ACS phone to target PSTN phone)
            var callInvite = new CallInvite(
                new PhoneNumberIdentifier(targetPhone),
                new PhoneNumberIdentifier(sourcePhone)
            );

            Uri callbackUri;
            try
            {
                // Validate callback URL
                callbackUri = new Uri(callbackUrl);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Invalid callback URL: {ex.Message}");
                return;
            }

            try
            {
                // Persist environment variables for future runs if they were missing
                if (setConnEnv && !string.IsNullOrWhiteSpace(connectionString))
                {
                    try
                    {
                        Environment.SetEnvironmentVariable("ACS_CONNECTION_STRING", connectionString, EnvironmentVariableTarget.User);
                        Console.WriteLine("Saved ACS_CONNECTION_STRING to user environment.");
                    }
                    catch (Exception envEx)
                    {
                        Console.WriteLine($"Could not save ACS_CONNECTION_STRING: {envEx.Message}");
                    }
                }

                if (setCallbackEnv && !string.IsNullOrWhiteSpace(callbackUrl))
                {
                    try
                    {
                        Environment.SetEnvironmentVariable("ACS_CALLBACK_URL", callbackUrl, EnvironmentVariableTarget.User);
                        Console.WriteLine("Saved ACS_CALLBACK_URL to user environment.");
                    }
                    catch (Exception envEx)
                    {
                        Console.WriteLine($"Could not save ACS_CALLBACK_URL: {envEx.Message}");
                    }
                }

                // Place the outbound call
                Response<CreateCallResult> result = await client.CreateCallAsync(callInvite, callbackUri).ConfigureAwait(false);

                Console.WriteLine("Outbound call requested.");
                Console.WriteLine($"CallConnectionId: {result.Value.CallConnectionProperties.CallConnectionId}");
                Console.WriteLine("Monitoring call status...");

                var callConnectionId = result.Value.CallConnectionProperties.CallConnectionId;
                var callConnection = client.GetCallConnection(callConnectionId);

                // Poll call state and print transitions
                // Note: CallConnectionState.Connected indicates the server call connection was created.
                // Determining callee answer vs reject requires event handling on the callback URL.
                string? lastState = null;
                bool connectedSeen = false;
                var startTime = DateTimeOffset.UtcNow;
                var timeout = TimeSpan.FromMinutes(2);
                var delay = TimeSpan.FromSeconds(2);
                while (true)
                {
                    try
                    {
                        var propsResponse = await callConnection.GetCallConnectionPropertiesAsync().ConfigureAwait(false);
                        var state = propsResponse.Value.CallConnectionState.ToString();
                        if (!string.Equals(state, lastState, StringComparison.OrdinalIgnoreCase))
                        {
                            Console.WriteLine($"State: {state}");
                            lastState = state;
                        }

                        // Exit immediately when connected; we don't track beyond this per requirement
                        if (propsResponse.Value.CallConnectionState == CallConnectionState.Connected)
                        {
                            connectedSeen = true;
                            break;
                        }
                    }
                    catch (RequestFailedException rfe) when (rfe.Status == 404)
                    {
                        // Call may not be fully provisioned yet; continue retrying until timeout
                        if ((DateTimeOffset.UtcNow - startTime) > timeout)
                        {
                            Console.WriteLine("Timeout while waiting for call to be provisioned.");
                            break;
                        }
                    }

                    await System.Threading.Tasks.Task.Delay(delay).ConfigureAwait(false);
                    // Optional backoff up to 5 seconds
                    if (delay < TimeSpan.FromSeconds(5))
                    {
                        delay += TimeSpan.FromSeconds(1);
                    }
                }

                // Final status message and grace delay before exit
                Console.WriteLine(connectedSeen
                    ? "Call connected. Closing in 5 seconds..."
                    : "Call was not answered or was rejected. Closing in 5 seconds...");
                await System.Threading.Tasks.Task.Delay(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
            }
            catch (RequestFailedException rfe)
            {
                Console.WriteLine($"ACS request failed: {rfe.Message} (Status: {rfe.Status})");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Unexpected error: {ex.Message}");
            }
        }

        private static bool IsE164(string? phone)
        {
            if (string.IsNullOrWhiteSpace(phone)) return false;
            // Basic E.164: '+' followed by 8-15 digits
            if (!phone.StartsWith('+')) return false;
            for (int i = 1; i < phone.Length; i++)
            {
                if (!char.IsDigit(phone[i])) return false;
            }
            int digits = phone.Length - 1;
            return digits >= 8 && digits <= 15;
        }

        // Simple parser for args: supports "--key value" or "-k value"
        private static string? GetArg(string[] args, string longName, string shortName)
        {
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], longName, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(args[i], shortName, StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 < args.Length)
                    {
                        return args[i + 1];
                    }
                }
            }
            return null;
        }

        // Detect presence of a flag (no value)
        private static bool HasFlag(string[] args, string longName, string shortName)
        {
            foreach (var a in args)
            {
                if (string.Equals(a, longName, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(a, shortName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
