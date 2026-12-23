using BUJDB.DataBase;
using BUJDB.Models;
using BUJDB.Utils;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BUJDB.AddEdit
{
    public partial class AddEditUserPage : Page
    {
        private readonly User? _user;
        private readonly bool _isCurrentUser; // ← флаг: редактируем себя?
        private readonly Dictionary<string, string> _originalValues = new();

        public AddEditUserPage(User? user)
        {
            InitializeComponent();
            _user = user;
            // Проверяем, это текущий пользователь?
            _isCurrentUser = user != null && user.Id == MainWindow.CurrentUserId;

            if (_user != null)
            {
                Title = "Редактирование пользователя";
                SurnameTB.Text = _user.Surname;
                NameTB.Text = _user.Name;
                PatronomicTB.Text = _user.Patronymic;
                LoginTB.Text = _user.Login;

                // ⬇️ Показываем пароль ТОЛЬКО если это свой аккаунт
                PasswordTB.Text = _isCurrentUser ? _user.Password : "••••••••";
                PasswordTB.IsReadOnly = !_isCurrentUser; // нельзя редактировать чужой пароль
            }
            else
            {
                Title = "Добавление пользователя";
                PasswordTB.IsReadOnly = false;
            }

            SubscribeToChanges();
        }

        private void SubscribeToChanges()
        {
            SurnameTB.LostFocus += OnFieldLostFocus;
            NameTB.LostFocus += OnFieldLostFocus;
            PatronomicTB.LostFocus += OnFieldLostFocus;
            LoginTB.LostFocus += OnFieldLostFocus;
            PasswordTB.LostFocus += OnFieldLostFocus;
        }

        private void OnFieldLostFocus(object sender, RoutedEventArgs e)
        {
            if (sender is TextBox tb)
            {
                string fieldName = tb.Tag?.ToString() ?? tb.Name;
                string oldValue = _originalValues.GetValueOrDefault(fieldName, "");
                string newValue = tb.Text;

                // Для пароля — не логируем значение, если это не свой аккаунт
                if (fieldName == "Password" && !_isCurrentUser)
                    return;

                // Логируем только при реальном изменении
                if (oldValue != newValue)
                {
                    AuditLogger.AutoLogChange(tb, oldValue, newValue);
                    _originalValues[fieldName] = newValue; // обновляем базовое значение
                }
            }
        }

        private void SaveBtn_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(SurnameTB.Text) ||
                string.IsNullOrWhiteSpace(NameTB.Text) ||
                string.IsNullOrWhiteSpace(LoginTB.Text))
            {
                MessageBox.Show("Заполните обязательные поля: Фамилия, Имя, Логин.");
                return;
            }

            // Если редактируем НЕ себя — пароль не меняем
            string passwordToSave = _user?.Password ?? string.Empty;
            if (_isCurrentUser || _user == null)
            {
                if (string.IsNullOrWhiteSpace(PasswordTB.Text))
                {
                    MessageBox.Show("Пароль обязателен.");
                    return;
                }
                passwordToSave = PasswordTB.Text.Trim();
            }

            var user = _user ?? new User();
            user.Surname = SurnameTB.Text.Trim();
            user.Name = NameTB.Text.Trim();
            user.Patronymic = PatronomicTB.Text.Trim();
            user.Login = LoginTB.Text.Trim();
            user.Password = passwordToSave;

            try
            {
                if (_user != null)
                {
                    // Если редактируем не себя — не обновляем пароль
                    if (!_isCurrentUser)
                    {
                        // Восстанавливаем старый пароль перед обновлением
                        user.Password = _user.Password;
                    }
                    DataBase.DataBase.UpdateUser(user);
                    MessageBox.Show("Пользователь успешно обновлён.");
                }
                else
                {
                    DataBase.DataBase.AddUser(user);
                    MessageBox.Show("Пользователь успешно добавлен.");
                }
                NavigationService.GoBack();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }
    }
}