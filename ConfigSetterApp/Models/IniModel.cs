using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ConfigSetterApp.Models
{
    // Implementation of INotifyPropertyChanged for data binding
    public class ConfigItem : INotifyPropertyChanged
    {
        private string _value;
        private string _description;

        public string Key { get; set; }

        public string Value
        {
            get => _value;
            set
            {
                if (_value != value)
                {
                    _value = value;
                    OnPropertyChanged();
                }
            }
        }

        public string Description
        {
            get => _description;
            set
            {
                if (_description != value)
                {
                    _description = value;
                    OnPropertyChanged();
                }
            }
        }

        public ConfigItem(string key, string value, string description = "")
        {
            Key = key;
            Value = value;
            Description = description;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class ConfigSection
    {
        public string Name { get; set; }
        public ObservableCollection<ConfigItem> Items { get; set; } = new ObservableCollection<ConfigItem>();

        public ConfigSection(string name)
        {
            Name = name;
        }
    }

    public static class IniParser
    {
        public static List<ConfigSection> Parse(string filePath)
        {
            var sections = new List<ConfigSection>();
            if (!File.Exists(filePath)) return sections;

            var lines = File.ReadAllLines(filePath);
            ConfigSection currentSection = null;
            
            // Temporary storage to pair descriptions: Key -> (Value, LineIndex)
            // But preserving order is important.
            // Approach: Read all lines.
            // If [Section], create new section.
            // If Key=Value, add to section. check if it ends with _Description.
            
            // Re-think: The requirement is "Key_Description=Text".
            // So we can parse raw items first, then link them.
            
            var rawItems = new List<(string Key, string Value, int LineIndex)>();
            
            foreach (var line in lines)
            {
                string trimmed = line.Trim();
                if (string.IsNullOrWhiteSpace(trimmed)) continue;
                if (trimmed.StartsWith(";") || trimmed.StartsWith("#")) continue; // Comments

                if (trimmed.StartsWith("[") && trimmed.EndsWith("]"))
                {
                    currentSection = new ConfigSection(trimmed.Substring(1, trimmed.Length - 2));
                    sections.Add(currentSection);
                }
                else if (currentSection != null && trimmed.Contains("="))
                {
                    int index = trimmed.IndexOf('=');
                    string key = trimmed.Substring(0, index).Trim();
                    string value = trimmed.Substring(index + 1).Trim();
                    
                    // Add to current section
                    // We will identify descriptions later or on the fly?
                    // Let's add everything as items first, then consolidate.
                    currentSection.Items.Add(new ConfigItem(key, value));
                }
            }

            // Consolidate Descriptions
            foreach (var section in sections)
            {
                var itemsToRemove = new List<ConfigItem>();
                var itemsMap = section.Items.ToDictionary(x => x.Key, x => x);

                foreach (var item in section.Items)
                {
                    if (item.Key.EndsWith("_Description"))
                    {
                        string targetKey = item.Key.Substring(0, item.Key.Length - "_Description".Length);
                        if (itemsMap.ContainsKey(targetKey))
                        {
                            itemsMap[targetKey].Description = item.Value;
                            itemsToRemove.Add(item);
                        }
                    }
                }

                foreach (var item in itemsToRemove)
                {
                    section.Items.Remove(item);
                }
            }

            return sections;
        }

        public static void Save(string filePath, List<ConfigSection> sections)
        {
            var sb = new StringBuilder();

            foreach (var section in sections)
            {
                sb.AppendLine($"[{section.Name}]");
                foreach (var item in section.Items)
                {
                    sb.AppendLine($"{item.Key}={item.Value}");
                    if (!string.IsNullOrEmpty(item.Description))
                    {
                        sb.AppendLine($"{item.Key}_Description={item.Description}");
                    }
                    sb.AppendLine(); // Add a blank line for readability
                }
                sb.AppendLine();
            }

            File.WriteAllText(filePath, sb.ToString());
        }
    }
}
