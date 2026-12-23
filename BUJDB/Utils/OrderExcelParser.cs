// BUJDB/Utils/OrderExcelParser.cs
using BUJDB.DataBase;
using BUJDB.Models;
using ClosedXML.Excel;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace BUJDB.Utils
{
    public static class OrderExcelParser
    {
        public static Order ParseOrderFromExcel(string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException("Файл не найден.");

            using var workbook = new XLWorkbook(filePath);
            var sheet = workbook.Worksheet(1);

            // === 1. Парсим клиента из C1–C3 ===
            var company = sheet.Cell("C1").Value.ToString().Trim();
            var fioRaw = sheet.Cell("C2").Value.ToString().Trim();
            var phone = sheet.Cell("C3").Value.ToString().Trim();

            var fio = fioRaw.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var client = new Client
            {
                Company = company,
                Surname = fio.Length > 0 ? fio[0] : "",
                Name = fio.Length > 1 ? fio[1] : "",
                Patronymic = fio.Length > 2 ? fio[2] : "",
                Contacts = new List<Contact>
                {
                    new Contact { TypeId = 1, Value = phone }
                }
            };

            DataBase.DataBase.AddClient(client);

            // === 2. Парсим заявку ===
            var orderName = sheet.Cell("C4").Value.ToString().Trim();
            var dateOpenStr = sheet.Cell("C5").Value.ToString().Trim();
            var datePlanEndStr = sheet.Cell("C6").Value.ToString().Trim();

            var dateOpen = ParseDate(dateOpenStr);
            var datePlanEnd = ParseDate(datePlanEndStr);

            var order = new Order
            {
                Name = orderName,
                DateOpen = dateOpen,
                DatePlanEnd = datePlanEnd,
                StatusId = 1,
                ClientCompany = company,
                ClientSurname = fio.Length > 0 ? fio[0] : "",
                ClientName = fio.Length > 1 ? fio[1] : "",
                ClientPatronymic = fio.Length > 2 ? fio[2] : "",
                ClientPhone = phone,
                Sets = new List<Set>()
            };

            // === 3. НАХОДИМ СТРОКУ С ЗАГОЛОВКОМ "Комплект" ===
            int startRow = -1;
            int lastRow = sheet.LastRowUsed()?.RowNumber() ?? 0;

            for (int r = 1; r <= lastRow; r++)
            {
                var cellValue = sheet.Cell($"B{r}").Value.ToString().Trim();
                if (cellValue.Equals("Комплект", StringComparison.OrdinalIgnoreCase))
                {
                    startRow = r + 1; // данные начинаются со следующей строки
                    break;
                }
            }

            if (startRow == -1)
                throw new InvalidOperationException("Не найден заголовок 'Комплект' в столбце B.");

            // === 4. Парсим компоненты (Set/Block/Element) ===
            Set currentSet = null;
            BUJDB.Models.Block currentBlock = null;

            for (int row = startRow; row <= lastRow; row++)
            {
                var setVal = sheet.Cell($"B{row}").Value.ToString().Trim();
                var blockVal = sheet.Cell($"C{row}").Value.ToString().Trim();
                var elemVal = sheet.Cell($"D{row}").Value.ToString().Trim();

                // Прекращаем парсинг при первой полностью пустой строке
                if (string.IsNullOrEmpty(setVal) && string.IsNullOrEmpty(blockVal) && string.IsNullOrEmpty(elemVal))
                    break;

                var makerName = sheet.Cell($"E{row}").Value.ToString().Trim();
                var model = sheet.Cell($"F{row}").Value.ToString().Trim();
                var serial = sheet.Cell($"G{row}").Value.ToString().Trim();
                var datePlanSetStr = sheet.Cell($"H{row}").Value.ToString().Trim();

                DateTime? datePlanSet = null;
                if (!string.IsNullOrEmpty(datePlanSetStr))
                    datePlanSet = ParseDate(datePlanSetStr);

                if (!string.IsNullOrEmpty(setVal))
                {
                    currentSet = new Set
                    {
                        Name = setVal,
                        Model = model,
                        SerialNum = serial,
                        DatePlan = datePlanSet ?? DateTime.Now,
                        DateFact = null,
                        MakerId = GetOrCreateMakerId(makerName),
                        Blocks = new List<BUJDB.Models.Block>()
                    };
                    order.Sets.Add(currentSet);
                    currentBlock = null;
                }
                else if (!string.IsNullOrEmpty(blockVal))
                {
                    if (currentSet == null)
                        throw new InvalidOperationException($"Block в строке {row} не может существовать без Set.");

                    currentBlock = new BUJDB.Models.Block
                    {
                        Name = blockVal,
                        Model = model,
                        SerialNum = serial,
                        MakerId = GetOrCreateMakerId(makerName),
                        Elements = new List<BUJDB.Models.Element>()
                    };
                    currentSet.Blocks.Add(currentBlock);
                }
                else if (!string.IsNullOrEmpty(elemVal))
                {
                    if (currentBlock == null)
                        throw new InvalidOperationException($"Element в строке {row} не может существовать без Block.");

                    var element = new BUJDB.Models.Element
                    {
                        Name = elemVal,
                        Model = model,
                        SerialNum = serial,
                        MakerId = GetOrCreateMakerId(makerName)
                    };
                    currentBlock.Elements.Add(element);
                }
            }

            return order;
        }

        private static DateTime ParseDate(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new FormatException("Дата не может быть пустой.");

            string[] formats = {
                "dd.MM.yyyy", "d.MM.yyyy", "dd.M.yyyy", "d.M.yyyy",
                "dd/MM/yyyy", "d/MM/yyyy",
                "dd-MM-yyyy", "yyyy-MM-dd",
                "dd.MM.yyyy HH:mm:ss", "d.MM.yyyy HH:mm:ss",
                "dd.MM.yyyy H:mm:ss", "d.MM.yyyy H:mm:ss"
            };

            if (DateTime.TryParseExact(value, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                return dt;

            throw new FormatException($"Не удалось распознать дату: '{value}'.");
        }

        private static long GetOrCreateMakerId(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return 1;

            var makers = DataBase.DataBase.GetAllMakers();
            var existing = makers.Find(m => m.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (existing != null)
                return existing.Id;

            DataBase.DataBase.AddMaker(name);
            makers = DataBase.DataBase.GetAllMakers();
            var created = makers.Find(m => m.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            return created?.Id ?? 1;
        }
    }
}