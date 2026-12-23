using BUJDB.DataBase;
using BUJDB.Models;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace BUJDB.Frames
{
    public partial class OrderPage : Page
    {
        private List<Order> _allOrders = new();
        private List<StatusOrder> _statuses;

        // Свойство для привязки в XAML
        public List<StatusOrder> Statuses => _statuses;

        public OrderPage()
        {
            InitializeComponent();
            DataContext = this;
            Loaded += OrderPage_Loaded;
        }

        private void OrderPage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadOrders();
        }

        private void LoadOrders()
        {
            try
            {
                _statuses = DataBase.DataBase.GetAllStatusOrders();
                _allOrders = DataBase.DataBase.GetAllOrders();

                // Обновляем StatusName для каждого заказа
                foreach (var order in _allOrders)
                {
                    order.UpdateStatusName(_statuses);
                }

                OrdersDG.ItemsSource = _allOrders;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки заявок: {ex.Message}");
            }
        }

        private void SearchOrdersTB_TextChanged(object sender, TextChangedEventArgs e)
        {
            string query = SearchOrdersTB.Text.Trim().ToLower();
            if (string.IsNullOrEmpty(query))
            {
                OrdersDG.ItemsSource = _allOrders;
                return;
            }
            var filtered = _allOrders.Where(o =>
                o.Name.ToLower().Contains(query) ||
                o.ClientCompany.ToString().Contains(query) ||
                o.DateOpen.ToString("dd.MM.yyyy").Contains(query) ||
                o.DatePlanEnd.ToString("dd.MM.yyyy").Contains(query) ||
                o.StatusName.ToString().Contains(query)
            ).ToList();
            OrdersDG.ItemsSource = filtered;
        }

        private void AddOrderBtn_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new AddEdit.AddEditOrderPage(null));
        }

        private void OrdersDG_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (OrdersDG.SelectedItem is Order order)
            {
                NavigationService.Navigate(new AddEdit.AddEditOrderPage(order));
            }
        }

        private void OrdersDG_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            if (e.Row.DataContext is Order order)
            {
                e.Row.Background = GetRowBackground(order);
            }
        }

        private Brush GetRowBackground(Order order)
        {
            if (order.StatusId == 1)
                return new SolidColorBrush(Color.FromRgb(230, 255, 230));
            var daysLeft = (order.DatePlanEnd - DateTime.Today).Days;
            if (daysLeft <= 3)
                return new SolidColorBrush(Color.FromRgb(255, 230, 230));
            if (daysLeft <= 7)
                return new SolidColorBrush(Color.FromRgb(255, 255, 230));
            return Brushes.Transparent;
        }

        // ⬇️ ОБРАБОТКА ЗАВЕРШЕНИЯ РЕДАКТИРОВАНИЯ СТРОКИ → СОХРАНЕНИЕ СТАТУСА
        private void OrdersDG_RowEditEnding(object sender, DataGridRowEditEndingEventArgs e)
        {
            if (e.Row.Item is Order order)
            {
                try
                {
                    // Обновляем статус в БД
                    using var conn = new NpgsqlConnection(DataBase.DataBase.ConnectionString);
                    conn.Open();
                    using var cmd = new NpgsqlCommand(@"
                        UPDATE tab_order 
                        SET id_status_order = @statusId 
                        WHERE id_order = @orderId", conn);
                    cmd.Parameters.AddWithValue("statusId", order.StatusId);
                    cmd.Parameters.AddWithValue("orderId", order.Id);
                    cmd.ExecuteNonQuery();

                    // Обновляем имя статуса для корректного отображения
                    var status = _statuses.FirstOrDefault(s => s.Id == order.StatusId);
                    if (status != null)
                    {
                        order.StatusName = status.Name;
                    }

                    // Обновляем только эту строку в DataGrid
                    OrdersDG.Items.Refresh();
                }
                catch (Exception ex)
                {
                    
                }
            }
        }

        private void ShowCheckStatusBtn_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var order = button?.DataContext as Order;
            if (order == null) return;

            var window = new Window
            {
                Title = $"Статус проверок — Заявка: {order.Name}",
                Width = 1200,
                Height = 700,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = Application.Current.MainWindow
            };

            var dataGrid = new DataGrid
            {
                AutoGenerateColumns = false,
                IsReadOnly = true,
                Margin = new Thickness(10)
            };

            var allMethods = BUJDB.DataBase.DataBase.GetAllCheckMethods();
            var allChecks = BUJDB.DataBase.DataBase.GetCheckOrdersByOrderId(order.Id);

            var components = new List<ComponentStatus>();
            foreach (var set in order.Sets)
            {
                components.Add(new ComponentStatus
                {
                    Level = "Set",
                    Set = set,
                    Block = null,
                    Element = null,
                    Maker = GetMakerName(set.MakerId),
                    Model = set.Model,
                    SerialNum = set.SerialNum,
                    DatePlan = set.DatePlan,
                    DateFact = set.DateFact
                });
                foreach (var block in set.Blocks)
                {
                    components.Add(new ComponentStatus
                    {
                        Level = "Block",
                        Set = set,
                        Block = block,
                        Element = null,
                        Maker = GetMakerName(block.MakerId),
                        Model = block.Model,
                        SerialNum = block.SerialNum,
                        DatePlan = null,
                        DateFact = null
                    });
                    foreach (var elem in block.Elements)
                    {
                        components.Add(new ComponentStatus
                        {
                            Level = "Element",
                            Set = set,
                            Block = block,
                            Element = elem,
                            Maker = GetMakerName(elem.MakerId),
                            Model = elem.Model,
                            SerialNum = elem.SerialNum,
                            DatePlan = null,
                            DateFact = null
                        });
                    }
                }
            }

            dataGrid.Columns.Add(new DataGridTextColumn { Header = "Комплект", Binding = new Binding("Set.Name") });
            dataGrid.Columns.Add(new DataGridTextColumn { Header = "Блок", Binding = new Binding("Block.Name") });
            dataGrid.Columns.Add(new DataGridTextColumn { Header = "Элемент", Binding = new Binding("Element.Name") });
            dataGrid.Columns.Add(new DataGridTextColumn { Header = "Производитель", Binding = new Binding("Maker") });
            dataGrid.Columns.Add(new DataGridTextColumn { Header = "Модель", Binding = new Binding("Model") });
            dataGrid.Columns.Add(new DataGridTextColumn { Header = "Серийный номер", Binding = new Binding("SerialNum") });
            dataGrid.Columns.Add(new DataGridTextColumn { Header = "Дата план. поступления", Binding = new Binding("DatePlanStr") });
            dataGrid.Columns.Add(new DataGridTextColumn { Header = "Дата факт. поступления", Binding = new Binding("DateFactStr") });

            foreach (var method in allMethods)
            {
                var methodId = method.Id;
                var col = new DataGridTextColumn
                {
                    Header = method.Name,
                    Binding = new Binding($"MethodDisplay[{methodId}]")
                };
                var style = new Style(typeof(DataGridCell));
                var greenTrigger = new DataTrigger { Binding = new Binding($"MethodStatus[{methodId}]"), Value = "green" };
                greenTrigger.Setters.Add(new Setter(DataGridCell.BackgroundProperty, Brushes.LightGreen));
                style.Triggers.Add(greenTrigger);

                var redTrigger = new DataTrigger { Binding = new Binding($"MethodStatus[{methodId}]"), Value = "red" };
                redTrigger.Setters.Add(new Setter(DataGridCell.BackgroundProperty, Brushes.LightCoral));
                style.Triggers.Add(redTrigger);

                var grayTrigger = new DataTrigger { Binding = new Binding($"MethodStatus[{methodId}]"), Value = "gray" };
                grayTrigger.Setters.Add(new Setter(DataGridCell.BackgroundProperty, Brushes.LightGray));
                style.Triggers.Add(grayTrigger);

                col.CellStyle = style;
                dataGrid.Columns.Add(col);
            }

            var fullData = new List<FullComponentStatus>();
            foreach (var comp in components)
            {
                var row = new FullComponentStatus(comp);
                foreach (var method in allMethods)
                {
                    var check = allChecks.FirstOrDefault(c =>
                        c.CheckId == method.Id &&
                        ((comp.Level == "Set" && c.SetId == comp.Set.Id && c.BlockId == null && c.ElementId == null) ||
                         (comp.Level == "Block" && c.BlockId == comp.Block.Id && c.ElementId == null) ||
                         (comp.Level == "Element" && c.ElementId == comp.Element.Id)));

                    if (check != null)
                    {
                        if (check.StatusId == 1)
                        {
                            row.MethodStatus[method.Id] = "green";
                            row.MethodDisplay[method.Id] = check.DateFactEnd?.ToString("dd.MM.yyyy") ?? "—";
                        }
                        else
                        {
                            row.MethodStatus[method.Id] = "red";
                            row.MethodDisplay[method.Id] = check.DatePlanEnd.ToString("dd.MM.yyyy");
                        }
                    }
                    else
                    {
                        row.MethodStatus[method.Id] = "gray";
                        row.MethodDisplay[method.Id] = "—";
                    }
                }
                fullData.Add(row);
            }

            dataGrid.ItemsSource = fullData;
            window.Content = dataGrid;
            window.ShowDialog();
        }

        private void OrdersDG_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            if (e.Column.Header?.ToString() == "Статус" && e.Row.Item is Order order)
            {
                try
                {
                    // Сохраняем в БД
                    using var conn = new NpgsqlConnection(DataBase.DataBase.ConnectionString);
                    conn.Open();
                    using var cmd = new NpgsqlCommand(@"
                UPDATE tab_order 
                SET id_status_order = @statusId 
                WHERE id_order = @orderId", conn);
                    cmd.Parameters.AddWithValue("statusId", order.StatusId);
                    cmd.Parameters.AddWithValue("orderId", order.Id);
                    cmd.ExecuteNonQuery();

                    // ✅ Обновляем StatusName вручную
                    var status = _statuses.FirstOrDefault(s => s.Id == order.StatusId);
                    order.StatusName = status?.Name ?? "—";

                    // UI обновится автоматически благодаря INotifyPropertyChanged
                }
                catch (Exception ex)
                {
                    
                }
            }
        }

        private string GetMakerName(long makerId)
        {
            var makers = DataBase.DataBase.GetAllMakers();
            return makers.FirstOrDefault(m => m.Id == makerId)?.Name ?? "—";
        }

        private class ComponentStatus
        {
            public string Level { get; set; } = "";
            public Set Set { get; set; } = new();
            public BUJDB.Models.Block? Block { get; set; }
            public BUJDB.Models.Element? Element { get; set; }
            public string Maker { get; set; } = "";
            public string Model { get; set; } = "";
            public string SerialNum { get; set; } = "";
            public DateTime? DatePlan { get; set; }
            public DateTime? DateFact { get; set; }
            public string DatePlanStr => DatePlan?.ToString("dd.MM.yyyy") ?? "—";
            public string DateFactStr => DateFact?.ToString("dd.MM.yyyy") ?? "";
        }

        private class FullComponentStatus : ComponentStatus
        {
            public Dictionary<long, string> MethodStatus { get; set; } = new();
            public Dictionary<long, string> MethodDisplay { get; set; } = new();

            public FullComponentStatus(ComponentStatus baseComp)
            {
                Level = baseComp.Level;
                Set = baseComp.Set;
                Block = baseComp.Block;
                Element = baseComp.Element;
                Maker = baseComp.Maker;
                Model = baseComp.Model;
                SerialNum = baseComp.SerialNum;
                DatePlan = baseComp.DatePlan;
                DateFact = baseComp.DateFact;
            }
        }
    }
}