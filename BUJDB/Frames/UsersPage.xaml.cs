using BUJDB.DataBase;
using BUJDB.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace BUJDB.Frames
{
    public partial class UsersPage : Page
    {
        private List<User> _allUsers = new();
        private bool _showDeleted = false;

        public UsersPage()
        {
            InitializeComponent();
            Loaded += UsersPage_Loaded;
        }

        private void UsersPage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadUsers();
        }

        private void LoadUsers()
        {
            try
            {
                _allUsers = DataBase.DataBase.GetAllUsers(includeDeleted: true); // загружаем всех
                FilterUsers();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки: {ex.Message}");
            }
        }

        private void FilterUsers()
        {
            var filtered = _allUsers.Where(u => _showDeleted || !u.IsDeleted).ToList();
            string query = SearchUsersTB.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(query))
            {
                filtered = filtered.Where(u =>
                    u.Surname.ToLower().Contains(query) ||
                    u.Name.ToLower().Contains(query) ||
                    u.Patronymic.ToLower().Contains(query) ||
                    u.Login.ToLower().Contains(query)).ToList();
            }
            UsersDG.ItemsSource = filtered;
        }

        private void SearchUsersTB_TextChanged(object sender, TextChangedEventArgs e)
        {
            FilterUsers();
        }

        private void ShowDeletedCB_Checked(object sender, RoutedEventArgs e)
        {
            _showDeleted = ShowDeletedCB.IsChecked == true;
            FilterUsers();
        }

        private void AddUserBtn_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new AddEdit.AddEditUserPage(null));
        }

        private void UsersDG_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (UsersDG.SelectedItem is User user)
            {
                NavigationService.Navigate(new AddEdit.AddEditUserPage(user));
            }
        }

        private void DeleteUserBtn_Click(object sender, RoutedEventArgs e)
        {
            if (UsersDG.SelectedItem is not User selectedUser)
            {
                MessageBox.Show("Выберите пользователя.");
                return;
            }

            try
            {
                if (selectedUser.IsDeleted)
                {
                    // Восстановление
                    DataBase.DataBase.RestoreUser(selectedUser.Id);
                    selectedUser.IsDeleted = false;
                    MessageBox.Show("Пользователь восстановлен.");
                }
                else
                {
                    // Мягкое удаление
                    if (selectedUser.Id == MainWindow.CurrentUserId)
                    {
                        MessageBox.Show("Нельзя удалить себя.");
                        return;
                    }
                    DataBase.DataBase.SoftDeleteUser(selectedUser.Id);
                    selectedUser.IsDeleted = true;
                    MessageBox.Show("Пользователь помечен как удалённый.");
                }
                FilterUsers(); // обновляем отображение
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }
    }
}