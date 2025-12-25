using ConfigSetterApp.Models;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;

namespace ConfigSetterApp.ViewModels
{
    public class RelayCommand : ICommand
    {
        private readonly Action<object> _execute;
        private readonly Predicate<object> _canExecute;

        public RelayCommand(Action<object> execute, Predicate<object> canExecute = null)
        {
            _execute = execute;
            _canExecute = canExecute;
        }

        public bool CanExecute(object parameter) => _canExecute == null || _canExecute(parameter);
        public void Execute(object parameter) => _execute(parameter);
        public event EventHandler CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }
    }

    public class MainViewModel : INotifyPropertyChanged
    {
        private ConfigSection _selectedSection;
        private string _configPath;

        public ObservableCollection<ConfigSection> Sections { get; set; }

        public string ConfigPath
        {
            get => _configPath;
            set
            {
                _configPath = value;
                OnPropertyChanged();
            }
        }

        public ConfigSection SelectedSection
        {
            get => _selectedSection;
            set
            {
                _selectedSection = value;
                OnPropertyChanged();
            }
        }

        public ICommand SaveCommand { get; }
        public ICommand LoadCommand { get; }

        public MainViewModel()
        {
            Sections = new ObservableCollection<ConfigSection>();
            SaveCommand = new RelayCommand(SaveConfig);
            LoadCommand = new RelayCommand(LoadConfigFromFile);
            
            // Determine path: go up two levels to find configs/camera0_config.ini
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string potentialPath = FindConfigsPath(baseDir);
            
            if (potentialPath != null)
            {
                ConfigPath = Path.Combine(potentialPath, "camera0_config.ini");
                LoadConfig();
            }
        }

        private void LoadConfigFromFile(object obj)
        {
            var openFileDialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "INI files (*.ini)|*.ini|All files (*.*)|*.*",
                Title = "Select Config File"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                ConfigPath = openFileDialog.FileName;
                LoadConfig();
            }
        }

        private string FindConfigsPath(string startPath)
        {
            DirectoryInfo dir = new DirectoryInfo(startPath);
            while (dir != null)
            {
                var configs = dir.GetDirectories("configs");
                if (configs.Length > 0)
                {
                    return configs[0].FullName;
                }
                dir = dir.Parent;
            }
            return null;
        }

        private void LoadConfig()
        {
            if (File.Exists(ConfigPath))
            {
                var loaded = IniParser.Parse(ConfigPath);
                Sections.Clear();
                foreach (var sec in loaded) Sections.Add(sec);

                if (Sections.Count > 0) SelectedSection = Sections[0];
            }
        }

        private void SaveConfig(object obj)
        {
            if (string.IsNullOrEmpty(ConfigPath)) return;

            try
            {
                IniParser.Save(ConfigPath, new List<ConfigSection>(Sections));
                //MessageBox.Show($"Configuration saved to {ConfigPath}", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving configuration: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
