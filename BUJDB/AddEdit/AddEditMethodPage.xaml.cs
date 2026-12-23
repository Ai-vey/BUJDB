using BUJDB.DataBase;
using BUJDB.Models;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace BUJDB.AddEdit
{
    public partial class AddEditMethodPage : Page
    {
        private List<CheckMethod> _methods = new();

        public AddEditMethodPage()
        {
            InitializeComponent();
            LoadMethods();
        }

        private void LoadMethods()
        {
            try
            {
                _methods = DataBase.DataBase.GetAllCheckMethods();
                ExperimentsDG.ItemsSource = _methods;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки методик: {ex.Message}");
            }
        }

        private void AddMethodBtn_Click(object sender, RoutedEventArgs e)
        {
            var input = new TextBox { Margin = new Thickness(10), Width = 400, FontSize = 16 };
            var win = new Window
            {
                Title = "Новая методика",
                Content = new StackPanel { Children = { new TextBlock { Margin = new Thickness(10), Text = "Название:" }, input } },
                SizeToContent = SizeToContent.WidthAndHeight,
                Owner = Application.Current.MainWindow,
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };
            var ok = new Button { Margin = new Thickness(10), Content = "Сохранить", Style = (Style)Application.Current.FindResource("AccentButton") };
            ok.Click += (_, _) =>
            {
                if (!string.IsNullOrWhiteSpace(input.Text))
                {
                    try
                    {
                        DataBase.DataBase.AddCheckMethod(input.Text.Trim());
                        LoadMethods(); // Автообновление
                        win.Close();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка: {ex.Message}");
                    }
                }
                else
                {
                    MessageBox.Show("Введите название методики.");
                }
            };
            ((StackPanel)win.Content).Children.Add(ok);
            win.ShowDialog();
        }

        private void EditExperimentBtn_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var method = button?.DataContext as CheckMethod;
            if (method == null) return;

            var input = new TextBox { Margin = new Thickness(10), Text = method.Name, Width = 400, FontSize = 16 };
            var win = new Window
            {
                Title = "Редактирование методики",
                Content = new StackPanel { Children = { new TextBlock { Margin = new Thickness(10), Text = "Название:" }, input } },
                SizeToContent = SizeToContent.WidthAndHeight,
                Owner = Application.Current.MainWindow,
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };
            var ok = new Button { Margin = new Thickness(10), Content = "Сохранить", Style = (Style)Application.Current.FindResource("AccentButton") };
            ok.Click += (_, _) =>
            {
                if (!string.IsNullOrWhiteSpace(input.Text))
                {
                    try
                    {
                        DataBase.DataBase.UpdateCheckMethod(method.Id, input.Text.Trim());
                        LoadMethods();
                        win.Close();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка: {ex.Message}");
                    }
                }
            };
            ((StackPanel)win.Content).Children.Add(ok);
            win.ShowDialog();
        }

        private void DeleteExperimentBtn_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var method = button?.DataContext as CheckMethod;
            if (method == null) return;

            var result = MessageBox.Show(
                $"Удалить методику \"{method.Name}\"?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    DataBase.DataBase.DeleteCheckMethod(method.Id);
                    LoadMethods();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления: {ex.Message}");
                }
            }
        }
    }
}