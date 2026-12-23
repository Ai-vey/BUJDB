using BUJDB.DataBase;
using BUJDB.Models;
using BUJDB.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace BUJDB.AddEdit
{
    public partial class AddEditCheckPage : Page
    {
        private string _origDescript = "";
        private DateTime? _origDatePlan, _origDateFact;
        private readonly CheckOrder? _checkOrder;
        private readonly List<Order> _orders;
        private readonly List<User> _users;
        private readonly List<Status> _statuses;
        private readonly List<CheckMethod> _methods;

        public AddEditCheckPage(CheckOrder? checkOrder = null)
        {
            InitializeComponent();
            _checkOrder = checkOrder;
            _orders = DataBase.DataBase.GetAllOrders();
            _users = DataBase.DataBase.GetAllUsers(includeDeleted: false);
            _statuses = DataBase.DataBase.GetAllStatuses();
            _methods = DataBase.DataBase.GetAllCheckMethods();

            OrderCB.ItemsSource = _orders;
            UserCB.ItemsSource = _users;
            StatusCB.ItemsSource = _statuses;

            if (_checkOrder != null)
            {
                Title = "Редактирование проверки";
                LoadCheckOrderForEdit();
                DeleteCheckBtn.Visibility = Visibility.Visible;
                SaveCheckBtn.Content = "Сохранить изменения";
                // Скрываем панель создания, показываем редактирования
                CreationModePanel.Visibility = Visibility.Collapsed;
                EditModePanel.Visibility = Visibility.Visible;
            }
            else
            {
                Title = "Новая проверка";
                LoadCheckMethodsForCreation();
                DeleteCheckBtn.Visibility = Visibility.Collapsed;
                SaveCheckBtn.Content = "Сохранить проверку";
                CreationModePanel.Visibility = Visibility.Visible;
                EditModePanel.Visibility = Visibility.Collapsed;
            }
            SubscribeToChanges();
        }

        private void SubscribeToChanges()
        {
            DescriptTB.LostFocus += (_, _) => {
                if (DescriptTB.Text != _origDescript)
                {
                    AuditLogger.AutoLogChange(DescriptTB, _origDescript, DescriptTB.Text);
                    _origDescript = DescriptTB.Text;
                }
            };

            DatePlanEndDP.SelectedDateChanged += (_, _) => {
                if (DatePlanEndDP.SelectedDate != _origDatePlan)
                {
                    string newV = DatePlanEndDP.SelectedDate?.ToString("dd.MM.yyyy") ?? "";
                    string oldV = _origDatePlan?.ToString("dd.MM.yyyy") ?? "";
                    AuditLogger.AutoLogChange(DatePlanEndDP, oldV, newV);
                    _origDatePlan = DatePlanEndDP.SelectedDate;
                }
            };

            DateFactEndDP.SelectedDateChanged += (_, _) => {
                if (DateFactEndDP.SelectedDate != _origDateFact)
                {
                    string newV = DateFactEndDP.SelectedDate?.ToString("dd.MM.yyyy") ?? "";
                    string oldV = _origDateFact?.ToString("dd.MM.yyyy") ?? "";
                    AuditLogger.AutoLogChange(DateFactEndDP, oldV, newV);
                    _origDateFact = DateFactEndDP.SelectedDate;
                }
            };
        }

        private void LoadCheckOrderForEdit()
        {
            var order = _orders.FirstOrDefault(o => o.Id == _checkOrder.OrderId);
            if (order == null) return;

            OrderCB.Visibility = Visibility.Collapsed;

            // Загружаем данные устройства
            string deviceName = "—", maker = "—", model = "—", serial = "—";

            if (_checkOrder.ElementId.HasValue)
            {
                var element = order.Sets
                    .SelectMany(s => s.Blocks)
                    .SelectMany(b => b.Elements)
                    .FirstOrDefault(e => e.Id == _checkOrder.ElementId);
                if (element != null)
                {
                    deviceName = element.Name;
                    model = element.Model;
                    serial = element.SerialNum;
                    var makerObj = DataBase.DataBase.GetAllMakers().FirstOrDefault(mk => mk.Id == element.MakerId);
                    maker = makerObj?.Name ?? "—";
                }
            }
            else if (_checkOrder.BlockId.HasValue)
            {
                var block = order.Sets
                    .SelectMany(s => s.Blocks)
                    .FirstOrDefault(b => b.Id == _checkOrder.BlockId);
                if (block != null)
                {
                    deviceName = block.Name;
                    model = block.Model;
                    serial = block.SerialNum;
                    var makerObj = DataBase.DataBase.GetAllMakers().FirstOrDefault(mk => mk.Id == block.MakerId);
                    maker = makerObj?.Name ?? "—";
                }
            }
            else if (_checkOrder.SetId.HasValue)
            {
                var set = order.Sets.FirstOrDefault(s => s.Id == _checkOrder.SetId);
                if (set != null)
                {
                    deviceName = set.Name;
                    model = set.Model;
                    serial = set.SerialNum;
                    var makerObj = DataBase.DataBase.GetAllMakers().FirstOrDefault(mk => mk.Id == set.MakerId);
                    maker = makerObj?.Name ?? "—";
                }
            }

            OrderTB.Text = order.Name;
            DeviceTB.Text = deviceName;
            MakerTB.Text = maker;
            ModelTB.Text = model;
            SerialNumTB.Text = serial;

            // Методика
            var method = _methods.FirstOrDefault(m => m.Id == _checkOrder.CheckId);
            MethodTB.Text = method?.Name ?? "—";

            // Исполнитель
            var user = _users.FirstOrDefault(u => u.Id == _checkOrder.UserId);
            if (user != null) UserCB.SelectedItem = user;

            // Статус
            var status = _statuses.FirstOrDefault(s => s.Id == _checkOrder.StatusId);
            if (status != null) StatusCB.SelectedItem = status;

            // Даты и примечание
            DatePlanEndDP.SelectedDate = _checkOrder.DatePlanEnd;
            DateFactEndDP.SelectedDate = _checkOrder.DateFactEnd;
            DescriptTB.Text = _checkOrder.Description;
        }

        private void LoadCheckMethodsForCreation()
        {
            ChecksSP.Children.Clear();
            foreach (var method in _methods)
            {
                var panel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 5, 0, 5) };
                var cb = new CheckBox { Tag = method.Id, Content = method.Name, FontSize = 16 };
                panel.Children.Add(cb);
                ChecksSP.Children.Add(panel);
            }
        }

        private void SaveCheckBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_checkOrder != null)
            {
                SaveSingleCheck();
            }
            else
            {
                SaveMultipleChecks();
            }
        }

        private void SaveSingleCheck()
        {
            if (OrderCB.SelectedItem is not Order order)
            {
                MessageBox.Show("Выберите заявку.");
                return;
            }
            if (UserCB.SelectedItem is not User user)
            {
                MessageBox.Show("Выберите исполнителя.");
                return;
            }
            if (StatusCB.SelectedItem is not Status status)
            {
                MessageBox.Show("Выберите статус.");
                return;
            }
            if (!DatePlanEndDP.SelectedDate.HasValue)
            {
                MessageBox.Show("Укажите дату ожидаемого окончания.");
                return;
            }

            try
            {
                _checkOrder.OrderId = order.Id;
                _checkOrder.UserId = user.Id;
                _checkOrder.StatusId = status.Id;
                _checkOrder.DatePlanEnd = DatePlanEndDP.SelectedDate.Value;
                _checkOrder.DateFactEnd = DateFactEndDP.SelectedDate;
                _checkOrder.Description = DescriptTB.Text.Trim();

                DataBase.DataBase.UpdateCheckOrder(_checkOrder);
                MessageBox.Show("Проверка обновлена.");
                NavigationService.GoBack();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }

        private void SaveMultipleChecks()
        {
            if (OrderCB.SelectedItem is not Order order)
            {
                MessageBox.Show("Выберите заявку.");
                return;
            }
            if (UserCB.SelectedItem is not User user)
            {
                MessageBox.Show("Выберите исполнителя.");
                return;
            }
            if (StatusCB.SelectedItem is not Status status)
            {
                MessageBox.Show("Выберите статус.");
                return;
            }
            if (!DatePlanEndDP.SelectedDate.HasValue)
            {
                MessageBox.Show("Укажите дату ожидаемого окончания.");
                return;
            }

            var selectedMethods = new List<long>();
            foreach (var child in ChecksSP.Children)
            {
                if (child is StackPanel sp && sp.Children[0] is CheckBox cb && cb.IsChecked == true)
                {
                    selectedMethods.Add((long)cb.Tag);
                }
            }
            if (selectedMethods.Count == 0)
            {
                MessageBox.Show("Выберите хотя бы одну методику.");
                return;
            }

            var existingChecks = DataBase.DataBase.GetCheckOrdersByOrderId(order.Id)
                .ToHashSet(new CheckOrderComparer());

            var newChecks = new List<CheckOrder>();

            var selectedSets = SetLB.SelectedItems.Cast<Set>().ToList();
            var selectedBlocks = BlockLB.SelectedItems.Cast<BUJDB.Models.Block>().ToList();
            var selectedElements = ElementLB.SelectedItems.Cast<BUJDB.Models.Element>().ToList();

            // === 1. ЭЛЕМЕНТЫ (самый низкий уровень) ===
            foreach (var elem in selectedElements)
            {
                // Найти родительский Block и Set
                var parentBlock = order.Sets
                    .SelectMany(s => s.Blocks)
                    .FirstOrDefault(b => b.Elements.Contains(elem));
                if (parentBlock == null) continue;

                var parentSet = order.Sets.FirstOrDefault(s => s.Blocks.Contains(parentBlock));
                if (parentSet == null) continue;

                foreach (var methodId in selectedMethods)
                {
                    var check = new CheckOrder
                    {
                        OrderId = order.Id,
                        SetId = parentSet.Id,
                        BlockId = parentBlock.Id,
                        ElementId = elem.Id,
                        UserId = user.Id,
                        CheckId = methodId,
                        StatusId = status.Id,
                        DatePlanEnd = DatePlanEndDP.SelectedDate.Value,
                        DateFactEnd = DateFactEndDP.SelectedDate,
                        Description = DescriptTB.Text.Trim()
                    };
                    if (!existingChecks.Contains(check))
                        newChecks.Add(check);
                }
            }

            // === 2. БЛОКИ (но только те, для которых НЕТ выбранных элементов внутри) ===
            var blocksWithSelectedElements = selectedElements
                .Select(e => order.Sets
                    .SelectMany(s => s.Blocks)
                    .FirstOrDefault(b => b.Elements.Contains(e)))
                .Where(b => b != null)
                .ToHashSet();

            foreach (var block in selectedBlocks)
            {
                if (blocksWithSelectedElements.Contains(block)) continue; // пропускаем — уже обработан через элементы

                var parentSet = order.Sets.FirstOrDefault(s => s.Blocks.Contains(block));
                if (parentSet == null) continue;

                foreach (var methodId in selectedMethods)
                {
                    var check = new CheckOrder
                    {
                        OrderId = order.Id,
                        SetId = parentSet.Id,
                        BlockId = block.Id,
                        ElementId = null,
                        UserId = user.Id,
                        CheckId = methodId,
                        StatusId = status.Id,
                        DatePlanEnd = DatePlanEndDP.SelectedDate.Value,
                        DateFactEnd = DateFactEndDP.SelectedDate,
                        Description = DescriptTB.Text.Trim()
                    };
                    if (!existingChecks.Contains(check))
                        newChecks.Add(check);
                }
            }

            // === 3. КОМПЛЕКТЫ (но только те, для которых НЕТ выбранных блоков или элементов внутри) ===
            var setsWithSelectedBlocks = selectedBlocks
                .Select(b => order.Sets.FirstOrDefault(s => s.Blocks.Contains(b)))
                .Where(s => s != null)
                .ToHashSet();

            var setsWithSelectedElements = selectedElements
                .Select(e => order.Sets
                    .FirstOrDefault(s => s.Blocks.Any(b => b.Elements.Contains(e))))
                .Where(s => s != null)
                .ToHashSet();

            var setsToSkip = new HashSet<Set>(setsWithSelectedBlocks.Concat(setsWithSelectedElements));

            foreach (var set in selectedSets)
            {
                if (setsToSkip.Contains(set)) continue; // пропускаем — уже обработан через блоки/элементы

                foreach (var methodId in selectedMethods)
                {
                    var check = new CheckOrder
                    {
                        OrderId = order.Id,
                        SetId = set.Id,
                        BlockId = null,
                        ElementId = null,
                        UserId = user.Id,
                        CheckId = methodId,
                        StatusId = status.Id,
                        DatePlanEnd = DatePlanEndDP.SelectedDate.Value,
                        DateFactEnd = DateFactEndDP.SelectedDate,
                        Description = DescriptTB.Text.Trim()
                    };
                    if (!existingChecks.Contains(check))
                        newChecks.Add(check);
                }
            }

            try
            {
                foreach (var check in newChecks)
                {
                    DataBase.DataBase.AddCheckOrder(check);
                }
                MessageBox.Show($"Создано {newChecks.Count} новых проверок.");
                NavigationService.GoBack();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }

        private void OrderCB_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (OrderCB.SelectedItem is Order order)
            {
                SetLB.ItemsSource = order.Sets;
                SetLB.IsEnabled = true;
                BlockLB.ItemsSource = null;
                ElementLB.ItemsSource = null;
                BlockLB.IsEnabled = false;
                ElementLB.IsEnabled = false;
            }
        }

        private void SetLB_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selectedSets = SetLB.SelectedItems.Cast<Set>().ToList();
            if (selectedSets.Count == 0)
            {
                BlockLB.ItemsSource = null;
                BlockLB.IsEnabled = false;
                return;
            }

            var allBlocks = selectedSets.SelectMany(s => s.Blocks).ToList();
            BlockLB.ItemsSource = allBlocks;
            BlockLB.IsEnabled = true;

            var allElements = allBlocks.SelectMany(b => b.Elements).ToList();
            ElementLB.ItemsSource = allElements;
            ElementLB.IsEnabled = allElements.Count > 0;
        }

        private void BlockLB_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selectedBlocks = BlockLB.SelectedItems.Cast<BUJDB.Models.Block>().ToList();
            var allElements = selectedBlocks.SelectMany(b => b.Elements).ToList();
            ElementLB.ItemsSource = allElements;
            ElementLB.IsEnabled = allElements.Count > 0;
        }

        private void AddStatusBtn_Click(object sender, RoutedEventArgs e)
        {
            var input = new TextBox { Margin = new Thickness(10), Width = 300, FontSize = 16 };
            var win = new Window
            {
                Content = new StackPanel { Margin = new Thickness(10), Children = { new TextBlock { Text = "Название статуса:" }, input } },
                Title = "Новый статус",
                SizeToContent = SizeToContent.WidthAndHeight,
                Owner = Application.Current.MainWindow,
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };
            var ok = new Button { Margin = new Thickness(10), Content = "OK", Style = (Style)Application.Current.FindResource("AccentButton") };
            ok.Click += (_, _) =>
            {
                if (!string.IsNullOrWhiteSpace(input.Text))
                {
                    DataBase.DataBase.AddStatus(input.Text.Trim());
                    _statuses.Clear();
                    _statuses.AddRange(DataBase.DataBase.GetAllStatuses());
                    StatusCB.ItemsSource = null;
                    StatusCB.ItemsSource = _statuses;
                    StatusCB.SelectedItem = _statuses.Last();
                    win.Close();
                }
            };
            ((StackPanel)win.Content).Children.Add(ok);
            win.ShowDialog();
        }

        private void DeleteCheckBtn_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Вы уверены, что хотите удалить эту проверку?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    DataBase.DataBase.DeleteCheckOrder(_checkOrder.Id);
                    MessageBox.Show("Проверка удалена.");
                    NavigationService.GoBack();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления: {ex.Message}");
                }
            }
        }

        private void DeleteStatusBtn_Click(object sender, RoutedEventArgs e)
        {
            if (StatusCB.SelectedItem is not Status selectedStatus)
            {
                MessageBox.Show("Выберите статус для удаления.");
                return;
            }
            if (selectedStatus.Id == 1)
            {
                MessageBox.Show("Нельзя удалить системный статус.");
                return;
            }
            var result = MessageBox.Show($"Удалить статус \"{selectedStatus.Name}\"?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    DataBase.DataBase.DeleteStatusCheck(selectedStatus.Id);
                    _statuses.Remove(selectedStatus);
                    StatusCB.ItemsSource = null;
                    StatusCB.ItemsSource = _statuses;
                    if (_statuses.Count > 0)
                        StatusCB.SelectedItem = _statuses[0];
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления статуса: {ex.Message}");
                }
            }
        }

        private class CheckOrderComparer : IEqualityComparer<CheckOrder>
        {
            public bool Equals(CheckOrder? x, CheckOrder? y)
            {
                if (x == null || y == null) return false;
                return x.OrderId == y.OrderId &&
                       x.SetId == y.SetId &&
                       x.BlockId == y.BlockId &&
                       x.ElementId == y.ElementId &&
                       x.CheckId == y.CheckId;
            }

            public int GetHashCode(CheckOrder obj)
            {
                return HashCode.Combine(obj.OrderId, obj.SetId, obj.BlockId, obj.ElementId, obj.CheckId);
            }
        }
    }
}