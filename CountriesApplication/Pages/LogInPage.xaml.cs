
using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using Service;
using Model;

namespace CountriesApplication.Pages
{
    public partial class LogInPage : Page
    {
        private readonly IAPIService _apiService = new ApiService();

        public LogInPage()
        {
            InitializeComponent();
        }

        // פונקציית ה-Regex לבדיקת מבנה אימייל
        private bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;
            string strRegex = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
            return Regex.IsMatch(email, strRegex);
        }

        private async void Enter_Click(object sender, RoutedEventArgs e)
        {

            //אני מושך את הטקסט מהתיבות ומפעיל Trim() כדי למחוק רווחים מיותרים שהמשתמש אולי הקיש בטעות לפני או אחרי שם המשתמש והסיסמה.
            string input = txtUsername.Text.Trim();
            string password = txtPassword.Password.Trim();

            // 1. בדיקת שדות ריקים
            if (string.IsNullOrEmpty(input) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("נא להזין שם משתמש/אימייל וסיסמה", "חסר נתונים", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 2. בדיקת סיסמת אדמין מיוחדת (RealAdmin123)
            if (password == "RealAdmin123")
            {
                MessageBox.Show("Admin Access Granted", "Welcome Admin");
                NavigationService.Navigate(new AdminPage());
                return;
            }

            // 3. אם המשתמש הקליד משהו שנראה כמו אימייל (עם @), נבדוק אם הוא תקין לפני הפנייה לשרת
            if (input.Contains("@") && !IsValidEmail(input))
            {
                MessageBox.Show("פורמט האימייל שהזנת אינו תקין", "שגיאת קלט", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                //אני פונה לשרת ומבקש את כל רשימת המשתמשים. אני משתמש ב - await כדי שהאפליקציה לא תקפא בזמן ההמתנה לשרת.
                var allUsers = await _apiService.GetAllUserDetails();

                if (allUsers == null)
                {
                    MessageBox.Show("שגיאה בקבלת נתונים מהשרת", "Server Error");
                    return;
                }


                //זהו פרמטר שאני מעביר לפקודת ההשוואה כדי להבטיח שהכניסה למערכת תהיה "ידידותית" למשתמש(לא מחמירה לגבי אותיות גדולות / קטנות) ומאוד מהירה לביצוע על ידי המחשב
                // חיפוש גמיש: בודק התאמה גם ל-UserName וגם ל-Email
                var foundUser = allUsers.FirstOrDefault(u =>
                    (u.UserName.Equals(input, StringComparison.OrdinalIgnoreCase) ||
                     u.Email.Equals(input, StringComparison.OrdinalIgnoreCase)) &&
                     u.Password == password);

                if (foundUser != null)
                {
                    // --- עדכון זמן כניסה אחרון (הוספה מבוקשת) ---
                    foundUser.LastLogin = DateTime.Now;


                    await _apiService.UpdateUserDetails(foundUser);
                  

                    //שומר את האובייקט foundUser בתוך ה-App של האפליקציה כדי שכל הדפים האחרים יוכלו לדעת מי המשתמש שמחובר כרגע
                    (Application.Current as App).LoggedInUser = foundUser;

                    //שומר את ה - Id ב - Properties הגלובליות – זה השלב שמאפשר לך לסנן נתונים(כמו "הטיולים שלי") בצורה פשוטה בכל דפי האפליקציה
                    Application.Current.Properties["LoggedInUserId"] = foundUser.Id;

                    MessageBox.Show($"שלום, {foundUser.UserName}!");
                    NavigationService.Navigate(new HomePage());
                }
                else
                {
                    MessageBox.Show("שם משתמש/אימייל או סיסמה שגויים", "כניסה נכשלה", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"שגיאת חיבור: {ex.Message}", "שגיאת שרת");
            }
        }

        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            txtUsername.Text = string.Empty;
            txtPassword.Password = string.Empty;
        }

        private void Home_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new LandingPage());
        }
    }
}