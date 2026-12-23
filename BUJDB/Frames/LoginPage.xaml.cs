using BUJDB.DataBase;
using BUJDB.Models;
using System.Windows;
using System.Windows.Controls;

namespace BUJDB.Frames
{
    public partial class LoginPage : Page
    {
        public static string CurrentUserLogin { get; private set; }
        public LoginPage()
        {
            InitializeComponent();
        }

        private void LoginBtn_Click(object sender, RoutedEventArgs e)
        {
            var login = LoginTB.Text.Trim();
            var password = PasswordPB.Password.Trim();
            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Введите логин и пароль.");
                return;
            }
            try
            {
                var user = DataBase.DataBase.AuthenticateUser(login, password);
                if (user != null)
                {
                    CurrentUserLogin = user.Login;
                    string initials = $"{user.Name[..1]}.{user.Patronymic[..1]}.".ToUpper();
                    string displayName = $"{user.Surname} {initials}";
                    // Передаём ID пользователя
                    if (Application.Current.MainWindow is MainWindow mainWindow)
                    {
                        mainWindow.SetCurrentUser(displayName,user.Id, user.Login);
                    }
                    NavigationService.Navigate(new MainPage());
                }
                else
                {
                    MessageBox.Show("Неверный логин или пароль.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка входа: {ex.Message}");
            }
        }
    }
}