using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using System.Net.Http;
using System.Net.Http.Json;
using Model;
using Service;

namespace CountriesApplication.Pages
{
    public partial class SignUpPage : Page
    {
        private readonly IAPIService _apiService = new ApiService();
        private HttpClient directClient = new HttpClient() { BaseAddress = new Uri("https://localhost:7290") };

        public SignUpPage()
        {
            InitializeComponent();
        }

        // פונקציית המילוי האוטומטי
        private void AutoFill_Click(object sender, RoutedEventArgs e)
        {
            UsernameTextBox.Text = "shilat";
            PasswordBox.Password = "shilat123";
            EmailTextBox.Text = "shilat@gmail.com";
            DobPicker.SelectedDate = new DateTime(2008, 7, 17);
        }

        private bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;
            string strRegex = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
            return new Regex(strRegex).IsMatch(email);
        }

        private async void SignUp_Click(object sender, RoutedEventArgs e)
        {
            //הפעולה מסירה רווחים, טאבים או ירידות שורה מיותרים מקצוות המחרוזת כדי להבטיח שהטקסט יהיה נקי ומדויק לבדיקה מול המערכת
            string username = UsernameTextBox.Text.Trim();
            string email = EmailTextBox.Text.Trim();
            string password = PasswordBox.Password.Trim();

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Please fill in all fields!");
                return;
            }

            if (!IsValidEmail(email))
            {
                MessageBox.Show("Invalid email format!");
                return;
            }

            if (password.Length < 4)
            {
                MessageBox.Show("Password must be at least 4 characters long.");
                return;
            }

            try
            {
                var allUsers = await _apiService.GetAllUserDetails();
                if (allUsers != null && allUsers.Any(u => u.UserName.Equals(username, StringComparison.OrdinalIgnoreCase)))
                {
                    MessageBox.Show("Username already taken!");
                    return;
                }

                UserDetails newUser = new UserDetails { UserName = username, Email = email, Password = password };
                var response = await directClient.PostAsJsonAsync("/api/Select/InsertUserDetails", newUser);

                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Registration Successful!");
                    NavigationService.Navigate(new LogInPage());
                }
                else
                {
                    string err = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"Server error: {err}");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Critical Error: " + ex.Message);
            }
        }

        private void BackToHome_Click(object sender, RoutedEventArgs e) => NavigationService.Navigate(new LandingPage());
        private void LogIn_Click(object sender, RoutedEventArgs e) => NavigationService.Navigate(new LogInPage());
    }
}