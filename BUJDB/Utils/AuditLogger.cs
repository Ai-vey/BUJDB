using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace BUJDB.Utils
{
    public static class AuditLogger
    {
        private static readonly string LogFilePath;
        private static readonly object _lock = new object();

        static AuditLogger()
        {
            // Путь: D:\DBLOG\audit.log
            string logDir = @"D:\DBLOG";
            Directory.CreateDirectory(logDir); // Создаёт папку, если не существует
            LogFilePath = Path.Combine(logDir, "audit.log");
        }

        /// <summary>
        /// Автоматически логирует изменение элемента управления
        /// </summary>
        public static void AutoLogChange(FrameworkElement element, string oldValue, string newValue)
        {
            if (string.Equals(oldValue, newValue, StringComparison.Ordinal))
                return;

            // Определяем название страницы
            string pageName = "Unknown";
            var page = FindParent<Page>(element);
            if (page != null)
                pageName = page.GetType().Name;

            // Определяем имя поля (используем Tag или Name)
            string fieldName = element.Tag?.ToString() ?? element.Name ?? "Field";

            // Получаем логин пользователя
            string userLogin = "Guest";
            if (Application.Current.MainWindow is MainWindow mainWindow && !string.IsNullOrEmpty(mainWindow.CurrentUserLogin))
            {
                userLogin = mainWindow.CurrentUserLogin;
            }

            LogChange(userLogin, pageName, fieldName, oldValue, newValue);
        }

        private static void LogChange(string userName, string pageName, string fieldName, string oldValue, string newValue)
        {
            try
            {
                string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                string logEntry = $"[{timestamp}] Пользователь: {userName} | Страница: {pageName} | Поле: {fieldName} | Старое: {oldValue} | Новое: {newValue}";

                lock (_lock)
                {
                    // Снимаем "только для чтения", если установлен
                    if (File.Exists(LogFilePath))
                    {
                        var attrs = File.GetAttributes(LogFilePath);
                        if ((attrs & FileAttributes.ReadOnly) == FileAttributes.ReadOnly)
                            File.SetAttributes(LogFilePath, attrs & ~FileAttributes.ReadOnly);
                    }

                    // Записываем в файл
                    File.AppendAllText(LogFilePath, logEntry + Environment.NewLine, System.Text.Encoding.UTF8);

                    // Ставим "только для чтения"
                    File.SetAttributes(LogFilePath, FileAttributes.ReadOnly);
                }
            }
            catch (Exception ex)
            {
                // Не показываем пользователю — чтобы не мешать работе
                // Можно записать в отладку: System.Diagnostics.Debug.WriteLine(ex);
            }
        }

        // Вспомогательный метод для поиска родителя
        private static T FindParent<T>(DependencyObject child) where T : DependencyObject
        {
            while (child != null && !(child is T))
                child = VisualTreeHelper.GetParent(child);
            return child as T;
        }
    }
}