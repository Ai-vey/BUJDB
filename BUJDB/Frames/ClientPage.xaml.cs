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
    public partial class ClientPage : Page
    {
        private List<Client> _allClients = new();

        public ClientPage()
        {
            InitializeComponent();
            Loaded += ClientPage_Loaded;
        }

        private void ClientPage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadClients();
        }

        private void LoadClients()
        {
            try
            {
                _allClients = DataBase.DataBase.GetAllClients();
                ClientsDG.ItemsSource = _allClients;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }

        private void SearchClientsTB_TextChanged(object sender, TextChangedEventArgs e)
        {
            string q = SearchClientsTB.Text.Trim().ToLower();
            var src = string.IsNullOrEmpty(q)
                ? _allClients
                : _allClients.Where(c =>
                    c.Company.ToLower().Contains(q) ||
                    c.Surname.ToLower().Contains(q) ||
                    c.Name.ToLower().Contains(q)).ToList();
            ClientsDG.ItemsSource = src;
        }

        private void AddClientBtn_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new AddEdit.AddEditClientPage(null));
        }

        private void ClientsDG_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (ClientsDG.SelectedItem is Client client)
            {
                NavigationService.Navigate(new AddEdit.AddEditClientPage(client));
            }
        }

        private void DeleteClientBtn_Click(object sender, RoutedEventArgs e)
        {
            if (ClientsDG.SelectedItem is Client client)
            {
                var result = MessageBox.Show(
                    $"Удалить заявителя \"{client.Company}\"?",
                    "Подтверждение",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        DataBase.DataBase.DeleteClient(client.Id);
                        LoadClients(); // обновить список
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка удаления: {ex.Message}");
                    }
                }
            }
        }
    }
}