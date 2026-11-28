using System;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace TouchBarSettings.ViewModels
{
    public class SetupWizardViewModel : INotifyPropertyChanged
    {
        private readonly I18n _i18n = new I18n();
        private CultureInfo _currentCulture;

        public SetupWizardViewModel()
        {
            _currentCulture = CultureInfo.CurrentUICulture;
            if (_currentCulture.Name.StartsWith("ru"))
            {
                CurrentLang = "ru";
            }
            else
            {
                CurrentLang = "en";
            }
            RefreshTranslations();
        }

        public string CurrentLang { get; set; }

        // Status properties
        private bool _testModeEnabled;
        private bool _testModeChanging;
        public bool TestModeEnabled
        {
            get => _testModeEnabled;
            set { _testModeEnabled = value; OnPropertyChanged(nameof(TestModeEnabled)); }
        }

        private string _driverStatus = "Checking...";
        public string DriverStatus
        {
            get => _driverStatus;
            set { _driverStatus = value; OnPropertyChanged(nameof(DriverStatus)); }
        }

        private bool _driverInstalled;
        public bool DriverInstalled
        {
            get => _driverInstalled;
            set { _driverInstalled = value; OnPropertyChanged(nameof(DriverInstalled)); }
        }

        private bool _isTouchBarActive;
        public bool IsTouchBarActive
        {
            get => _isTouchBarActive;
            set { _isTouchBarActive = value; OnPropertyChanged(nameof(IsTouchBarActive)); }
        }

        public ICommand SwitchLanguageCommand { get; }
        public ICommand EnableTestModeCommand { get; }
        public ICommand InstallDriverCommand { get; }
        public ICommand CloseCommand { get; }

        public SetupWizardViewModel(MonoLocalContext context) : this()
        {
            // Additional initialization if needed
        }

        public SetupWizardViewModel(IContainer container) : this()
        {
            // Additional initialization if needed
        }

        // Constructor used for design-time data
        public SetupWizardViewModel(bool designTime = true)
        {
            SwitchLanguageCommand = new RelayCommand(SwitchLanguage);
            EnableTestModeCommand = new RelayCommand(async () => await EnableTestMode(), () => !_testModeChanging);
            InstallDriverCommand = new RelayCommand(async () => await InstallDriver(), () => !IsInstalling);
            CloseCommand = new RelayCommand(() => Close());

            CurrentLang = CultureInfo.CurrentUICulture.Name.StartsWith("ru") ? "ru" : "en";
            RefreshTranslations();

            // Start checking status
            _ = InitializeAsync();
        }

        private bool _isInstalling;
        public bool IsInstalling
        {
            get => _isInstalling;
            set { _isInstalling = value; OnPropertyChanged(nameof(IsInstalling)); }
        }

        private string _installProgress = "";
        public string InstallProgress
        {
            get => _installProgress;
            set { _installProgress = value; OnPropertyChanged(nameof(InstallProgress)); }
        }

        private string _windowTitle => CurrentLang == "ru" ? "Мастер первичной настройки" : "Setup Wizard";

        public void RefreshTranslations()
        {
            OnPropertyChanged(nameof(_windowTitle));
            OnPropertyChanged(nameof(TitleTestMode));
            OnPropertyChanged(nameof(DescTestMode));
            OnPropertyChanged(nameof(TitleDriver));
            OnPropertyChanged(nameof(DescDriver));
            OnPropertyChanged(nameof(BtnEnableTestMode));
            OnPropertyChanged(nameof(BtnInstallDriver));
            OnPropertyChanged(nameof(LangEnglish));
            OnPropertyChanged(nameof(LangRussian));
            OnPropertyChanged(nameof(BtnClose));
        }

        public string TitleTestMode => I18n.Get($"TestModeTitle", CurrentLang);
        public string DescTestMode => I18n.Get($"TestModeDesc", CurrentLang);
        public string TitleDriver => I18n.Get($"DriverTitle", CurrentLang);
        public string DescDriver => I18n.Get($"DriverDesc", CurrentLang);
        public string BtnEnableTestMode => I18n.Get($"EnableTestModeBtn", CurrentLang);
        public string BtnInstallDriver => I18n.Get($"InstallDriverBtn", CurrentLang);
        public string LangEnglish => I18n.Get($"LangEnglish", CurrentLang);
        public string LangRussian => I18n.Get($"LangRussian", CurrentLang);
        public string BtnClose => I18n.Get($"BtnClose", CurrentLang);

        private async Task InitializeAsync()
        {
            await CheckTestModeAsync();
            await CheckDriverStatusAsync();
        }

        private async Task CheckTestModeAsync()
        {
            var isEnabled = await Task.Run(() =>
            {
                try
                {
                    var regOptions = (Microsoft.Win32.Registry.GetValue(
                        @"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control",
                        "SystemStartOptions", null) ?? "") as string;
                    return regOptions?.Contains("TESTSIGNING") ?? false;
                }
                catch
                {
                    return false;
                }
            });

            TestModeEnabled = isEnabled;
        }

        private async Task CheckDriverStatusAsync()
        {
            var isInstalled = await Task.Run(() =>
            {
                try
                {
                    using var service = System.Management.ManagementObjectSearcher
                        .GetInstances("Win32_Service", "Name='DFRDisplayKm'");
                    return service.Count > 0;
                }
                catch
                {
                    return false;
                }
            });

            DriverInstalled = isInstalled;

            if (!isInstalled)
            {
                DriverStatus = I18n.Get("DriverNotInstalled", CurrentLang);
            }
            else
            {
                DriverStatus = I18n.Get("DriverInstalled", CurrentLang);
            }
        }

        private void SwitchLanguage()
        {
            CurrentLang = CurrentLang == "ru" ? "en" : "ru";
            RefreshTranslations();
        }

        private async Task EnableTestMode()
        {
            _testModeChanging = true;
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "bcdedit.exe",
                    Arguments = "/set testsigning on",
                    Verb = "runas",
                    UseShellExecute = true
                };
                Process.Start(psi)?.WaitForExit(2000);

                TestModeEnabled = true;
                MessageBox.Show(I18n.Get("TestModeRebootMsg", CurrentLang),
                    I18n.Get("Info", CurrentLang), MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, I18n.Get("Error", CurrentLang), MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _testModeChanging = false;
                ((RelayCommand)EnableTestModeCommand).RaiseCanExecuteChanged();
            }
        }

        private async Task InstallDriver()
        {
            IsInstalling = true;
            InstallProgress = "";

            try
            {
                string appDir = AppDomain.CurrentDomain.BaseDirectory;
                string managerPs1 = Path.Combine(appDir, "Driver", "Manager.ps1");

                if (!File.Exists(managerPs1))
                {
                    MessageBox.Show(I18n.Get("ManagerNotFound", CurrentLang),
                        I18n.Get("Error", CurrentLang), MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                InstallProgress = I18n.Get("InstallingCert", CurrentLang) + "...";
                await Task.Delay(500);

                var psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = $"-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"{managerPs1}\" install",
                    WorkingDirectory = appDir,
                    UseShellExecute = true
                };

                Process proc = null;
                bool finished = false;

                try
                {
                    proc = Process.Start(psi);
                    await proc.WaitForExitAsync();
                    finished = true;
                }
                catch
                {
                    finished = true;
                }

                if (finished && proc?.ExitCode == 0)
                {
                    InstallProgress = I18n.Get("InstallSuccess", CurrentLang);
                    DriverInstalled = true;
                    DriverStatus = I18n.Get("DriverInstalled", CurrentLang);

                    MessageBox.Show(I18n.Get("DeviceRebootMsg", CurrentLang),
                        I18n.Get("Info", CurrentLang), MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    InstallProgress = I18n.Get("InstallFailed", CurrentLang);
                    MessageBox.Show(I18n.Get("InstallFailedDetails", CurrentLang),
                        I18n.Get("Error", CurrentLang), MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                InstallProgress = I18n.Get("InstallFailed", CurrentLang);
                MessageBox.Show(ex.Message, I18n.Get("Error", CurrentLang), MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsInstalling = false;
            }
        }

        private void Close()
        {
            var result = MessageBox.Show(I18n.Get("CloseSetupPrompt", CurrentLang),
                I18n.Get("Confirm", CurrentLang), MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                Application.Current.Shutdown();
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class RelayCommand : ICommand
    {
        private readonly Action _execute;
        private readonly Func<bool> _canExecute;

        public RelayCommand(Action execute, Func<bool> canExecute = null)
        {
            _execute = execute;
            _canExecute = canExecute;
        }

        public event EventHandler CanExecuteChanged;
        public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        public bool CanExecute(object parameter) => _canExecute?.Invoke() ?? true;
        public void Execute(object parameter) => _execute();
    }
}