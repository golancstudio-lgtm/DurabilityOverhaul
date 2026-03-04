using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using MCM.Abstractions;
using MCM.Abstractions.Base;
using MCM.Abstractions.GameFeatures;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace DurabilityOverhaul.MCM
{
    /// <summary>
    /// Custom MCM settings format that saves/loads settings as YAML files.
    /// Register in SubModule.OnSubModuleLoad with services.AddSettingsFormat&lt;YamlSettingsFormat&gt;().
    /// Use in your settings class: public override string FormatType =&gt; "durabilityoverhaul_yaml";
    /// </summary>
    internal sealed class YamlSettingsFormat : ISettingsFormat
    {
        private static readonly ISerializer Serializer = new SerializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .Build();

        private static readonly IDeserializer Deserializer = new DeserializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .IgnoreUnmatchedProperties()
            .Build();

        public IEnumerable<string> FormatTypes { get; } = new[] { "durabilityoverhaul_yaml", "durabilityoverhaul_yml" };

        public BaseSettings Load(BaseSettings settings, GameDirectory directory, string filename)
        {
            var fullPath = System.IO.Path.Combine(directory.Path, filename);
            if (!File.Exists(fullPath))
                return settings;

            try
            {
                var yaml = File.ReadAllText(fullPath);
                var data = Deserializer.Deserialize<Dictionary<string, object>>(yaml);
                if (data is null || data.Count == 0)
                    return settings;

                var settingsType = settings.GetType();
                foreach (var definition in settings.GetAllSettingPropertyDefinitions())
                {
                    if (!data.TryGetValue(definition.Id, out var raw) || raw is null)
                        continue;

                    var prop = FindProperty(settingsType, definition.Id);
                    if (prop is null || !prop.CanWrite)
                        continue;

                    try
                    {
                        var value = ConvertValue(raw, prop.PropertyType);
                        if (value is not null)
                            prop.SetValue(settings, value);
                    }
                    catch
                    {
                        // Skip invalid values
                    }
                }

                return settings;
            }
            catch
            {
                return settings;
            }
        }

        public bool Save(BaseSettings settings, GameDirectory directory, string filename)
        {
            var fullPath = System.IO.Path.Combine(directory.Path, filename);
            var dir = System.IO.Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            try
            {
                var data = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                var settingsType = settings.GetType();

                foreach (var definition in settings.GetAllSettingPropertyDefinitions())
                {
                    var prop = FindProperty(settingsType, definition.Id);
                    if (prop is null || !prop.CanRead)
                        continue;

                    try
                    {
                        var value = prop.GetValue(settings);
                        data[definition.Id] = value;
                    }
                    catch
                    {
                        // Skip
                    }
                }

                var yaml = Serializer.Serialize(data);
                File.WriteAllText(fullPath, yaml);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static PropertyInfo? FindProperty(Type type, string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;

            // Exact match
            var prop = type.GetProperty(id, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (prop is not null)
                return prop;

            // Try matching without underscores (e.g. "SomeSetting" for id "Some_Setting")
            var normalized = id.Replace("_", "");
            foreach (var p in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (string.Equals(p.Name.Replace("_", ""), normalized, StringComparison.OrdinalIgnoreCase))
                    return p;
            }

            return null;
        }

        private static object? ConvertValue(object raw, Type targetType)
        {
            if (raw is null)
                return targetType.IsValueType ? Activator.CreateInstance(targetType) : null;

            var sourceType = raw.GetType();
            if (targetType.IsAssignableFrom(sourceType))
                return raw;

            if (targetType == typeof(string))
                return raw.ToString();

            if (targetType == typeof(bool))
            {
                if (raw is bool b) return b;
                if (raw is string s) return bool.TryParse(s, out var v) ? v : null;
                if (raw is long l) return l != 0;
                return null;
            }

            if (targetType == typeof(int))
            {
                if (raw is int i) return i;
                if (raw is long l) return (int)l;
                if (raw is string s) return int.TryParse(s, out var v) ? v : null;
                return Convert.ToInt32(raw);
            }

            if (targetType == typeof(float))
            {
                if (raw is float f) return f;
                if (raw is double d) return (float)d;
                if (raw is long l) return (float)l;
                if (raw is string s) return float.TryParse(s, out var v) ? v : null;
                return Convert.ToSingle(raw);
            }

            if (targetType == typeof(long))
            {
                if (raw is long l) return l;
                if (raw is int i) return (long)i;
                if (raw is string s) return long.TryParse(s, out var v) ? v : null;
                return Convert.ToInt64(raw);
            }

            if (targetType == typeof(double))
            {
                if (raw is double d) return d;
                if (raw is float f) return (double)f;
                if (raw is string s) return double.TryParse(s, out var v) ? v : null;
                return Convert.ToDouble(raw);
            }

            try
            {
                return Convert.ChangeType(raw, targetType);
            }
            catch
            {
                return null;
            }
        }
    }
}
