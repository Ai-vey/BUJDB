using System.Windows;
using System.Windows.Controls;

namespace BUJDB
{
    /// <summary>
    /// Логика взаимодействия для MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public static long CurrentUserId { get; private set; } // ← добавьте это
        public string CurrentUserLogin { get; private set; }
        public MainWindow()
        {
            InitializeComponent();
            // Стартовая страница — логин
            MainFrame.Navigate(new Frames.LoginPage());
            MainFrame.Navigated += MainFrame_Navigated;

            // Скрываем кнопки по умолчанию
            BackBtn.Visibility = Visibility.Collapsed;
            MenuBtn.Visibility = Visibility.Collapsed;
        }

        /// <summary>
        /// Устанавливает текущего пользователя
        /// </summary>
        public void SetCurrentUser(string fullName, long userId, string login)
        {
            AccountTB.Text = fullName;
            CurrentUserId = userId;
            CurrentUserLogin = login;
        }

        /// <summary>
        /// Устанавливает заголовок текущей страницы
        /// </summary>
        public void SetCurrentPageTitle(string title)
        {
            CurrentPageTB.Text = $" | {title}";
        }

        private void BackBtn_Click(object sender, RoutedEventArgs e)
        {
            if (MainFrame.CanGoBack)
                MainFrame.GoBack();
        }

        private void MenuBtn_Click(object sender, RoutedEventArgs e)
        {
            // Можно открыть боковое меню или перейти на главную
            MainFrame.Navigate(new Frames.MainPage());
            BackBtn.Visibility = Visibility.Collapsed;
        }

        private void MainFrame_Navigated(object sender, System.Windows.Navigation.NavigationEventArgs e)
        {
            // Определяем текущую страницу
            bool isLoginPage = MainFrame.Content is Frames.LoginPage;
            bool isMainPage = MainFrame.Content is Frames.MainPage;

            // Кнопка "Назад" — только если можно вернуться И не на логине/главной
            BackBtn.Visibility = (MainFrame.CanGoBack && !isLoginPage && !isMainPage)
                ? Visibility.Visible
                : Visibility.Collapsed;

            // Кнопка "Меню" — видна везде, кроме логина
            MenuBtn.Visibility = isLoginPage ? Visibility.Collapsed : Visibility.Visible;

            // Обновляем заголовок
            if (MainFrame.Content is Page page)
            {
                CurrentPageTB.Text = "| " + page.Title;
            }
        }
    }
}