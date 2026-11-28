using System;
using System.Text.Json;

namespace ClassConsole.Services.Google
{
    public class ServiceAccountKey
    {
        private const string PrivateKeyStart = "-----BEGIN PRIVATE KEY-----";
        private const string PrivateKeyEnd = "-----END PRIVATE KEY-----";

        public string ClientEmail { get; }
        public string PrivateKey { get; }

        private ServiceAccountKey(string clientEmail, string privateKey)
        {
            ClientEmail = clientEmail;
            PrivateKey = privateKey;
        }

        /// <summary>
        /// Returns null if it isn't a service account key.
        /// </summary>
        public static ServiceAccountKey? TryRead(string json)
        {
            try
            {
                using (JsonDocument document = JsonDocument.Parse(json))
                {
                    JsonElement root = document.RootElement;

                    string? type = GetString(root, "type");
                    string? clientEmail = GetString(root, "client_email");
                    string? privateKey = GetString(root, "private_key");

                    if (type != "service_account" || string.IsNullOrWhiteSpace(clientEmail) || string.IsNullOrWhiteSpace(privateKey))
                    {
                        return null;
                    }

                    return new ServiceAccountKey(clientEmail, privateKey);
                }
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>
        /// Tidies up a private key that's been pasted in. Returns null if it isn't one.
        /// </summary>
        public static string? TryReadPrivateKey(string text)
        {
            // Keys copied straight out of the JSON file have "\n" written out instead of new lines
            string privateKey = text.Trim().Replace("\\n", "\n");

            if (privateKey.StartsWith(PrivateKeyStart, StringComparison.Ordinal) == false || privateKey.Contains(PrivateKeyEnd, StringComparison.Ordinal) == false)
            {
                return null;
            }

            return privateKey + "\n";
        }

        private static string? GetString(JsonElement element, string propertyName)
        {
            if (element.ValueKind == JsonValueKind.Object
                && element.TryGetProperty(propertyName, out JsonElement value)
                && value.ValueKind == JsonValueKind.String)
            {
                return value.GetString();
            }

            return null;
        }
    }
}
