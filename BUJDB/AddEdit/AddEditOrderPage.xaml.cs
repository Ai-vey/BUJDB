using BUJDB.DataBase;
using BUJDB.Models;
using BUJDB.Utils;
using Npgsql;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BUJDB.AddEdit
{
    public partial class AddEditOrderPage : Page
    {
        private readonly Order? _order;
        private List<Client> _clients;
        private readonly List<StatusOrder> _statuses;
        private readonly List<Maker> _makers;
        private readonly List<UISet> _sets = new();
        private string _originalOrderName = "";
        private string _originalDateOpen = "";
        private string _originalDatePlanEnd = "";
        private string _originalClient = "";
        private string _originalStatus = "";


        public AddEditOrderPage(Order? order = null)
        {
            InitializeComponent();
            _order = order;
            _clients = DataBase.DataBase.GetAllClients();
            _statuses = DataBase.DataBase.GetAllStatusOrders();
            _makers = DataBase.DataBase.GetAllMakers();
            ClientCB.ItemsSource = _clients;
            StatusCB.ItemsSource = _statuses;

            if (_order != null)
            {
                Title = "Редактирование заявки";
                OrderNameTB.Text = _order.Name;
                DateOpenDP.SelectedDate = _order.DateOpen;
                DatePlanEndDP.SelectedDate = _order.DatePlanEnd;
                DateFactEndDP.SelectedDate = _order.DateFactEnd;

                var client = _clients.FirstOrDefault(c => c.Id == _order.ClientId);
                if (client != null)
                    ClientCB.SelectedItem = client;

                var status = _statuses.FirstOrDefault(s => s.Id == _order.StatusId);
                if (status != null)
                    StatusCB.SelectedItem = status;

                foreach (var set in _order.Sets)
                {
                    _sets.Add(new UISet(set));
                }
                _originalOrderName = _order.Name;
                _originalDateOpen = _order.DateOpen.ToString("dd.MM.yyyy");
                _originalDatePlanEnd = _order.DatePlanEnd.ToString("dd.MM.yyyy");
            }
            else
            {
                Title = "Новая заявка";
            }

            SubscribeToFieldChanges();
            RefreshUI();
        }

        private void SubscribeToFieldChanges()
        {
            // Для TextBox — через LostFocus
            OrderNameTB.LostFocus += (s, e) =>
            {
                if (OrderNameTB.Text != _originalOrderName)
                {
                    AuditLogger.AutoLogChange(OrderNameTB, _originalOrderName, OrderNameTB.Text);
                    _originalOrderName = OrderNameTB.Text;
                }
            };

            // Для DatePicker — через SelectedDateChanged
            DateOpenDP.SelectedDateChanged += (s, e) =>
            {
                string newDate = DateOpenDP.SelectedDate?.ToString("dd.MM.yyyy") ?? "";
                if (newDate != _originalDateOpen)
                {
                    AuditLogger.AutoLogChange(DateOpenDP, _originalDateOpen, newDate);
                    _originalDateOpen = newDate;
                }
            };

            DatePlanEndDP.SelectedDateChanged += (s, e) =>
            {
                string newDate = DatePlanEndDP.SelectedDate?.ToString("dd.MM.yyyy") ?? "";
                if (newDate != _originalDatePlanEnd)
                {
                    AuditLogger.AutoLogChange(DatePlanEndDP, _originalDatePlanEnd, newDate);
                    _originalDatePlanEnd = newDate;
                }
            };

            // Аналогично для ComboBox (ClientCB, StatusCB)
            ClientCB.SelectionChanged += (s, e) =>
            {
                string newClient = (ClientCB.SelectedItem as Client)?.Company ?? "";
                if (newClient != _originalClient)
                {
                    AuditLogger.AutoLogChange(ClientCB, _originalClient, newClient);
                    _originalClient = newClient;
                }
            };

            StatusCB.SelectionChanged += (s, e) =>
            {
                string newStatus = (StatusCB.SelectedItem as StatusOrder)?.Name ?? "";
                if (newStatus != _originalStatus)
                {
                    AuditLogger.AutoLogChange(StatusCB, _originalStatus, newStatus);
                    _originalStatus = newStatus;
                }
            };
        }
        

        private void AddClientBtn_Click(object sender, RoutedEventArgs e)
        {
            var win = new Window
            {
                Title = "Новый заявитель",
                SizeToContent = SizeToContent.WidthAndHeight,
                Owner = Application.Current.MainWindow,
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };

            var company = new TextBox { Width = 300 };
            var surname = new TextBox { Width = 300 };
            var name = new TextBox { Width = 300 };
            var patronymic = new TextBox { Width = 300 };

            var panel = new StackPanel() { Margin = new Thickness(5) };
            panel.Children.Add(new TextBlock { Text = "Организация:" });
            panel.Children.Add(company);
            panel.Children.Add(new TextBlock { Text = "Фамилия:" });
            panel.Children.Add(surname);
            panel.Children.Add(new TextBlock { Text = "Имя:" });
            panel.Children.Add(name);
            panel.Children.Add(new TextBlock { Text = "Отчество:" });
            panel.Children.Add(patronymic);

            var saveBtn = new Button { Content = "Сохранить", Style = (Style)Application.Current.FindResource("AccentButton") };
            saveBtn.Click += (_, _) =>
            {
                if (string.IsNullOrWhiteSpace(company.Text) || string.IsNullOrWhiteSpace(surname.Text))
                {
                    MessageBox.Show("Организация и Фамилия обязательны.");
                    return;
                }

                var newClient = new Client
                {
                    Company = company.Text.Trim(),
                    Surname = surname.Text.Trim(),
                    Name = name.Text.Trim(),
                    Patronymic = patronymic.Text.Trim(),
                    Contacts = new List<Contact>()
                };

                DataBase.DataBase.AddClient(newClient);
                _clients.Add(newClient);

                ClientCB.ItemsSource = null;
                ClientCB.ItemsSource = _clients;
                ClientCB.SelectedItem = newClient;

                win.Close();
            };

            panel.Children.Add(saveBtn);
            win.Content = panel;
            win.ShowDialog();
        }

        private void AddStatusBtn_Click(object sender, RoutedEventArgs e)
        {
            var input = new TextBox { Width = 300 };
            var win = new Window
            {
                Content = new StackPanel { Margin = new Thickness(5), Children = { new TextBlock { Text = "Название статуса:" }, input } },
                Title = "Новый статус",
                SizeToContent = SizeToContent.WidthAndHeight,
                Owner = Application.Current.MainWindow,
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };

            var ok = new Button { Content = "OK", Style = (Style)Application.Current.FindResource("AccentButton") };
            ok.Click += (_, _) =>
            {
                if (!string.IsNullOrWhiteSpace(input.Text))
                {
                    DataBase.DataBase.AddStatusOrder(input.Text.Trim());
                    _statuses.Clear();
                    _statuses.AddRange(DataBase.DataBase.GetAllStatusOrders());
                    StatusCB.ItemsSource = null;
                    StatusCB.ItemsSource = _statuses;
                    StatusCB.SelectedItem = _statuses.Last();
                    win.Close();
                }
            };
            ((StackPanel)win.Content).Children.Add(ok);
            win.ShowDialog();
        }

        private void AddSetBtn_Click(object sender, RoutedEventArgs e)
        {
            var newSet = new UISet(null);
            _sets.Add(newSet);
            SetsSP.Children.Add(CreateSetPanel(newSet));
        }

        private void DeleteOrderBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_order == null)
            {
                MessageBox.Show("Нельзя удалить несуществующий заказ.");
                return;
            }

            var result = MessageBox.Show("Удалить всю заявку со всеми компонентами?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    string folderName = $"{_order.DateOpen:dd.MM.yyyy}_{_order.Name}";
                    string fullPath = Path.Combine(@"D:\order", folderName);
                    if (Directory.Exists(fullPath))
                        Directory.Delete(fullPath, true);

                    DataBase.DataBase.DeleteOrder(_order.Id);
                    MessageBox.Show("Заявка удалена.");
                    NavigationService.GoBack();
                }
                catch (PostgresException ex) when (ex.SqlState == "23503")
                {
                    MessageBox.Show("Прежде чем удалить (Комплект, Блок, Элемент или Заказ), удалите все проверки, связанные с ними.");
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления: {ex.Message}");
                }
            }
        }

        private void SaveOrderBtn_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(OrderNameTB.Text))
            {
                MessageBox.Show("Укажите название заявки.");
                return;
            }
            if (ClientCB.SelectedItem == null)
            {
                MessageBox.Show("Выберите заявителя.");
                return;
            }
            if (StatusCB.SelectedItem == null)
            {
                MessageBox.Show("Выберите статус.");
                return;
            }
            if (!DateOpenDP.SelectedDate.HasValue)
            {
                MessageBox.Show("Укажите дату открытия.");
                return;
            }
            if (!DatePlanEndDP.SelectedDate.HasValue)
            {
                MessageBox.Show("Укажите плановую дату окончания.");
                return;
            }

            foreach (var set in _sets)
            {
                if (set.MakerId <= 0)
                {
                    MessageBox.Show("Выберите производителя для комплекта.");
                    return;
                }
                foreach (var block in set.Blocks)
                {
                    if (block.MakerId <= 0)
                    {
                        MessageBox.Show("Выберите производителя для блока.");
                        return;
                    }
                    foreach (var elem in block.Elements)
                    {
                        if (elem.MakerId <= 0)
                        {
                            MessageBox.Show("Выберите производителя для элемента.");
                            return;
                        }
                    }
                }
            }

            var order = _order ?? new Order();
            order.Name = OrderNameTB.Text.Trim();
            order.ClientId = ((Client)ClientCB.SelectedItem).Id;
            order.StatusId = ((StatusOrder)StatusCB.SelectedItem).Id;
            order.DateOpen = DateOpenDP.SelectedDate.Value;
            order.DatePlanEnd = DatePlanEndDP.SelectedDate.Value;
            order.DateFactEnd = DateFactEndDP.SelectedDate;

            // ⬇️ ИСПРАВЛЕНО: используем _sets напрямую
            order.Sets = _sets.Select(s => new Set
            {
                Id = s.Id,
                Name = s.Name,
                MakerId = s.MakerId,
                Model = s.Model,
                SerialNum = s.SerialNum,
                DatePlan = s.DatePlan,
                DateFact = s.DateFact,
                OrderId = order.Id,
                Blocks = s.Blocks.Select(b => new Block
                {
                    Id = b.Id,
                    Name = b.Name,
                    MakerId = b.MakerId,
                    Model = b.Model,
                    SerialNum = b.SerialNum,
                    OrderId = order.Id,
                    Elements = b.Elements.Select(e => new Element
                    {
                        Id = e.Id,
                        Name = e.Name,
                        MakerId = e.MakerId,
                        Model = e.Model,
                        OrderId = order.Id,
                        SerialNum = e.SerialNum
                    }).ToList()
                }).ToList()
            }).ToList();

            try
            {
                if (_order != null)
                    DataBase.DataBase.UpdateOrder(order);
                else
                    DataBase.DataBase.AddOrder(order);

                // === Создание папок по методикам ===
                string baseDir = @"D:\order";
                string folderName = $"{order.DateOpen:dd.MM.yyyy}_{order.Name}";
                string orderPath = Path.Combine(baseDir, folderName);
                if (!Directory.Exists(baseDir))
                    Directory.CreateDirectory(baseDir);
                if (!Directory.Exists(orderPath))
                    Directory.CreateDirectory(orderPath);

                var methods = DataBase.DataBase.GetAllCheckMethods();
                foreach (var method in methods)
                {
                    string subPath = Path.Combine(orderPath, method.Name);
                    if (!Directory.Exists(subPath))
                        Directory.CreateDirectory(subPath);
                }

                MessageBox.Show("Заявка сохранена. Папки созданы на диске D.");
                NavigationService.GoBack();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }

        // ⬇️ НОВЫЙ МЕТОД: собирает данные из _sets, а не из UI через FindChild

        private void RefreshUI()
        {
            SetsSP.Children.Clear();
            foreach (var set in _sets)
            {
                SetsSP.Children.Add(CreateSetPanel(set));
            }
        }

        private UIElement CreateSetPanel(UISet setData)
        {
            var group = new GroupBox { Header = "Комплект", Margin = new Thickness(0, 0, 0, 15) };
            var sp = new StackPanel { Margin = new Thickness(10) };

            var nameTB = new TextBox {HorizontalAlignment = HorizontalAlignment.Left, Text = setData.Name, Width = 300, FontSize = 14 };
            var makerCB = new ComboBox
            {
                ItemsSource = _makers,
                DisplayMemberPath = "Name",
                SelectedValuePath = "Id",
                SelectedValue = setData.MakerId > 0 ? (long?)setData.MakerId : null,
                Width = 300,
                FontSize = 14
            };
            makerCB.SelectionChanged += (s, e) =>
            {
                setData.MakerId = makerCB.SelectedValue is long id ? id : 0;
            };

            var modelTB = new TextBox { HorizontalAlignment = HorizontalAlignment.Left, Text = setData.Model, Width = 300, FontSize = 14};
            var serialTB = new TextBox {HorizontalAlignment = HorizontalAlignment.Left, Text = setData.SerialNum, Width = 300, FontSize = 14 };
            var datePlanDP = new DatePicker { HorizontalAlignment = HorizontalAlignment.Left, SelectedDate = setData.DatePlan, FontSize = 14 };
            var dateFactDP = new DatePicker { HorizontalAlignment = HorizontalAlignment.Left, SelectedDate = setData.DateFact, FontSize = 14 };


            nameTB.TextChanged += (s, e) => setData.Name = nameTB.Text;
            modelTB.TextChanged += (s, e) => setData.Model = modelTB.Text;
            serialTB.TextChanged += (s, e) => setData.SerialNum = serialTB.Text;
            datePlanDP.SelectedDateChanged += (s, e) => setData.DatePlan = datePlanDP.SelectedDate ?? DateTime.Now;
            dateFactDP.SelectedDateChanged += (s, e) => setData.DateFact = dateFactDP.SelectedDate;

            var addMakerBtn = new Button
            {
                Content = "+",
                Width = 30,
                Style = (Style)Application.Current.FindResource("SecondaryButton")
            };
            addMakerBtn.Click += (s, e) => AddMaker(makerCB);

            var makerPanel = new StackPanel { Orientation = Orientation.Horizontal };
            makerPanel.Children.Add(makerCB);
            makerPanel.Children.Add(addMakerBtn);

            var addBlockBtn = new Button
            {
                Content = "+ Добавить блок",
                Style = (Style)Application.Current.FindResource("SecondaryButton"),
                Margin = new Thickness(0, 10, 0, 5)
            };
            addBlockBtn.Click += (s, e) =>
            {
                var newBlock = new UIBlock(null);
                setData.Blocks.Add(newBlock);
                sp.Children.Add(CreateBlockPanel(newBlock));
            };

            var deleteSetBtn = new Button
            {
                Content = "Удалить комплект",
                Style = (Style)Application.Current.FindResource("SecondaryButton"),
                Background = Brushes.Red,
                Foreground = Brushes.White,
                Margin = new Thickness(0, 5, 0, 10)
            };
            deleteSetBtn.Click += (s, e) =>
            {
                try
                {
                    if (MessageBox.Show("Удалить комплект со всеми блоками и элементами?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                    {
                        _sets.Remove(setData);
                        RefreshUI();
                    }
                }
                catch (PostgresException ex) when (ex.SqlState == "23503")
                {
                    MessageBox.Show("Прежде чем удалить (Комплект, Блок, Элемент или Заказ), удалите все проверки, связанные с ними.");
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления: {ex.Message}");
                }
            };

            sp.Children.Add(new TextBlock { Text = "Наименование:", Margin = new Thickness(0, 5, 0, 0) });
            sp.Children.Add(nameTB);
            sp.Children.Add(new TextBlock { Text = "Производитель:", Margin = new Thickness(0, 5, 0, 0) });
            sp.Children.Add(makerPanel);
            sp.Children.Add(new TextBlock { Text = "Модель:", Margin = new Thickness(0, 5, 0, 0) });
            sp.Children.Add(modelTB);
            sp.Children.Add(new TextBlock { Text = "Серийный №:", Margin = new Thickness(0, 5, 0, 0) });
            sp.Children.Add(serialTB);
            sp.Children.Add(new TextBlock { Text = "План. поступление:", Margin = new Thickness(0, 5, 0, 0) });
            sp.Children.Add(datePlanDP);
            sp.Children.Add(new TextBlock { Text = "Факт. поступление:", Margin = new Thickness(0, 5, 0, 0) });
            sp.Children.Add(dateFactDP);
            sp.Children.Add(addBlockBtn);
            sp.Children.Add(deleteSetBtn);

            foreach (var block in setData.Blocks)
            {
                sp.Children.Add(CreateBlockPanel(block));
            }

            group.Content = sp;
            return group;
        }

        private UIElement CreateBlockPanel(UIBlock blockData)
        {
            var group = new GroupBox { Header = "Блок", Margin = new Thickness(0, 0, 0, 10) };
            var sp = new StackPanel { Margin = new Thickness(10) };

            var nameTB = new TextBox { HorizontalAlignment = HorizontalAlignment.Left, Text = blockData.Name, Width = 300, FontSize = 14 };
            var makerCB = new ComboBox
            {
                ItemsSource = _makers,
                DisplayMemberPath = "Name",
                SelectedValuePath = "Id",
                SelectedValue = blockData.MakerId > 0 ? (long?)blockData.MakerId : null,
                Width = 300,
                FontSize = 14
            };
            makerCB.SelectionChanged += (s, e) =>
            {
                blockData.MakerId = makerCB.SelectedValue is long id ? id : 0;
            };

            var modelTB = new TextBox { HorizontalAlignment = HorizontalAlignment.Left, Text = blockData.Model, Width = 300, FontSize = 14 };
            var serialTB = new TextBox { HorizontalAlignment = HorizontalAlignment.Left, Text = blockData.SerialNum, Width = 300, FontSize = 14 };

            var addMakerBtn = new Button
            {
                Content = "+",
                Width = 30,
                Style = (Style)Application.Current.FindResource("SecondaryButton")
            };
            addMakerBtn.Click += (s, e) => AddMaker(makerCB);

            var makerPanel = new StackPanel { Orientation = Orientation.Horizontal };
            makerPanel.Children.Add(makerCB);
            makerPanel.Children.Add(addMakerBtn);

            nameTB.TextChanged += (s, e) => blockData.Name = nameTB.Text;
            modelTB.TextChanged += (s, e) => blockData.Model = modelTB.Text;
            serialTB.TextChanged += (s, e) => blockData.SerialNum = serialTB.Text;

            var addElemBtn = new Button
            {
                Content = "+ Добавить элемент",
                Style = (Style)Application.Current.FindResource("SecondaryButton"),
                Margin = new Thickness(0, 10, 0, 5)
            };
            addElemBtn.Click += (s, e) =>
            {
                var newElem = new UIElementData(null);
                blockData.Elements.Add(newElem);
                sp.Children.Add(CreateElementPanel(newElem));
            };

            var deleteBlockBtn = new Button
            {
                Content = "Удалить блок",
                Style = (Style)Application.Current.FindResource("SecondaryButton"),
                Background = Brushes.Red,
                Foreground = Brushes.White,
                Margin = new Thickness(0, 5, 0, 10)
            };
            deleteBlockBtn.Click += (s, e) =>
            {
                try
                {
                    if (MessageBox.Show("Удалить блок со всеми элементами?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                    {
                        var parentSet = _sets.FirstOrDefault(s => s.Blocks.Contains(blockData));
                        if (parentSet != null)
                            parentSet.Blocks.Remove(blockData);
                        RefreshUI();
                    }
                }
                catch (PostgresException ex) when (ex.SqlState == "23503")
                {
                    MessageBox.Show("Прежде чем удалить (Комплект, Блок, Элемент или Заказ), удалите все проверки, связанные с ними.");
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления: {ex.Message}");
                }
            };

            sp.Children.Add(new TextBlock { Text = "Наименование:", Margin = new Thickness(0, 5, 0, 0) });
            sp.Children.Add(nameTB);
            sp.Children.Add(new TextBlock { Text = "Производитель:", Margin = new Thickness(0, 5, 0, 0) });
            sp.Children.Add(makerPanel);
            sp.Children.Add(new TextBlock { Text = "Модель:", Margin = new Thickness(0, 5, 0, 0) });
            sp.Children.Add(modelTB);
            sp.Children.Add(new TextBlock { Text = "Серийный №:", Margin = new Thickness(0, 5, 0, 0) });
            sp.Children.Add(serialTB);
            sp.Children.Add(addElemBtn);
            sp.Children.Add(deleteBlockBtn);

            foreach (var elem in blockData.Elements)
            {
                sp.Children.Add(CreateElementPanel(elem));
            }

            group.Content = sp;
            return group;
        }

        private UIElement CreateElementPanel(UIElementData elemData)
        {
            var group = new GroupBox { Header = "Элемент", Margin = new Thickness(0, 0, 0, 10) };
            var sp = new StackPanel { Margin = new Thickness(10) };

            var nameTB = new TextBox { HorizontalAlignment = HorizontalAlignment.Left, Text = elemData.Name, Width = 300, FontSize = 14 };
            var makerCB = new ComboBox
            {
                ItemsSource = _makers,
                DisplayMemberPath = "Name",
                SelectedValuePath = "Id",
                SelectedValue = elemData.MakerId > 0 ? (long?)elemData.MakerId : null,
                Width = 300,
                FontSize = 14
            };
            makerCB.SelectionChanged += (s, e) =>
            {
                elemData.MakerId = makerCB.SelectedValue is long id ? id : 0;
            };

            var modelTB = new TextBox { HorizontalAlignment = HorizontalAlignment.Left, Text = elemData.Model, Width = 300, FontSize = 14 };
            var serialTB = new TextBox { HorizontalAlignment = HorizontalAlignment.Left, Text = elemData.SerialNum, Width = 300, FontSize = 14 };

            nameTB.TextChanged += (s, e) => elemData.Name = nameTB.Text;
            modelTB.TextChanged += (s, e) => elemData.Model = modelTB.Text;
            serialTB.TextChanged += (s, e) => elemData.SerialNum = serialTB.Text;

            var addMakerBtn = new Button
            {
                Content = "+",
                Width = 30,
                Style = (Style)Application.Current.FindResource("SecondaryButton")
            };
            addMakerBtn.Click += (s, e) => AddMaker(makerCB);

            var makerPanel = new StackPanel { Orientation = Orientation.Horizontal };
            makerPanel.Children.Add(makerCB);
            makerPanel.Children.Add(addMakerBtn);

            var deleteElemBtn = new Button
            {
                Content = "Удалить элемент",
                Style = (Style)Application.Current.FindResource("SecondaryButton"),
                Background = Brushes.Red,
                Foreground = Brushes.White,
                Margin = new Thickness(0, 5, 0, 10)
            };
            deleteElemBtn.Click += (s, e) =>
            {
                try
                {
                    if (MessageBox.Show("Удалить элемент?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                    {
                        var parentBlock = _sets
                            .SelectMany(s => s.Blocks)
                            .FirstOrDefault(b => b.Elements.Contains(elemData));
                        if (parentBlock != null)
                            parentBlock.Elements.Remove(elemData);
                        RefreshUI();
                    }
                }
                catch (PostgresException ex) when (ex.SqlState == "23503")
                {
                    MessageBox.Show("Прежде чем удалить (Комплект, Блок, Элемент или Заказ), удалите все проверки, связанные с ними.");
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления: {ex.Message}");
                }
            };

            sp.Children.Add(new TextBlock { Text = "Наименование:", Margin = new Thickness(0, 5, 0, 0) });
            sp.Children.Add(nameTB);
            sp.Children.Add(new TextBlock { Text = "Производитель:", Margin = new Thickness(0, 5, 0, 0) });
            sp.Children.Add(makerPanel);
            sp.Children.Add(new TextBlock { Text = "Модель:", Margin = new Thickness(0, 5, 0, 0) });
            sp.Children.Add(modelTB);
            sp.Children.Add(new TextBlock { Text = "Серийный №:", Margin = new Thickness(0, 5, 0, 0) });
            sp.Children.Add(serialTB);
            sp.Children.Add(deleteElemBtn);

            group.Content = sp;
            return group;
        }

        private void AddMaker(ComboBox targetCB)
        {
            var input = new TextBox { Width = 300 };
            var win = new Window
            {
                Content = new StackPanel { Children = { new TextBlock { Text = "Название производителя:" }, input } },
                Title = "Новый производитель",
                SizeToContent = SizeToContent.WidthAndHeight,
                Owner = Application.Current.MainWindow,
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };

            var ok = new Button { Content = "OK", Style = (Style)Application.Current.FindResource("AccentButton") };
            ok.Click += (_, _) =>
            {
                if (!string.IsNullOrWhiteSpace(input.Text))
                {
                    DataBase.DataBase.AddMaker(input.Text.Trim());
                    _makers.Clear();
                    _makers.AddRange(DataBase.DataBase.GetAllMakers());
                    targetCB.ItemsSource = null;
                    targetCB.ItemsSource = _makers;
                    targetCB.SelectedItem = _makers.Last();
                    win.Close();
                }
            };
            ((StackPanel)win.Content).Children.Add(ok);
            win.ShowDialog();
        }

        private void LoadFromExcelBtn_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Excel Files|*.xlsx;*.xls",
                Title = "Выберите файл с данными заявки"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    var order = Utils.OrderExcelParser.ParseOrderFromExcel(dialog.FileName);

                    var existingClient = _clients.FirstOrDefault(c =>
                        string.Equals(c.Company?.Trim(), order.ClientCompany?.Trim(), StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(c.Surname?.Trim(), order.ClientSurname?.Trim(), StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(c.Name?.Trim(), order.ClientName?.Trim(), StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(c.Patronymic?.Trim(), order.ClientPatronymic?.Trim(), StringComparison.OrdinalIgnoreCase));

                    Client clientToUse;
                    if (existingClient != null)
                    {
                        clientToUse = existingClient;
                    }
                    else
                    {
                        var newClient = new Client
                        {
                            Company = order.ClientCompany,
                            Surname = order.ClientSurname,
                            Name = order.ClientName,
                            Patronymic = order.ClientPatronymic,
                            Contacts = new List<Contact> { new Contact { TypeId = 1, Value = order.ClientPhone } }
                        };

                        DataBase.DataBase.AddClient(newClient);
                        _clients.Add(newClient);
                        clientToUse = newClient;
                    }

                    OrderNameTB.Text = order.Name;
                    DateOpenDP.SelectedDate = order.DateOpen;
                    DatePlanEndDP.SelectedDate = order.DatePlanEnd;

                    // ⬇️ КРИТИЧЕСКИ ВАЖНО: обновить ItemsSource и выбрать клиента
                    ClientCB.ItemsSource = null;
                    ClientCB.ItemsSource = _clients;
                    ClientCB.SelectedItem = clientToUse;

                    _sets.Clear();
                    foreach (var set in order.Sets)
                    {
                        _sets.Add(new UISet(set));
                    }

                    RefreshUI();
                    MessageBox.Show("Данные успешно загружены из Excel.");
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки: {ex.Message}");
                }
            }
        }

        private void DeleteStatusBtn_Click(object sender, RoutedEventArgs e)
        {
            if (StatusCB.SelectedItem is not StatusOrder selectedStatus)
            {
                MessageBox.Show("Выберите статус для удаления.");
                return;
            }
            if (selectedStatus.Id == 1)
            {
                MessageBox.Show("Нельзя удалить системный статус.");
                return;
            }

            var result = MessageBox.Show(
                $"Удалить статус \"{selectedStatus.Name}\"?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    DataBase.DataBase.DeleteStatusOrder(selectedStatus.Id);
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
    }

    public class UISet
    {
        public long Id { get; set; } // ← ДОБАВЛЕНО
        public string Name { get; set; } = "";
        public long MakerId { get; set; }
        public string Model { get; set; } = "";
        public string SerialNum { get; set; } = "";
        public DateTime DatePlan { get; set; } = DateTime.Now;
        public DateTime? DateFact { get; set; }
        public List<UIBlock> Blocks { get; set; } = new();

        public UISet(Set? set)
        {
            if (set != null)
            {
                Id = set.Id; // ← ДОБАВЛЕНО
                Name = set.Name;
                MakerId = set.MakerId;
                Model = set.Model;
                SerialNum = set.SerialNum;
                DatePlan = set.DatePlan;
                DateFact = set.DateFact;
                foreach (var b in set.Blocks)
                    Blocks.Add(new UIBlock(b));
            }
        }
    }

    public class UIBlock
    {
        public long Id { get; set; } // ← ДОБАВЛЕНО
        public string Name { get; set; } = "";
        public long MakerId { get; set; }
        public string Model { get; set; } = "";
        public string SerialNum { get; set; } = "";
        public List<UIElementData> Elements { get; set; } = new();

        public UIBlock(BUJDB.Models.Block? block)
        {
            if (block != null)
            {
                Id = block.Id; // ← ДОБАВЛЕНО
                Name = block.Name;
                MakerId = block.MakerId;
                Model = block.Model;
                SerialNum = block.SerialNum;
                foreach (var e in block.Elements)
                    Elements.Add(new UIElementData(e));
            }
        }
    }

    public class UIElementData
    {
        public long Id { get; set; } // ← ДОБАВЛЕНО
        public string Name { get; set; } = "";
        public long MakerId { get; set; }
        public string Model { get; set; } = "";
        public string SerialNum { get; set; } = "";

        public UIElementData(BUJDB.Models.Element? element)
        {
            if (element != null)
            {
                Id = element.Id; // ← ДОБАВЛЕНО
                Name = element.Name;
                MakerId = element.MakerId;
                Model = element.Model;
                SerialNum = element.SerialNum;
            }
        }
    }
}