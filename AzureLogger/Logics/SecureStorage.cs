using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows;

namespace AzureLogger.Logics
{
    public static class SecureStorage
    {
        private static readonly string PatFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "LoggingSystem",
            "pat.dat");

        public static void SavePat(string pat)
        {
            byte[] encryptedPat = ProtectedData.Protect(
                Encoding.UTF8.GetBytes(pat),
                null,
                DataProtectionScope.CurrentUser);

            Directory.CreateDirectory(Path.GetDirectoryName(PatFilePath));
            File.WriteAllBytes(PatFilePath, encryptedPat);
        }

        public static string LoadPat()
        {
                if (!File.Exists(PatFilePath))
                {
                    MessageBox.Show($"PAT file not found at: {PatFilePath}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }

                byte[] encryptedPat = File.ReadAllBytes(PatFilePath);
                byte[] decryptedPat = ProtectedData.Unprotect(
                    encryptedPat,
                    null,
                    DataProtectionScope.CurrentUser);

                return Encoding.UTF8.GetString(decryptedPat);
        }
    }
}
