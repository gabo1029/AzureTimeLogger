using System.Windows;
using AzureLogger.Logics;

namespace AzureLogger.UI
{
    public partial class TokenInputWindow : Window
    {
        public TokenInputWindow()
        {
            InitializeComponent();
        }
        private void SavePat_Click(object sender, RoutedEventArgs e)
        {
            var pat = PatInputBox.Password;

            if (string.IsNullOrWhiteSpace(pat))
            {
                MessageBox.Show("The token cannot be empty.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            SecureStorage.SavePat(pat);
            MessageBox.Show("Token saved!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            Close();
        }
    }
}