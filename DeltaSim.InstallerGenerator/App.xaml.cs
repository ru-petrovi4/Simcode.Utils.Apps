using Microsoft.Win32;
using Ssz.Utils.Wpf.WpfMessageBox;
using Ssz.WindowsAPICodePack.Dialogs;
using System.Configuration;
using System.Data;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace DeltaSim.InstallerGenerator
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private void OnStartup(object sender, StartupEventArgs e)
        {
            string subKey = @"Directory_" + Directory.GetCurrentDirectory().Replace(@"\", @"_");

            using (var dialog = new CommonOpenFileDialog())
            {
                dialog.IsFolderPicker = true;
                dialog.Title = "Path to input";
                dialog.InitialDirectory = GetValue(subKey, "InputPath");                

                if (String.IsNullOrEmpty(dialog.InitialDirectory))
                {
                    dialog.InitialDirectory = Directory.GetCurrentDirectory();
                }

                CommonFileDialogResult result = dialog.ShowDialog();

                if (result != CommonFileDialogResult.Ok) return;

                SetValue(subKey, "InputPath", dialog.FileName);

                ProcessDirectory(dialog.FileName);
            }
        }

        private void ProcessDirectory(string fileName)
        {
            
        }

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {            
            WpfMessageBox.Show(null, "Unhandled Exception" + "\n\n" + e.Exception.Message, "Error",
                        WpfMessageBoxButton.OK,
                        MessageBoxImage.Error, WpfMessageBoxResult.OK);

            e.Handled = true;
        }

        private static RegistryKey? GetOrCreateSimcodeDeltaSimOperatorDsProjectRegistryKey(string subKey)
        {
            RegistryKey? sk = null;
            try
            {
                sk = Registry.CurrentUser.CreateSubKey(Simcode_DeltaSim_InstallerGenerator_SubKeyString);
            }
            catch (Exception)
            {
            }

            if (sk is null) return null;

            RegistryKey? sk2 = null;
            try
            {
                sk2 =
                    Registry.CurrentUser.CreateSubKey(Simcode_DeltaSim_InstallerGenerator_SubKeyString + @"\" +
                                                      subKey);
            }
            catch (Exception)
            {
            }

            return sk2;
        }


        public static string? GetValue(string subKey, string key)
        {            
            try
            {
                var sk =
                    GetOrCreateSimcodeDeltaSimOperatorDsProjectRegistryKey(subKey);

                if (sk is null) return null;

                return (string)(sk.GetValue(key, null) ?? "");
            }
            catch
            {                
                return null;
            }
        }

        public static void SetValue(string subKey, string key, string value)
        {
            try
            {
                var sk = GetOrCreateSimcodeDeltaSimOperatorDsProjectRegistryKey(subKey);

                if (sk is null) return;

                sk.SetValue(key, value, RegistryValueKind.String);
            }
            catch
            {                
            }
        }

        public const string Simcode_DeltaSim_InstallerGenerator_SubKeyString = @"SOFTWARE\Simcode\DeltaSim.InstallerGenerator";
    }

}
