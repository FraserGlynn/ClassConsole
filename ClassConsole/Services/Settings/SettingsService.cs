using Serilog;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace ClassConsole.Services.Settings
{
    public class SettingsService : ISettingsService
    {
        private static readonly ILogger _logger = Log.ForContext<SettingsService>();

        // Used for settings.json, which must never contain secrets
        private static readonly JsonSerializerOptions _fileJsonOptions = new()
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() },
            TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { LeaveOutSecretProperties } }
        };

        // Used in memory only, for copying and comparing settings, so secrets are included
        private static readonly JsonSerializerOptions _copyJsonOptions = new()
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly ISecretStore _secretStore;
        private readonly string _filePath;
        private readonly List<PropertyInfo> _secretProperties;

        private UserSettings _current;

        public IUserSettings Current => _current;

        public event EventHandler? SettingsChanged;

        public SettingsService(ISecretStore secretStore) : this(secretStore, ApplicationPaths.SettingsFile)
        {
        }

        public SettingsService(ISecretStore secretStore, string filePath)
        {
            _secretStore = secretStore;
            _filePath = filePath;
            _secretProperties = FindSecretProperties();

            _current = LoadFile();
            LoadSecrets(_current);
        }

        public void Update(Action<UserSettings> change)
        {
            UserSettings updated = CreateCopy(_current);
            change(updated);

            if (AreTheSame(updated, _current))
            {
                return;
            }

            // Secrets are saved first because they're the most likely to fail, for example if one is too large
            SaveSecrets(updated, _current);
            SaveFile(updated);

            _current = updated;
            SettingsChanged?.Invoke(this, EventArgs.Empty);
        }

        private static List<PropertyInfo> FindSecretProperties()
        {
            List<PropertyInfo> secretProperties = typeof(UserSettings).GetProperties()
                .Where(property => property.GetCustomAttribute<SecretAttribute>() != null)
                .ToList();

            foreach (PropertyInfo property in secretProperties)
            {
                if (property.PropertyType != typeof(string))
                {
                    throw new InvalidOperationException($"UserSettings.{property.Name} is marked [Secret] but isn't a string. Only strings can be secret.");
                }
            }

            return secretProperties;
        }

        private static void LeaveOutSecretProperties(JsonTypeInfo typeInfo)
        {
            if (typeInfo.Type != typeof(UserSettings))
            {
                return;
            }

            foreach (JsonPropertyInfo property in typeInfo.Properties.ToList())
            {
                if (property.AttributeProvider?.IsDefined(typeof(SecretAttribute), inherit: true) == true)
                {
                    typeInfo.Properties.Remove(property);
                }
            }
        }

        private static UserSettings CreateCopy(UserSettings settings)
        {
            string json = JsonSerializer.Serialize(settings, _copyJsonOptions);
            return JsonSerializer.Deserialize<UserSettings>(json, _copyJsonOptions)!;
        }

        private static bool AreTheSame(UserSettings first, UserSettings second)
        {
            return JsonSerializer.Serialize(first, _copyJsonOptions) == JsonSerializer.Serialize(second, _copyJsonOptions);
        }

        private void LoadSecrets(UserSettings settings)
        {
            foreach (PropertyInfo property in _secretProperties)
            {
                string value = _secretStore.Get(property.Name) ?? string.Empty;
                property.SetValue(settings, value);
            }
        }

        private void SaveSecrets(UserSettings updated, UserSettings previous)
        {
            foreach (PropertyInfo property in _secretProperties)
            {
                string updatedValue = (string?)property.GetValue(updated) ?? string.Empty;
                string previousValue = (string?)property.GetValue(previous) ?? string.Empty;

                if (updatedValue == previousValue)
                {
                    continue;
                }

                if (updatedValue == string.Empty)
                {
                    _secretStore.Delete(property.Name);
                }
                else
                {
                    _secretStore.Set(property.Name, updatedValue);
                }
            }
        }

        private UserSettings LoadFile()
        {
            if (File.Exists(_filePath) == false)
            {
                return new UserSettings();
            }

            try
            {
                string json = File.ReadAllText(_filePath);
                UserSettings? settings = JsonSerializer.Deserialize<UserSettings>(json, _fileJsonOptions);
                return settings ?? new UserSettings();
            }
            catch (JsonException ex)
            {
                // Keep the damaged file so it can be looked at, and carry on with the defaults rather than
                // stopping the app from opening
                string backupFilePath = _filePath + ".broken";
                _logger.Error(ex, "The settings file at {FilePath} couldn't be read. It has been copied to {BackupFilePath} and the default settings are being used.", _filePath, backupFilePath);
                File.Copy(_filePath, backupFilePath, overwrite: true);
                return new UserSettings();
            }
        }

        private void SaveFile(UserSettings settings)
        {
            string? folder = Path.GetDirectoryName(_filePath);
            if (folder != null)
            {
                Directory.CreateDirectory(folder);
            }

            // Write to a temporary file first, so a crash part way through can't leave a half-written settings file
            string temporaryFilePath = _filePath + ".tmp";
            File.WriteAllText(temporaryFilePath, JsonSerializer.Serialize(settings, _fileJsonOptions));
            File.Move(temporaryFilePath, _filePath, overwrite: true);
        }
    }
}
