using System;
using System.Data.Entity;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Velosiped;

namespace Velosiped.Views
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginTextBox.Text.Trim();
            string password = PasswordBox.Password.Trim();

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Пожалуйста, введите логин и пароль.", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var db = new StroyMaterialyEntities())
                {
                    var user = db.Users
                        .Include(u => u.Roles)
                        .FirstOrDefault(u => u.Login == login && u.Password == password);

                    if (user == null)
                    {
                        Debug.WriteLine($"[Auth] Неудачная попытка входа: {login}");
                        MessageBox.Show("Неверный логин или пароль. Проверьте введённые данные и повторите попытку.",
                            "Ошибка авторизации", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    Session.CurrentUser = user;
                    Debug.WriteLine($"[Auth] Успешный вход: {user.FullName} ({user.Roles.RoleName})");
                    OpenCatalog();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[DB Error] {ex}");
                MessageBox.Show($"Ошибка подключения к базе данных:\n{ex.Message}",
                    "Критическая ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GuestButton_Click(object sender, RoutedEventArgs e)
        {
            Session.CurrentUser = null;
            Debug.WriteLine("[Auth] Вход выполнен в режиме Гостя");
            OpenCatalog();
        }

        private void OpenCatalog()
        {
            var catalog = new CatalogWindow();
            catalog.Show();
            Close();
        }
    }
}
