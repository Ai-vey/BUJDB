using BUJDB.DataBase;
using BUJDB.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Npgsql;

namespace BUJDB.Frames
{
    public partial class СheckPage : Page
    {
        private List<CheckView> _allChecks = new();
        private List<Status> _statuses;

        // Свойство для привязки в XAML
        public List<Status> Statuses => _statuses;

        public СheckPage()
        {
            InitializeComponent();
            DataContext = this; // ← Ключевая строка для привязки Statuses
            Loaded += CheckPage_Loaded;
        }

        private void CheckPage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadChecks();
        }

        private void LoadChecks()
        {
            try
            {
                _statuses = DataBase.DataBase.GetAllStatuses(); // ← Загружаем статусы
                _allChecks = DataBase.DataBase.GetAllCheckViews();
                CheckDG.ItemsSource = _allChecks;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки проверок: {ex.Message}");
            }
        }

        private void SearchCheckTB_TextChanged(object sender, TextChangedEventArgs e)
        {
            string query = SearchCheckTB.Text.Trim().ToLower();
            if (string.IsNullOrEmpty(query))
            {
                CheckDG.ItemsSource = _allChecks;
                return;
            }
            var filtered = _allChecks.Where(c =>
                c.OrderName.ToLower().Contains(query) ||
                c.Device.ToLower().Contains(query) ||
                c.Model.ToLower().Contains(query) ||
                c.Maker.ToLower().Contains(query) ||
                c.SerialNum.ToLower().Contains(query) ||
                c.CheckName.ToLower().Contains(query) ||
                c.StatusName.ToLower().Contains(query) ||
                c.UserName.ToLower().Contains(query)
            ).ToList();
            CheckDG.ItemsSource = filtered;
        }

        private void MethodBtn_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new AddEdit.AddEditMethodPage());
        }

        private void AddCheckBtn_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new AddEdit.AddEditCheckPage());
        }

        private void CheckDG_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (CheckDG.SelectedItem is CheckView check)
            {
                try
                {
                    var checkOrder = DataBase.DataBase.GetCheckOrderById(check.CheckOrderId);
                    NavigationService.Navigate(new AddEdit.AddEditCheckPage(checkOrder));
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки проверки: {ex.Message}");
                }
            }
        }

        private void OpenFolderBtn_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var check = button?.DataContext as CheckView;
            if (check == null) return;
            var folderPath = Path.Combine(@"D:\order", check.OrderFolderName);
            if (Directory.Exists(folderPath))
            {
                Process.Start("explorer.exe", folderPath);
            }
            else
            {
                MessageBox.Show($"Папка заказа не найдена:\n{folderPath}");
            }
        }

        private void CheckDG_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            if (e.Row.DataContext is CheckView check)
            {
                e.Row.Background = GetRowBackground(check);
            }
        }

        private Brush GetRowBackground(CheckView check)
        {
            if (check.StatusId == 1)
                return new SolidColorBrush(Color.FromRgb(230, 255, 230));
            var daysLeft = (check.DatePlanEnd - DateTime.Today).Days;
            if (daysLeft <= 3)
                return new SolidColorBrush(Color.FromRgb(255, 230, 230));
            if (daysLeft <= 7)
                return new SolidColorBrush(Color.FromRgb(255, 255, 230));
            return Brushes.Transparent;
        }

        // ⬇️ ОБРАБОТКА ИЗМЕНЕНИЯ СТАТУСА
        private void CheckDG_RowEditEnding(object sender, DataGridRowEditEndingEventArgs e)
        {
            if (e.Row.Item is CheckView check)
            {
                try
                {
                    // Обновляем статус в БД
                    using var conn = new NpgsqlConnection(DataBase.DataBase.ConnectionString);
                    conn.Open();
                    using var cmd = new NpgsqlCommand(@"
                        UPDATE tab_check_order 
                        SET id_status = @statusId 
                        WHERE id_check_order = @checkId", conn);
                    cmd.Parameters.AddWithValue("statusId", check.StatusId);
                    cmd.Parameters.AddWithValue("checkId", check.CheckOrderId);
                    cmd.ExecuteNonQuery();

                    // Обновляем имя статуса для отображения
                    var status = _statuses.FirstOrDefault(s => s.Id == check.StatusId);
                    check.StatusName = status?.Name ?? "—";

                    // UI обновится автоматически благодаря INotifyPropertyChanged
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка обновления статуса: {ex.Message}");
                }
            }
        }
    }
}