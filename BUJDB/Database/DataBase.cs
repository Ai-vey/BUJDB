using BUJDB.Models;
using DocumentFormat.OpenXml.Office2010.Excel;
using Npgsql;
using System;
using System.Text.Json;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics.Metrics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Documents;

namespace BUJDB.DataBase
{

    public static class DataBase
    {
        /// <summary>
        /// Строка подключения берётся из переменной окружения DB_CONNECTION_STRING
        /// или из локального appsettings.json (не коммитится в Git).
        /// </summary>
        public static string ConnectionString { get; } = LoadConnectionString();

        private static string LoadConnectionString()
        {
            var env = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING");
            if (!string.IsNullOrWhiteSpace(env)) return env;

            string path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
            if (File.Exists(path))
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(path));
                if (doc.RootElement.TryGetProperty("ConnectionString", out var value))
                    return value.GetString() ?? string.Empty;
            }
            return string.Empty;
        }

        public static bool TestConnection()
        {
            try
            {
                using var conn = new NpgsqlConnection(ConnectionString);
                conn.Open();
                return conn.State == System.Data.ConnectionState.Open;
            }
            catch
            {
                return false;
            }
        }

        // Получить следующий ID для таблицы по имени
        private static long GetNextId(string tableName, string idColumnName)
        {
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new NpgsqlCommand($"SELECT COALESCE(MAX({idColumnName}), 0) + 1 FROM {tableName}", conn);
            var result = cmd.ExecuteScalar();
            return Convert.ToInt64(result);
        }

        // =============== ПОЛЬЗОВАТЕЛИ ===============

        public static void SoftDeleteUser(long userId)
        {
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new NpgsqlCommand(@"
        UPDATE tab_user 
        SET ""CheckDel"" = @checkDel 
        WHERE id_user = @id", conn);
            cmd.Parameters.AddWithValue("id", userId);
            cmd.Parameters.AddWithValue("checkDel", User.ToBytes("1"));
            cmd.ExecuteNonQuery();
        }

        public static void RestoreUser(long userId)
        {
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new NpgsqlCommand(@"
        UPDATE tab_user 
        SET ""CheckDel"" = NULL 
        WHERE id_user = @id", conn);
            cmd.Parameters.AddWithValue("id", userId);
            cmd.ExecuteNonQuery();
        }

        public static List<User> GetAllUsers(bool includeDeleted = false)
        {
            var users = new List<User>();
            if (!TestConnection())
            {
                MessageBox.Show("Нет подключения к базе данных.");
                return users;
            }
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new NpgsqlCommand(@"
        SELECT id_user, surname, name, patronomic, login, password, ""CheckDel""
        FROM tab_user", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                var checkDel = reader.IsDBNull("CheckDel") ? false : User.IsDeletedFromBytes((byte[])reader["CheckDel"]);
                if (checkDel && !includeDeleted) continue; // пропускаем удалённых

                users.Add(new User
                {
                    Id = reader.GetInt64("id_user"),
                    Surname = User.FromBytes((byte[])reader["surname"]),
                    Name = User.FromBytes((byte[])reader["name"]),
                    Patronymic = User.FromBytes((byte[])reader["patronomic"]),
                    Login = User.FromBytes((byte[])reader["login"]),
                    Password = User.FromBytes((byte[])reader["password"]),
                    IsDeleted = checkDel
                });
            }
            return users;
        }

        // BUJDB/DataBase/DataBase.cs
        public static void DeleteStatusOrder(long id)
        {
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new NpgsqlCommand("DELETE FROM tab_status_order WHERE id_status_order = @id", conn);
            cmd.Parameters.AddWithValue("id", id);
            cmd.ExecuteNonQuery();
        }

        public static void DeleteStatusCheck(long id)
        {
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new NpgsqlCommand("DELETE FROM tab_status WHERE id_status = @id", conn);
            cmd.Parameters.AddWithValue("id", id);
            cmd.ExecuteNonQuery();
        }

        public static void AddUser(User user)
        {
            if (!TestConnection())
                throw new Exception("Нет подключения к базе данных.");

            if (string.IsNullOrWhiteSpace(user.Surname) ||
                string.IsNullOrWhiteSpace(user.Name) ||
                string.IsNullOrWhiteSpace(user.Login) ||
                string.IsNullOrWhiteSpace(user.Password))
                throw new Exception("Фамилия, Имя, Логин и Пароль обязательны.");

            // Генерируем ID вручную
            user.Id = GetNextId("tab_user", "id_user");

            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new NpgsqlCommand(@"
                INSERT INTO tab_user (id_user, surname, name, patronomic, login, password)
                VALUES (@id, @surname, @name, @patronymic, @login, @password)", conn);

            cmd.Parameters.AddWithValue("id", user.Id);
            cmd.Parameters.AddWithValue("surname", User.ToBytes(user.Surname));
            cmd.Parameters.AddWithValue("name", User.ToBytes(user.Name));
            cmd.Parameters.AddWithValue("patronymic", User.ToBytes(user.Patronymic));
            cmd.Parameters.AddWithValue("login", User.ToBytes(user.Login));
            cmd.Parameters.AddWithValue("password", User.ToBytes(user.Password));

            int rowsAffected = cmd.ExecuteNonQuery();
            if (rowsAffected != 1)
                throw new Exception("Ошибка при добавлении пользователя.");
        }

        public static void UpdateUser(User user)
        {
            if (!TestConnection())
                throw new Exception("Нет подключения к базе данных.");

            if (string.IsNullOrWhiteSpace(user.Surname) ||
                string.IsNullOrWhiteSpace(user.Name) ||
                string.IsNullOrWhiteSpace(user.Login) ||
                string.IsNullOrWhiteSpace(user.Password))
                throw new Exception("Фамилия, Имя, Логин и Пароль обязательны.");

            // ID НЕ МЕНЯЕТСЯ — редактируем по существующему
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new NpgsqlCommand(@"
                UPDATE tab_user 
                SET surname = @surname, name = @name, patronomic = @patronymic, login = @login, password = @password
                WHERE id_user = @id", conn);

            cmd.Parameters.AddWithValue("id", user.Id);
            cmd.Parameters.AddWithValue("surname", User.ToBytes(user.Surname));
            cmd.Parameters.AddWithValue("name", User.ToBytes(user.Name));
            cmd.Parameters.AddWithValue("patronymic", User.ToBytes(user.Patronymic));
            cmd.Parameters.AddWithValue("login", User.ToBytes(user.Login));
            cmd.Parameters.AddWithValue("password", User.ToBytes(user.Password));

            int rowsAffected = cmd.ExecuteNonQuery();
            if (rowsAffected == 0)
                throw new Exception($"Пользователь с ID={user.Id} не найден.");
        }


        // BUJDB/Database/Database.cs — добавь в существующий класс

        public static User? AuthenticateUser(string login, string password)
        {
            if (!TestConnection())
                throw new Exception("Нет подключения к базе данных.");
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new NpgsqlCommand(@"
        SELECT id_user, surname, name, patronomic, login, password, ""CheckDel""
        FROM tab_user 
        WHERE login = @login", conn);
            cmd.Parameters.AddWithValue("login", User.ToBytes(login));
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                var checkDel = reader.IsDBNull("CheckDel") ? false : User.IsDeletedFromBytes((byte[])reader["CheckDel"]);
                if (checkDel) return null; // ← удалённый — вход запрещён

                var storedPassword = User.FromBytes((byte[])reader["password"]);
                if (storedPassword == password)
                {
                    return new User
                    {
                        Id = reader.GetInt64("id_user"),
                        Surname = User.FromBytes((byte[])reader["surname"]),
                        Name = User.FromBytes((byte[])reader["name"]),
                        Patronymic = User.FromBytes((byte[])reader["patronomic"]),
                        Login = login,
                        Password = password
                    };
                }
            }
            return null;
        }

        // =============== КЛИЕНТЫ ===============

        public static List<ContactType> GetAllContactTypes()
        {
            var types = new List<ContactType>();
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new NpgsqlCommand("SELECT id_type_contact, type_contact FROM tab_type_contact", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                types.Add(new ContactType
                {
                    Id = reader.GetInt64("id_type_contact"),
                    Name = ContactType.FromBytes((byte[])reader["type_contact"])
                });
            }
            return types;
        }

        public static void AddContactType(string typeName)
        {
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            var nextId = GetNextId("tab_type_contact", "id_type_contact");
            using var cmd = new NpgsqlCommand(@"
        INSERT INTO tab_type_contact (id_type_contact, type_contact)
        VALUES (@id, @name)", conn);
            cmd.Parameters.AddWithValue("id", nextId);
            cmd.Parameters.AddWithValue("name", ContactType.ToBytes(typeName));
            cmd.ExecuteNonQuery();
        }

        public static List<Client> GetAllClients()
        {
            var clients = new List<Client>();
            var contactTypes = GetAllContactTypes().ToDictionary(t => t.Id, t => t.Name);

            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();

            // Получаем клиентов
            using var cmdClients = new NpgsqlCommand(@"
        SELECT id_client, company, surname_client, name_client, patronomic_client
        FROM tab_client", conn);
            using var reader = cmdClients.ExecuteReader();
            while (reader.Read())
            {
                clients.Add(new Client
                {
                    Id = reader.GetInt64("id_client"),
                    Company = User.FromBytes((byte[])reader["company"]),
                    Surname = User.FromBytes((byte[])reader["surname_client"]),
                    Name = User.FromBytes((byte[])reader["name_client"]),
                    Patronymic = User.FromBytes((byte[])reader["patronomic_client"])
                });
            }
            reader.Close();

            // Получаем контакты
            using var cmdContacts = new NpgsqlCommand(@"
        SELECT id_contact_info, id_client, id_type_contact, contact_info
        FROM tab_contact_info", conn);
            using var contactReader = cmdContacts.ExecuteReader();
            var contactDict = new Dictionary<long, List<Contact>>();
            while (contactReader.Read())
            {
                var clientId = contactReader.GetInt64("id_client");
                var contact = new Contact
                {
                    Id = contactReader.GetInt64("id_contact_info"),
                    TypeId = contactReader.GetInt64("id_type_contact"),
                    Value = User.FromBytes((byte[])contactReader["contact_info"]),
                    TypeName = contactTypes.GetValueOrDefault(contactReader.GetInt64("id_type_contact"), "Неизвестен")
                };
                if (!contactDict.ContainsKey(clientId))
                    contactDict[clientId] = new List<Contact>();
                contactDict[clientId].Add(contact);
            }

            // Привязываем контакты к клиентам
            foreach (var client in clients)
            {
                if (contactDict.TryGetValue(client.Id, out var contacts))
                    client.Contacts = contacts;
            }

            return clients;
        }

        public static void AddClient(Client client)
        {
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();

            // === Проверка на дубликат (по всем 4 полям, без учёта регистра и пробелов) ===
            using (var checkCmd = new NpgsqlCommand(@"
        SELECT id_client FROM tab_client 
        WHERE company = @company 
          AND surname_client = @surname 
          AND name_client = @name 
          AND patronomic_client = @patronymic", conn))
            {
                checkCmd.Parameters.AddWithValue("company", User.ToBytes(client.Company));
                checkCmd.Parameters.AddWithValue("surname", User.ToBytes(client.Surname));
                checkCmd.Parameters.AddWithValue("name", User.ToBytes(client.Name));
                checkCmd.Parameters.AddWithValue("patronymic", User.ToBytes(client.Patronymic));

                var existingId = checkCmd.ExecuteScalar();
                if (existingId != null)
                {
                    // ⬇️ ВАЖНО: заполняем Id, даже если клиент уже есть
                    client.Id = Convert.ToInt64(existingId);
                    return;
                }
            }

            // === Добавление нового клиента ===
            var clientId = GetNextId("tab_client", "id_client");
            using (var cmd = new NpgsqlCommand(@"
        INSERT INTO tab_client (id_client, company, surname_client, name_client, patronomic_client)
        VALUES (@id, @company, @surname, @name, @patronymic)", conn))
            {
                cmd.Parameters.AddWithValue("id", clientId);
                cmd.Parameters.AddWithValue("company", User.ToBytes(client.Company));
                cmd.Parameters.AddWithValue("surname", User.ToBytes(client.Surname));
                cmd.Parameters.AddWithValue("name", User.ToBytes(client.Name));
                cmd.Parameters.AddWithValue("patronymic", User.ToBytes(client.Patronymic));
                cmd.ExecuteNonQuery();
            }
            client.Id = clientId;

            // === Сохранение контактов ===
            foreach (var contact in client.Contacts)
            {
                var contactId = GetNextId("tab_contact_info", "id_contact_info");
                using var cmdContact = new NpgsqlCommand(@"
            INSERT INTO tab_contact_info (id_contact_info, id_client, id_type_contact, contact_info)
            VALUES (@id, @clientId, @typeId, @value)", conn);
                cmdContact.Parameters.AddWithValue("id", contactId);
                cmdContact.Parameters.AddWithValue("clientId", clientId);
                cmdContact.Parameters.AddWithValue("typeId", contact.TypeId);
                cmdContact.Parameters.AddWithValue("value", User.ToBytes(contact.Value));
                cmdContact.ExecuteNonQuery();
            }
        }

        public static void DeleteClient(long clientId)
        {
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();

            // Сначала удаляем контакты
            using (var delContacts = new NpgsqlCommand("DELETE FROM tab_contact_info WHERE id_client = @clientId", conn))
            {
                delContacts.Parameters.AddWithValue("clientId", clientId);
                delContacts.ExecuteNonQuery();
            }

            // Затем удаляем самого клиента
            using (var delClient = new NpgsqlCommand("DELETE FROM tab_client WHERE id_client = @clientId", conn))
            {
                delClient.Parameters.AddWithValue("clientId", clientId);
                delClient.ExecuteNonQuery();
            }
        }

        public static void UpdateClient(Client client)
        {
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();

            // Обновляем клиента
            using var cmd = new NpgsqlCommand(@"
        UPDATE tab_client 
        SET company = @company, surname_client = @surname, name_client = @name, patronomic_client = @patronymic
        WHERE id_client = @id", conn);
            cmd.Parameters.AddWithValue("id", client.Id);
            cmd.Parameters.AddWithValue("company", User.ToBytes(client.Company));
            cmd.Parameters.AddWithValue("surname", User.ToBytes(client.Surname));
            cmd.Parameters.AddWithValue("name", User.ToBytes(client.Name));
            cmd.Parameters.AddWithValue("patronymic", User.ToBytes(client.Patronymic));
            cmd.ExecuteNonQuery();

            // Удаляем старые контакты
            using var delCmd = new NpgsqlCommand("DELETE FROM tab_contact_info WHERE id_client = @clientId", conn);
            delCmd.Parameters.AddWithValue("clientId", client.Id);
            delCmd.ExecuteNonQuery();

            // Добавляем новые
            foreach (var contact in client.Contacts)
            {
                var contactId = GetNextId("tab_contact_info", "id_contact_info");
                using var cmdContact = new NpgsqlCommand(@"
            INSERT INTO tab_contact_info (id_contact_info, id_client, id_type_contact, contact_info)
            VALUES (@id, @clientId, @typeId, @value)", conn);
                cmdContact.Parameters.AddWithValue("id", contactId);
                cmdContact.Parameters.AddWithValue("clientId", client.Id);
                cmdContact.Parameters.AddWithValue("typeId", contact.TypeId);
                cmdContact.Parameters.AddWithValue("value", User.ToBytes(contact.Value));
                cmdContact.ExecuteNonQuery();
            }
        }
        // =============== СПРАВОЧНИКИ ===============

        public static List<StatusOrder> GetAllStatusOrders()
        {
            var statuses = new List<StatusOrder>();
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new NpgsqlCommand("SELECT id_status_order, status_order FROM tab_status_order", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                statuses.Add(new StatusOrder
                {
                    Id = reader.GetInt64("id_status_order"),
                    Name = Order.FromBytes((byte[])reader["status_order"])
                });
            }
            return statuses;
        }

        public static void AddStatusOrder(string name)
        {
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            var id = GetNextId("tab_status_order", "id_status_order");
            using var cmd = new NpgsqlCommand(@"
        INSERT INTO tab_status_order (id_status_order, status_order)
        VALUES (@id, @name)", conn);
            cmd.Parameters.AddWithValue("id", id);
            cmd.Parameters.AddWithValue("name", Order.ToBytes(name));
            cmd.ExecuteNonQuery();
        }

        public static List<Maker> GetAllMakers()
        {
            var makers = new List<Maker>();
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new NpgsqlCommand("SELECT id_maker, maker FROM tab_maker", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                makers.Add(new Maker
                {
                    Id = reader.GetInt64("id_maker"),
                    Name = ContactType.FromBytes((byte[])reader["maker"])
                });
            }
            return makers;
        }

        public static void AddMaker(string name)
        {
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            var id = GetNextId("tab_maker", "id_maker");
            using var cmd = new NpgsqlCommand(@"
        INSERT INTO tab_maker (id_maker, maker)
        VALUES (@id, @name)", conn);
            cmd.Parameters.AddWithValue("id", id);
            cmd.Parameters.AddWithValue("name", ContactType.ToBytes(name));
            cmd.ExecuteNonQuery();
        }

        // =============== ЗАЯВКИ ===============

        public static List<Order> GetAllOrders()
        {
            var orders = new List<Order>();
            var clients = GetAllClients().ToDictionary(c => c.Id);
            var statuses = GetAllStatusOrders().ToDictionary(s => s.Id);
            var makers = GetAllMakers().ToDictionary(m => m.Id);

            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();

            // Загружаем заказы
            using var cmdOrders = new NpgsqlCommand(@"
    SELECT 
        o.id_order, o.num_order, o.date_open_order, o.date_plan_end_order, o.date_fact_end_order, 
        o.id_status_order, o.id_client,
        c.company,
        s.status_order
    FROM tab_order o
    LEFT JOIN tab_client c ON o.id_client = c.id_client
    LEFT JOIN tab_status_order s ON o.id_status_order = s.id_status_order", conn);
            using var reader = cmdOrders.ExecuteReader();
            while (reader.Read())
            {
                orders.Add(new Order
                {
                    Id = reader.GetInt64("id_order"),
                    Name = Order.FromBytes((byte[])reader["num_order"]),
                    DateOpen = Order.DateFromBytes((byte[])reader["date_open_order"]) ?? DateTime.Now,
                    DatePlanEnd = Order.DateFromBytes((byte[])reader["date_plan_end_order"]) ?? DateTime.Now,
                    DateFactEnd = Order.DateFromBytes((byte[])reader["date_fact_end_order"]),
                    StatusId = reader.GetInt64("id_status_order"),
                    ClientId = reader.GetInt64("id_client"),
                    ClientCompany = Order.FromBytes((byte[])reader["company"]),
                    StatusName = Order.FromBytes((byte[])reader["status_order"])
                });
            }
            reader.Close();

            // Загружаем Sets
            using var cmdSets = new NpgsqlCommand(@"
        SELECT id_set, name_set, id_maker, model, serialnum, id_order, date_plan_set, date_fact_set
        FROM tab_set", conn);
            var setsDict = new Dictionary<long, List<Set>>();
            using var setReader = cmdSets.ExecuteReader();
            while (setReader.Read())
            {
                var orderId = setReader.GetInt64("id_order");
                var set = new Set
                {
                    Id = setReader.GetInt64("id_set"),
                    Name = Order.FromBytes((byte[])setReader["name_set"]),
                    MakerId = setReader.GetInt64("id_maker"),
                    Model = Order.FromBytes((byte[])setReader["model"]),
                    SerialNum = Order.FromBytes((byte[])setReader["serialnum"]),
                    DatePlan = Order.DateFromBytes((byte[])setReader["date_plan_set"]) ?? DateTime.Now,
                    DateFact = Order.DateFromBytes((byte[])setReader["date_fact_set"])
                };
                if (!setsDict.ContainsKey(orderId)) setsDict[orderId] = new();
                setsDict[orderId].Add(set);
            }
            setReader.Close();

            // Загружаем Blocks
            using var cmdBlocks = new NpgsqlCommand(@"
        SELECT id_block, name_block, id_maker, model, serialnum, id_set, id_order
        FROM tab_block", conn);
            var blocksDict = new Dictionary<long, List<Models.Block>>();
            using var blockReader = cmdBlocks.ExecuteReader();
            while (blockReader.Read())
            {
                var setId = blockReader.GetInt64("id_set");
                var block = new Models.Block
                {
                    Id = blockReader.GetInt64("id_block"),
                    Name = Order.FromBytes((byte[])blockReader["name_block"]),
                    MakerId = blockReader.GetInt64("id_maker"),
                    Model = Order.FromBytes((byte[])blockReader["model"]),
                    SerialNum = Order.FromBytes((byte[])blockReader["serialnum"])
                };
                if (!blocksDict.ContainsKey(setId)) blocksDict[setId] = new();
                blocksDict[setId].Add(block);
            }
            blockReader.Close();

            // Загружаем Elements
            using var cmdElements = new NpgsqlCommand(@"
        SELECT id_element, name_element, id_maker, model, serialnum, id_block, id_order
        FROM tab_element", conn);
            var elementsDict = new Dictionary<long, List<Element>>();
            using var elemReader = cmdElements.ExecuteReader();
            while (elemReader.Read())
            {
                var blockId = elemReader.GetInt64("id_block");
                var elem = new Element
                {
                    Id = elemReader.GetInt64("id_element"),
                    Name = Order.FromBytes((byte[])elemReader["name_element"]),
                    MakerId = elemReader.GetInt64("id_maker"),
                    Model = Order.FromBytes((byte[])elemReader["model"]),
                    SerialNum = Order.FromBytes((byte[])elemReader["serialnum"])
                };
                if (!elementsDict.ContainsKey(blockId)) elementsDict[blockId] = new();
                elementsDict[blockId].Add(elem);
            }

            // Собираем иерархию
            foreach (var order in orders)
            {
                if (setsDict.TryGetValue(order.Id, out var sets))
                {
                    foreach (var set in sets)
                    {
                        if (blocksDict.TryGetValue(set.Id, out var blocks))
                        {
                            foreach (var block in blocks)
                            {
                                if (elementsDict.TryGetValue(block.Id, out var elements))
                                {
                                    block.Elements = elements;
                                }
                            }
                            set.Blocks = blocks;
                        }
                    }
                    order.Sets = sets;
                }
                if (clients.TryGetValue(order.ClientId, out var client))
                {
                    // Можно добавить Client в Order, если нужно
                }
            }

            return orders;
        }

        public static void AddOrder(Order order)
        {
            if (order.ClientId <= 0)
                throw new ArgumentException("ClientId должен быть указан.");

            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            var orderId = GetNextId("tab_order", "id_order");

            // Вставка заказа
            using (var cmd = new NpgsqlCommand(@"
                INSERT INTO tab_order 
                (id_order, num_order, date_open_order, date_plan_end_order, date_fact_end_order, id_status_order, id_client)
                VALUES (@id, @name, @dateOpen, @datePlanEnd, @dateFactEnd, @statusId, @clientId)", conn))
            {
                cmd.Parameters.AddWithValue("id", orderId);
                cmd.Parameters.AddWithValue("name", Order.ToBytes(order.Name));
                cmd.Parameters.AddWithValue("dateOpen", Order.DateToBytes(order.DateOpen));
                cmd.Parameters.AddWithValue("datePlanEnd", Order.DateToBytes(order.DatePlanEnd));
                cmd.Parameters.AddWithValue("dateFactEnd", Order.DateToBytes(order.DateFactEnd));
                cmd.Parameters.AddWithValue("statusId", order.StatusId);
                cmd.Parameters.AddWithValue("clientId", order.ClientId);
                cmd.ExecuteNonQuery();
            }

            // Сохранение вложенных компонентов
            SaveSets(conn, orderId, order.Sets);
        }

        public static void UpdateOrder(Order order)
        {
            if (order.ClientId <= 0)
                throw new ArgumentException("ClientId должен быть указан.");

            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();

            // === 1. Обновляем основную информацию о заказе ===
            using (var cmd = new NpgsqlCommand(@"
UPDATE tab_order 
SET num_order = @name,
    date_open_order = @dateOpen,
    date_plan_end_order = @datePlanEnd,
    date_fact_end_order = @dateFactEnd,
    id_status_order = @statusId,
    id_client = @clientId
WHERE id_order = @id", conn))
            {
                cmd.Parameters.AddWithValue("id", order.Id);
                cmd.Parameters.AddWithValue("name", Order.ToBytes(order.Name));
                cmd.Parameters.AddWithValue("dateOpen", Order.DateToBytes(order.DateOpen));
                cmd.Parameters.AddWithValue("datePlanEnd", Order.DateToBytes(order.DatePlanEnd));
                cmd.Parameters.AddWithValue("dateFactEnd", Order.DateToBytes(order.DateFactEnd));
                cmd.Parameters.AddWithValue("statusId", order.StatusId);
                cmd.Parameters.AddWithValue("clientId", order.ClientId);
                cmd.ExecuteNonQuery();
            }

            // === 2. Получаем текущие компоненты и проверки ===
            var existingSets = GetAllSetsByOrderId(conn, order.Id);
            var existingChecks = GetCheckOrdersByOrderId(order.Id);

            // === 3. Собираем ID новых компонентов ===
            var newSetIds = new HashSet<long>(order.Sets.Select(s => s.Id).Where(id => id > 0));
            var newBlockIds = new HashSet<long>(order.Sets.SelectMany(s => s.Blocks).Select(b => b.Id).Where(id => id > 0));
            var newElementIds = new HashSet<long>(order.Sets.SelectMany(s => s.Blocks).SelectMany(b => b.Elements).Select(e => e.Id).Where(id => id > 0));

            // === 4. Удаляем проверки, связанные с удалёнными компонентами ===
            var checksToDelete = new List<long>();

            foreach (var check in existingChecks.Where(c => c.SetId.HasValue))
            {
                if (!newSetIds.Contains(check.SetId.Value))
                    checksToDelete.Add(check.Id);
            }
            foreach (var check in existingChecks.Where(c => c.BlockId.HasValue))
            {
                if (!newBlockIds.Contains(check.BlockId.Value))
                    checksToDelete.Add(check.Id);
            }
            foreach (var check in existingChecks.Where(c => c.ElementId.HasValue))
            {
                if (!newElementIds.Contains(check.ElementId.Value))
                    checksToDelete.Add(check.Id);
            }

            if (checksToDelete.Any())
            {
                using var delChecksCmd = new NpgsqlCommand(@"
    DELETE FROM tab_check_order 
    WHERE id_check_order = ANY(@ids)", conn);
                delChecksCmd.Parameters.AddWithValue("ids", checksToDelete.ToArray());
                delChecksCmd.ExecuteNonQuery();
            }

            // === 5. Удаляем только удалённые компоненты ===
            var setsToDelete = existingSets.Where(s => !newSetIds.Contains(s.Id)).ToList();
            foreach (var set in setsToDelete)
            {
                using var delCmd = new NpgsqlCommand(@"
    DELETE FROM tab_element WHERE id_block = @setId;
    DELETE FROM tab_block WHERE id_set = @setId;
    DELETE FROM tab_set WHERE id_set = @setId;", conn);
                delCmd.Parameters.AddWithValue("setId", set.Id);
                delCmd.ExecuteNonQuery();
            }

            // === 6. Обновляем/добавляем компоненты ===
            foreach (var newSet in order.Sets)
            {
                if (newSet.Id > 0)
                {
                    UpdateSet(conn, newSet);
                }
                else
                {
                    AddSet(conn, order.Id, newSet);
                }
            }
        }

        // Вспомогательные методы
        private static List<Set> GetAllSetsByOrderId(NpgsqlConnection conn, long orderId)
        {
            var sets = new List<Set>();
            using var cmd = new NpgsqlCommand(@"
        SELECT id_set, name_set, id_maker, model, serialnum, date_plan_set, date_fact_set
        FROM tab_set WHERE id_order = @orderId", conn);
            cmd.Parameters.AddWithValue("orderId", orderId);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                sets.Add(new Set
                {
                    Id = reader.GetInt64("id_set"),
                    Name = Order.FromBytes((byte[])reader["name_set"]),
                    MakerId = reader.GetInt64("id_maker"),
                    Model = Order.FromBytes((byte[])reader["model"]),
                    SerialNum = Order.FromBytes((byte[])reader["serialnum"]),
                    DatePlan = Order.DateFromBytes((byte[])reader["date_plan_set"]) ?? DateTime.Now,
                    DateFact = Order.DateFromBytes((byte[])reader["date_fact_set"])
                });
            }
            reader.Close();

            foreach (var set in sets)
            {
                set.Blocks = GetAllBlocksBySetId(conn, set.Id);
            }
            return sets;
        }

        private static List<Models.Block> GetAllBlocksBySetId(NpgsqlConnection conn, long setId)
        {
            var blocks = new List<Models.Block>();
            using var cmd = new NpgsqlCommand(@"
        SELECT id_block, name_block, id_maker, model, serialnum
        FROM tab_block WHERE id_set = @setId", conn);
            cmd.Parameters.AddWithValue("setId", setId);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                blocks.Add(new Models.Block
                {
                    Id = reader.GetInt64("id_block"),
                    Name = Order.FromBytes((byte[])reader["name_block"]),
                    MakerId = reader.GetInt64("id_maker"),
                    Model = Order.FromBytes((byte[])reader["model"]),
                    SerialNum = Order.FromBytes((byte[])reader["serialnum"])
                });
            }
            reader.Close();

            foreach (var block in blocks)
            {
                block.Elements = GetAllElementsByBlockId(conn, block.Id);
            }
            return blocks;
        }

        private static List<Element> GetAllElementsByBlockId(NpgsqlConnection conn, long blockId)
        {
            var elements = new List<Element>();
            using var cmd = new NpgsqlCommand(@"
        SELECT id_element, name_element, id_maker, model, serialnum
        FROM tab_element WHERE id_block = @blockId", conn);
            cmd.Parameters.AddWithValue("blockId", blockId);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                elements.Add(new Element
                {
                    Id = reader.GetInt64("id_element"),
                    Name = Order.FromBytes((byte[])reader["name_element"]),
                    MakerId = reader.GetInt64("id_maker"),
                    Model = Order.FromBytes((byte[])reader["model"]),
                    SerialNum = Order.FromBytes((byte[])reader["serialnum"])
                });
            }
            return elements;
        }

        private static void UpdateSet(NpgsqlConnection conn, Set set)
        {
            using (var cmd = new NpgsqlCommand(@"
        UPDATE tab_set 
        SET name_set = @name, id_maker = @makerId, model = @model, serialnum = @serial, 
            date_plan_set = @datePlan, date_fact_set = @dateFact
        WHERE id_set = @id", conn))
            {
                cmd.Parameters.AddWithValue("id", set.Id);
                cmd.Parameters.AddWithValue("name", Order.ToBytes(set.Name));
                cmd.Parameters.AddWithValue("makerId", set.MakerId);
                cmd.Parameters.AddWithValue("model", Order.ToBytes(set.Model));
                cmd.Parameters.AddWithValue("serial", Order.ToBytes(set.SerialNum));
                cmd.Parameters.AddWithValue("datePlan", Order.DateToBytes(set.DatePlan));
                cmd.Parameters.AddWithValue("dateFact", Order.DateToBytes(set.DateFact));
                cmd.ExecuteNonQuery();
            }

            var existingBlocks = GetAllBlocksBySetId(conn, set.Id);
            var existingBlockIds = new HashSet<long>(existingBlocks.Select(b => b.Id));

            foreach (var block in set.Blocks)
            {
                if (block.Id > 0 && existingBlockIds.Contains(block.Id))
                {
                    using (var cmd = new NpgsqlCommand(@"
                UPDATE tab_block 
                SET name_block = @name, id_maker = @makerId, model = @model, serialnum = @serial
                WHERE id_block = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("id", block.Id);
                        cmd.Parameters.AddWithValue("name", Order.ToBytes(block.Name));
                        cmd.Parameters.AddWithValue("makerId", block.MakerId);
                        cmd.Parameters.AddWithValue("model", Order.ToBytes(block.Model));
                        cmd.Parameters.AddWithValue("serial", Order.ToBytes(block.SerialNum));
                        cmd.ExecuteNonQuery();
                    }

                    var existingElements = GetAllElementsByBlockId(conn, block.Id);
                    var existingElemIds = new HashSet<long>(existingElements.Select(e => e.Id));

                    foreach (var elem in block.Elements)
                    {
                        if (elem.Id > 0 && existingElemIds.Contains(elem.Id))
                        {
                            using (var cmd = new NpgsqlCommand(@"
                        UPDATE tab_element 
                        SET name_element = @name, id_maker = @makerId, model = @model, serialnum = @serial
                        WHERE id_element = @id", conn))
                            {
                                cmd.Parameters.AddWithValue("id", elem.Id);
                                cmd.Parameters.AddWithValue("name", Order.ToBytes(elem.Name));
                                cmd.Parameters.AddWithValue("makerId", elem.MakerId);
                                cmd.Parameters.AddWithValue("model", Order.ToBytes(elem.Model));
                                cmd.Parameters.AddWithValue("serial", Order.ToBytes(elem.SerialNum));
                                cmd.ExecuteNonQuery();
                            }
                        }
                        else
                        {
                            AddElement(conn, block.Id, set.OrderId, elem);
                        }
                    }
                }
                else
                {
                    AddBlock(conn, set.Id, set.OrderId, block);
                }
            }
        }

        private static void AddSet(NpgsqlConnection conn, long orderId, Set set)
        {
            var setId = GetNextId("tab_set", "id_set");
            using (var cmd = new NpgsqlCommand(@"
        INSERT INTO tab_set 
        (id_set, name_set, id_maker, model, serialnum, id_order, date_plan_set, date_fact_set)
        VALUES (@id, @name, @makerId, @model, @serial, @orderId, @datePlan, @dateFact)", conn))
            {
                cmd.Parameters.AddWithValue("id", setId);
                cmd.Parameters.AddWithValue("name", Order.ToBytes(set.Name));
                cmd.Parameters.AddWithValue("makerId", set.MakerId);
                cmd.Parameters.AddWithValue("model", Order.ToBytes(set.Model));
                cmd.Parameters.AddWithValue("serial", Order.ToBytes(set.SerialNum));
                cmd.Parameters.AddWithValue("orderId", orderId);
                cmd.Parameters.AddWithValue("datePlan", Order.DateToBytes(set.DatePlan));
                cmd.Parameters.AddWithValue("dateFact", Order.DateToBytes(set.DateFact));
                cmd.ExecuteNonQuery();
            }
            set.Id = setId;
            set.OrderId = orderId;
            foreach (var block in set.Blocks)
            {
                AddBlock(conn, setId, orderId, block);
            }
        }

        private static void AddBlock(NpgsqlConnection conn, long setId, long orderId, Models.Block block)
        {
            // Проверка: существует ли заказ
            if (!OrderExists(conn, orderId))
                throw new InvalidOperationException($"Заказ с ID {orderId} не найден.");

            var blockId = GetNextId("tab_block", "id_block");
            using (var cmd = new NpgsqlCommand(@"
        INSERT INTO tab_block 
        (id_block, name_block, id_maker, model, serialnum, id_set, id_order)
        VALUES (@id, @name, @makerId, @model, @serial, @setId, @orderId)", conn))
            {
                cmd.Parameters.AddWithValue("id", blockId);
                cmd.Parameters.AddWithValue("name", Order.ToBytes(block.Name));
                cmd.Parameters.AddWithValue("makerId", block.MakerId);
                cmd.Parameters.AddWithValue("model", Order.ToBytes(block.Model));
                cmd.Parameters.AddWithValue("serial", Order.ToBytes(block.SerialNum));
                cmd.Parameters.AddWithValue("setId", setId);
                cmd.Parameters.AddWithValue("orderId", orderId);
                cmd.ExecuteNonQuery();
            }
            block.Id = blockId;
            block.OrderId = orderId;
            foreach (var elem in block.Elements)
            {
                AddElement(conn, blockId, orderId, elem);
            }
        }

        private static bool OrderExists(NpgsqlConnection conn, long orderId)
        {
            using var cmd = new NpgsqlCommand("SELECT 1 FROM tab_order WHERE id_order = @id", conn);
            cmd.Parameters.AddWithValue("id", orderId);
            return cmd.ExecuteScalar() != null;
        }

        private static void AddElement(NpgsqlConnection conn, long blockId, long orderId, Element elem)
        {
            var elemId = GetNextId("tab_element", "id_element");
            using (var cmd = new NpgsqlCommand(@"
        INSERT INTO tab_element 
        (id_element, name_element, id_maker, model, serialnum, id_block, id_order)
        VALUES (@id, @name, @makerId, @model, @serial, @blockId,  @orderId)", conn))
            {
                cmd.Parameters.AddWithValue("id", elemId);
                cmd.Parameters.AddWithValue("name", Order.ToBytes(elem.Name));
                cmd.Parameters.AddWithValue("makerId", elem.MakerId);
                cmd.Parameters.AddWithValue("model", Order.ToBytes(elem.Model));
                cmd.Parameters.AddWithValue("serial", Order.ToBytes(elem.SerialNum));
                cmd.Parameters.AddWithValue("blockId", blockId);
                cmd.Parameters.AddWithValue("orderId", orderId);
                cmd.ExecuteNonQuery();
            }
            elem.Id = elemId;
            elem.OrderId = orderId;
        }

        private static void SaveSets(NpgsqlConnection conn, long orderId, List<Set> sets)
        {
            foreach (var set in sets)
            {
                // Проверка: существует ли makerId в tab_maker
                if (!MakerExists(conn, set.MakerId))
                    throw new InvalidOperationException($"Производитель с ID {set.MakerId} не найден.");

                var setId = GetNextId("tab_set", "id_set");
                using (var cmd = new NpgsqlCommand(@"
            INSERT INTO tab_set 
            (id_set, name_set, id_maker, model, serialnum, id_order, date_plan_set, date_fact_set)
            VALUES (@id, @name, @makerId, @model, @serial, @orderId, @datePlan, @dateFact)", conn))
                {
                    cmd.Parameters.AddWithValue("id", setId);
                    cmd.Parameters.AddWithValue("name", Order.ToBytes(set.Name));
                    cmd.Parameters.AddWithValue("makerId", set.MakerId); // ← Убедитесь, что это реальный ID!
                    cmd.Parameters.AddWithValue("model", Order.ToBytes(set.Model));
                    cmd.Parameters.AddWithValue("serial", Order.ToBytes(set.SerialNum));
                    cmd.Parameters.AddWithValue("orderId", orderId);
                    cmd.Parameters.AddWithValue("datePlan", Order.DateToBytes(set.DatePlan));
                    cmd.Parameters.AddWithValue("dateFact", Order.DateToBytes(set.DateFact));
                    cmd.ExecuteNonQuery();
                }

                foreach (var block in set.Blocks)
                {
                    // Проверка для блока
                    if (!MakerExists(conn, block.MakerId))
                        throw new InvalidOperationException($"Производитель с ID {block.MakerId} не найден.");

                    var blockId = GetNextId("tab_block", "id_block");
                    using (var cmd = new NpgsqlCommand(@"
                INSERT INTO tab_block 
                (id_block, name_block, id_maker, model, serialnum, id_set, id_order)
                VALUES (@id, @name, @makerId, @model, @serial, @setId, @orderId)", conn))
                    {
                        cmd.Parameters.AddWithValue("id", blockId);
                        cmd.Parameters.AddWithValue("name", Order.ToBytes(block.Name));
                        cmd.Parameters.AddWithValue("makerId", block.MakerId);
                        cmd.Parameters.AddWithValue("model", Order.ToBytes(block.Model));
                        cmd.Parameters.AddWithValue("serial", Order.ToBytes(block.SerialNum));
                        cmd.Parameters.AddWithValue("setId", setId);
                        cmd.Parameters.AddWithValue("orderId", orderId);
                        cmd.ExecuteNonQuery();
                    }

                    foreach (var elem in block.Elements)
                    {
                        // Проверка для элемента
                        if (!MakerExists(conn, elem.MakerId))
                            throw new InvalidOperationException($"Производитель с ID {elem.MakerId} не найден.");

                        var elemId = GetNextId("tab_element", "id_element");
                        using (var cmd = new NpgsqlCommand(@"
                    INSERT INTO tab_element 
                    (id_element, name_element, id_maker, model, serialnum, id_block, id_order)
                    VALUES (@id, @name, @makerId, @model, @serial, @blockId, @orderId)", conn))
                        {
                            cmd.Parameters.AddWithValue("id", elemId);
                            cmd.Parameters.AddWithValue("name", Order.ToBytes(elem.Name));
                            cmd.Parameters.AddWithValue("makerId", elem.MakerId);
                            cmd.Parameters.AddWithValue("model", Order.ToBytes(elem.Model));
                            cmd.Parameters.AddWithValue("serial", Order.ToBytes(elem.SerialNum));
                            cmd.Parameters.AddWithValue("blockId", blockId);
                            cmd.Parameters.AddWithValue("orderId", orderId);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
            }
        }

        // Вспомогательный метод
        private static bool MakerExists(NpgsqlConnection conn, long makerId)
        {
            using var cmd = new NpgsqlCommand("SELECT 1 FROM tab_maker WHERE id_maker = @id", conn);
            cmd.Parameters.AddWithValue("id", makerId);
            return cmd.ExecuteScalar() != null;
        }

        public static void DeleteOrder(long orderId)
        {
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new NpgsqlCommand(@"
        DELETE FROM tab_element WHERE id_order = @orderId;
        DELETE FROM tab_block WHERE id_order = @orderId;
        DELETE FROM tab_set WHERE id_order = @orderId;
        DELETE FROM tab_order WHERE id_order = @orderId;", conn);
            cmd.Parameters.AddWithValue("orderId", orderId);
            cmd.ExecuteNonQuery();
        }


        // =============== МЕТОДИКИ (tab_check) ===============

        public static List<CheckMethod> GetAllCheckMethods()
        {
            var methods = new List<CheckMethod>();
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new NpgsqlCommand("SELECT id_check, \"check\" FROM tab_check", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                methods.Add(new CheckMethod
                {
                    Id = reader.GetInt64("id_check"),
                    Name = CheckMethod.FromBytes((byte[])reader["check"])
                });
            }
            return methods;
        }

        public static void AddCheckMethod(string name)
        {
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            var id = GetNextId("tab_check", "id_check");
            using var cmd = new NpgsqlCommand(@"
        INSERT INTO tab_check (id_check, ""check"")
        VALUES (@id, @name)", conn);
            cmd.Parameters.AddWithValue("id", id);
            cmd.Parameters.AddWithValue("name", CheckMethod.ToBytes(name));
            cmd.ExecuteNonQuery();
        }

        public static void UpdateCheckMethod(long id, string name)
        {
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new NpgsqlCommand(@"
        UPDATE tab_check 
        SET ""check"" = @name 
        WHERE id_check = @id", conn);
            cmd.Parameters.AddWithValue("id", id);
            cmd.Parameters.AddWithValue("name", CheckMethod.ToBytes(name));
            cmd.ExecuteNonQuery();
        }

        public static void DeleteCheckMethod(long id)
        {
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new NpgsqlCommand("DELETE FROM tab_check WHERE id_check = @id", conn);
            cmd.Parameters.AddWithValue("id", id);
            cmd.ExecuteNonQuery();
        }

        // =============== ПРОВЕРКИ (tab_check_order) ===============

        public static List<CheckOrder> GetCheckOrdersByOrderId(long orderId)
        {
            var orders = new List<CheckOrder>();
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new NpgsqlCommand(@"
        SELECT id_check_order, id_order, id_set, id_block, id_element, 
               id_user, id_check, id_status, date_plan_end_check, date_fact_end_check, description
        FROM tab_check_order
        WHERE id_order = @orderId", conn);
            cmd.Parameters.AddWithValue("orderId", orderId);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                orders.Add(new CheckOrder
                {
                    Id = reader.GetInt64("id_check_order"),
                    OrderId = reader.GetInt64("id_order"),
                    SetId = reader.IsDBNull("id_set") ? null : (long?)reader.GetInt64("id_set"),
                    BlockId = reader.IsDBNull("id_block") ? null : (long?)reader.GetInt64("id_block"),
                    ElementId = reader.IsDBNull("id_element") ? null : (long?)reader.GetInt64("id_element"),
                    UserId = reader.GetInt64("id_user"),
                    CheckId = reader.GetInt64("id_check"),
                    StatusId = reader.GetInt64("id_status"),
                    DatePlanEnd = Order.DateFromBytes((byte[])reader["date_plan_end_check"]) ?? DateTime.Now,
                    DateFactEnd = Order.DateFromBytes((byte[])reader["date_fact_end_check"]),
                    Description = Order.FromBytes((byte[])reader["description"])
                });
            }
            return orders;
        }

        public static void AddCheckOrder(CheckOrder order)
        {
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            var id = GetNextId("tab_check_order", "id_check_order");
            using var cmd = new NpgsqlCommand(@"
        INSERT INTO tab_check_order 
        (id_check_order, id_order, id_set, id_block, id_element, id_user, id_check, id_status, date_plan_end_check, date_fact_end_check, description)
        VALUES (@id, @orderId, @setId, @blockId, @elemId, @userId, @checkId, @statusId, @datePlan, @dateFact, @desc)", conn);

            cmd.Parameters.AddWithValue("id", id);
            cmd.Parameters.AddWithValue("orderId", order.OrderId);
            cmd.Parameters.AddWithValue("setId", order.SetId ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("blockId", order.BlockId ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("elemId", order.ElementId ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("userId", order.UserId);
            cmd.Parameters.AddWithValue("checkId", order.CheckId);
            cmd.Parameters.AddWithValue("statusId", order.StatusId);
            cmd.Parameters.AddWithValue("datePlan", Order.DateToBytes(order.DatePlanEnd));
            cmd.Parameters.AddWithValue("dateFact", Order.DateToBytes(order.DateFactEnd));
            cmd.Parameters.AddWithValue("desc", Order.ToBytes(order.Description));
            cmd.ExecuteNonQuery();
        }


        public static List<Status> GetAllStatuses()
        {
            var statuses = new List<Status>();
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new NpgsqlCommand("SELECT id_status, status FROM tab_status", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                statuses.Add(new Status
                {
                    Id = reader.GetInt64("id_status"),
                    Name = Order.FromBytes((byte[])reader["status"])
                });
            }
            return statuses;
        }

        public static void AddStatus(string name)
        {
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            var id = GetNextId("tab_status", "id_status");
            using var cmd = new NpgsqlCommand(@"
        INSERT INTO tab_status (id_status, status)
        VALUES (@id, @name)", conn);
            cmd.Parameters.AddWithValue("id", id);
            cmd.Parameters.AddWithValue("name", Order.ToBytes(name));
            cmd.ExecuteNonQuery();
        }

        public static List<CheckView> GetAllCheckViews()
        {
            var checks = new List<CheckView>();
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new NpgsqlCommand(@"
        SELECT 
            co.id_check_order,
            o.num_order,
            o.date_open_order,
            s.name_set, s.model AS set_model, s.serialnum AS set_serial, mk_s.maker AS set_maker,
            b.name_block, b.model AS block_model, b.serialnum AS block_serial, mk_b.maker AS block_maker,
            e.name_element, e.model AS elem_model, e.serialnum AS elem_serial, mk_e.maker AS elem_maker,
            ch.""check"",
            st.status,
            st.id_status,
            u.surname,
            u.name,
            co.date_plan_end_check
        FROM tab_check_order co
        JOIN tab_order o ON co.id_order = o.id_order
        LEFT JOIN tab_set s ON co.id_set = s.id_set
        LEFT JOIN tab_maker mk_s ON s.id_maker = mk_s.id_maker
        LEFT JOIN tab_block b ON co.id_block = b.id_block
        LEFT JOIN tab_maker mk_b ON b.id_maker = mk_b.id_maker
        LEFT JOIN tab_element e ON co.id_element = e.id_element
        LEFT JOIN tab_maker mk_e ON e.id_maker = mk_e.id_maker
        JOIN tab_check ch ON co.id_check = ch.id_check
        JOIN tab_status st ON co.id_status = st.id_status
        JOIN tab_user u ON co.id_user = u.id_user
        ORDER BY co.id_check_order", conn);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                var orderName = Order.FromBytes((byte[])reader["num_order"]);
                var orderDate = Order.DateFromBytes((byte[])reader["date_open_order"]) ?? DateTime.Now;
                var checkName = CheckMethod.FromBytes((byte[])reader["check"]);
                var statusName = Order.FromBytes((byte[])reader["status"]);
                var statusId = reader.GetInt64("id_status");
                var userName = $"{Order.FromBytes((byte[])reader["surname"])} {Order.FromBytes((byte[])reader["name"])}";
                var datePlanEnd = Order.DateFromBytes((byte[])reader["date_plan_end_check"]) ?? DateTime.Now;

                // Определяем устройство и его атрибуты
                string device = "—", model = "—", maker = "—", serial = "—";

                if (!reader.IsDBNull("name_element"))
                {
                    device = Order.FromBytes((byte[])reader["name_element"]);
                    model = Order.FromBytes((byte[])reader["elem_model"]);
                    serial = Order.FromBytes((byte[])reader["elem_serial"]);
                    maker = Order.FromBytes((byte[])reader["elem_maker"]);
                }
                else if (!reader.IsDBNull("name_block"))
                {
                    device = Order.FromBytes((byte[])reader["name_block"]);
                    model = Order.FromBytes((byte[])reader["block_model"]);
                    serial = Order.FromBytes((byte[])reader["block_serial"]);
                    maker = Order.FromBytes((byte[])reader["block_maker"]);
                }
                else if (!reader.IsDBNull("name_set"))
                {
                    device = Order.FromBytes((byte[])reader["name_set"]);
                    model = Order.FromBytes((byte[])reader["set_model"]);
                    serial = Order.FromBytes((byte[])reader["set_serial"]);
                    maker = Order.FromBytes((byte[])reader["set_maker"]);
                }

                checks.Add(new CheckView
                {
                    CheckOrderId = reader.GetInt64("id_check_order"),
                    OrderName = orderName,
                    OrderDateOpenStr = orderDate.ToString("dd.MM.yyyy"),
                    Device = device,
                    Model = model,
                    Maker = maker,
                    SerialNum = serial,
                    CheckName = checkName,
                    StatusName = statusName,
                    StatusId = statusId,
                    DatePlanEnd = datePlanEnd,
                    UserName = userName,
                    DatePlanEndStr = Order.DateFromBytes((byte[])reader["date_plan_end_check"])?.ToString("dd.MM.yyyy") ?? "—"
                });
            }
            return checks;
        }

        public static CheckOrder GetCheckOrderById(long id)
        {
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new NpgsqlCommand(@"
        SELECT id_order, id_set, id_block, id_element, id_user, id_check, id_status,
               date_plan_end_check, date_fact_end_check, description
        FROM tab_check_order
        WHERE id_check_order = @id", conn);
            cmd.Parameters.AddWithValue("id", id);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return new CheckOrder
                {
                    Id = id,
                    OrderId = reader.GetInt64("id_order"),
                    SetId = reader.IsDBNull("id_set") ? null : (long?)reader.GetInt64("id_set"),
                    BlockId = reader.IsDBNull("id_block") ? null : (long?)reader.GetInt64("id_block"),
                    ElementId = reader.IsDBNull("id_element") ? null : (long?)reader.GetInt64("id_element"),
                    UserId = reader.GetInt64("id_user"),
                    CheckId = reader.GetInt64("id_check"),
                    StatusId = reader.GetInt64("id_status"),
                    DatePlanEnd = Order.DateFromBytes((byte[])reader["date_plan_end_check"]) ?? DateTime.Now,
                    DateFactEnd = Order.DateFromBytes((byte[])reader["date_fact_end_check"]),
                    Description = Order.FromBytes((byte[])reader["description"])
                };
            }
            throw new KeyNotFoundException($"Проверка с ID={id} не найдена.");
        }

        public static void UpdateCheckOrder(CheckOrder order)
        {
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new NpgsqlCommand(@"
        UPDATE tab_check_order 
        SET id_order = @orderId,
            id_set = @setId,
            id_block = @blockId,
            id_element = @elemId,
            id_user = @userId,
            id_check = @checkId,
            id_status = @statusId,
            date_plan_end_check = @datePlan,
            date_fact_end_check = @dateFact,
            description = @desc
        WHERE id_check_order = @id", conn);

            cmd.Parameters.AddWithValue("id", order.Id);
            cmd.Parameters.AddWithValue("orderId", order.OrderId);
            cmd.Parameters.AddWithValue("setId", order.SetId ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("blockId", order.BlockId ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("elemId", order.ElementId ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("userId", order.UserId);
            cmd.Parameters.AddWithValue("checkId", order.CheckId);
            cmd.Parameters.AddWithValue("statusId", order.StatusId);
            cmd.Parameters.AddWithValue("datePlan", Order.DateToBytes(order.DatePlanEnd));
            cmd.Parameters.AddWithValue("dateFact", Order.DateToBytes(order.DateFactEnd));
            cmd.Parameters.AddWithValue("desc", Order.ToBytes(order.Description));
            cmd.ExecuteNonQuery();
        }

        public static void DeleteCheckOrder(long id)
        {
            using var conn = new NpgsqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new NpgsqlCommand("DELETE FROM tab_check_order WHERE id_check_order = @id", conn);
            cmd.Parameters.AddWithValue("id", id);
            cmd.ExecuteNonQuery();
        }
    }
}
