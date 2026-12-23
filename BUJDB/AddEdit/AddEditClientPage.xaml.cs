using BUJDB.DataBase;
using BUJDB.Models;
using BUJDB.Utils;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BUJDB.AddEdit
{
    public partial class AddEditClientPage : Page
    {
        private readonly Client? _client;
        private readonly List<ContactType> _contactTypes;
        private readonly List<UIContact> _uiContacts = new();
        private string _origCompany = "", _origSurname = "", _origName = "", _origPatr = "";

        public AddEditClientPage(Client? client)
        {
            InitializeComponent();
            _client = client;
            _contactTypes = DataBase.DataBase.GetAllContactTypes();

            if (_client != null)
            {
                Title = "Редактирование заявителя";
                CompanyTB.Text = _client.Company;
                CSurnameTB.Text = _client.Surname;
                CNameTB.Text = _client.Name;
                CPatronimycTB.Text = _client.Patronymic;

                foreach (var contact in _client.Contacts)
                {
                    _uiContacts.Add(new UIContact
                    {
                        TypeId = contact.TypeId,
                        TypeName = contact.TypeName,
                        Value = contact.Value
                    });
                }
            }
            else
            {
                Title = "Добавление заявителя";
            }
            SubscribeToChanges();
            RefreshContactTypesInUI();
            RefreshContactsUI();
        }
        private void SubscribeToChanges()
        {
            CompanyTB.LostFocus += (_, _) => LogIfChanged(CompanyTB, ref _origCompany);
            CSurnameTB.LostFocus += (_, _) => LogIfChanged(CSurnameTB, ref _origSurname);
            CNameTB.LostFocus += (_, _) => LogIfChanged(CNameTB, ref _origName);
            CPatronimycTB.LostFocus += (_, _) => LogIfChanged(CPatronimycTB, ref _origPatr);
        }

        private void LogIfChanged(TextBox tb, ref string original)
        {
            if (tb.Text != original)
            {
                AuditLogger.AutoLogChange(tb, original, tb.Text);
                original = tb.Text;
            }
        }
        private void RefreshContactTypesInUI()
        {
            var types = _contactTypes.Select(t => new { Id = t.Id, Name = t.Name }).ToList();
            foreach (var ui in _uiContacts)
            {
                if (ui.ComboBox != null)
                {
                    // Сохраняем текущий выбранный ID
                    var currentId = ui.ComboBox.SelectedValue;
                    ui.ComboBox.ItemsSource = types;
                    ui.ComboBox.SelectedValue = currentId; 
                }
            }
        }

        private void RefreshContactsUI()
        {
            ContactsSP.Children.Clear();
            foreach (var ui in _uiContacts)
            {
                var panel = CreateContactPanel(ui);
                ContactsSP.Children.Add(panel);
            }
        }

        private StackPanel CreateContactPanel(UIContact ui)
        {
            var typeCombo = new ComboBox
            {
                ItemsSource = _contactTypes.Select(t => new { Id = t.Id, Name = t.Name }),
                DisplayMemberPath = "Name",
                SelectedValuePath = "Id",
                SelectedValue = ui.TypeId,
                FontSize = 16,
                Height = 35,
                Width = 300,
                Margin = new Thickness(0, 0, 10, 0)
            };
            ui.ComboBox = typeCombo;

            var valueBox = new TextBox
            {
                Text = ui.Value,
                FontSize = 16,
                Height = 35,
                Width = 300
            };
            ui.TextBox = valueBox;

            var deleteBtn = new Button
            {
                Content = "Удалить",
                FontSize = 16,
                Style = (Style)Application.Current.FindResource("SecondaryButton"),
                Width = 100,
                Height = 35,
                Tag = ui
            };
            deleteBtn.Click += (s, e) =>
            {
                var toRemove = (UIContact)((Button)s).Tag;
                _uiContacts.Remove(toRemove);
                RefreshContactsUI();
            };

            var panel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 5, 0, 5) };
            panel.Children.Add(typeCombo);
            panel.Children.Add(valueBox);
            panel.Children.Add(deleteBtn);
            return panel;
        }

        private void AddContactBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!_contactTypes.Any())
            {
                MessageBox.Show("Сначала добавьте хотя бы один тип контакта.");
                return;
            }

            // Создаём новую панель без перерисовки всего списка
            var newContact = new UIContact
            {
                TypeId = _contactTypes.First().Id,
                Value = ""
            };

            var panel = CreateContactPanel(newContact);
            _uiContacts.Add(newContact);
            ContactsSP.Children.Add(panel); // Добавляем только новую панель
        }

        

        private void AddContactTypeBtn_Click(object sender, RoutedEventArgs e)
        {
            var input = new TextBox { Margin = new Thickness(10), FontSize = 16, Width = 300 };
            var win = new Window
            {
                Title = "Новый тип контакта",
                Content = new StackPanel { Children = { new TextBlock {Margin = new Thickness(10), Text = "Введите название:" }, input } },
                SizeToContent = SizeToContent.WidthAndHeight,
                Owner = Application.Current.MainWindow,
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };
            var okBtn = new Button { Margin = new Thickness(10), Content = "OK"};
            okBtn.Click += (_, _) =>
            {
                if (!string.IsNullOrWhiteSpace(input.Text))
                {
                    DataBase.DataBase.AddContactType(input.Text.Trim());
                    _contactTypes.Clear();
                    _contactTypes.AddRange(DataBase.DataBase.GetAllContactTypes());
                    RefreshContactTypesInUI();
                    win.Close();
                }
            };
            ((StackPanel)win.Content).Children.Add(okBtn);
            win.ShowDialog();
        }

        private void DeleteContactTypeBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!_contactTypes.Any())
            {
                MessageBox.Show("Нет типов для удаления.");
                return;
            }

            var types = _contactTypes.Select(t => new { Id = t.Id, Name = t.Name }).ToList();
            var combo = new ComboBox
            {
                ItemsSource = types,
                DisplayMemberPath = "Name",
                SelectedValuePath = "Id",
                SelectedIndex = 0,
                Width = 300,
                Margin = new Thickness(10)
            };

            var win = new Window
            {
                Title = "Удалить тип контакта",
                Content = new StackPanel { Children = { new TextBlock { Margin = new Thickness(10), Text = "Выберите тип:" }, combo } },
                SizeToContent = SizeToContent.WidthAndHeight,
                Owner = Application.Current.MainWindow,
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };
            var delBtn = new Button { Margin = new Thickness(10), Content = "Удалить", Background = Brushes.Red, Foreground = Brushes.White};
            delBtn.Click += (_, _) =>
            {
                var selectedId = (long)combo.SelectedValue;
                try
                {
                    // Проверка использования — можно добавить запрос к tab_contact_info
                    // Пока просто удалим (в реальности — нужно проверять)
                    using var conn = new NpgsqlConnection(DataBase.DataBase.ConnectionString);
                    conn.Open();
                    using var cmd = new NpgsqlCommand("DELETE FROM tab_type_contact WHERE id_type_contact = @id", conn);
                    cmd.Parameters.AddWithValue("id", selectedId);
                    cmd.ExecuteNonQuery();

                    _contactTypes.RemoveAll(t => t.Id == selectedId);
                    RefreshContactTypesInUI();
                    win.Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления: {ex.Message}");
                }
            };
            ((StackPanel)win.Content).Children.Add(delBtn);
            win.ShowDialog();
        }

        private void SaveClientBtn_Click(object sender, RoutedEventArgs e)
        {
            // Валидация обязательных полей
            if (string.IsNullOrWhiteSpace(CompanyTB.Text))
            {
                MessageBox.Show("Поле 'Организация' обязательно для заполнения.");
                return;
            }
            if (string.IsNullOrWhiteSpace(CSurnameTB.Text))
            {
                MessageBox.Show("Поле 'Фамилия' обязательно для заполнения.");
                return;
            }

            var client = _client ?? new Client();
            client.Company = CompanyTB.Text.Trim();
            client.Surname = CSurnameTB.Text.Trim();
            client.Name = CNameTB.Text.Trim();
            client.Patronymic = CPatronimycTB.Text.Trim();

            // Собираем контакты из UI
            client.Contacts = new List<Contact>();
            foreach (var uiContact in _uiContacts)
            {
                if (uiContact.ComboBox?.SelectedValue != null && !string.IsNullOrWhiteSpace(uiContact.TextBox?.Text))
                {
                    client.Contacts.Add(new Contact
                    {
                        TypeId = (long)uiContact.ComboBox.SelectedValue,
                        Value = uiContact.TextBox.Text.Trim()
                    });
                }
            }

            try
            {
                if (_client != null)
                {
                    // Редактирование существующего клиента
                    DataBase.DataBase.UpdateClient(client);
                    MessageBox.Show("Заявитель успешно обновлён.");
                }
                else
                {
                    // Добавление нового клиента с проверкой на дубликат
                    DataBase.DataBase.AddClient(client);
                    MessageBox.Show("Заявитель успешно добавлен.");
                }

                NavigationService.GoBack();
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("уже существует"))
            {
                MessageBox.Show("Клиент с такими данными (организация и ФИО) уже существует.");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}");
            }
        }

        // Вспомогательный класс для UI
        private class UIContact
        {
            public long TypeId { get; set; }
            public string TypeName { get; set; } = string.Empty;
            public string Value { get; set; } = string.Empty;
            public ComboBox? ComboBox { get; set; }
            public TextBox? TextBox { get; set; }
        }
    }
}