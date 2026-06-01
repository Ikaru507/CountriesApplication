using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Model;
using Service;

namespace CountriesApplication.Pages
{
    public partial class SettingsPage : Page
    {
        private HttpClient directClient = new HttpClient() { BaseAddress = new Uri("https://localhost:7290") };
        private ApiService apiService = new ApiService();

        private int currentUserId;
        private UserDetails currentUserDetails;

        // "Username", "Email", "Password", או "ViewPassword"
        private string editingField = "";
        private bool isPasswordVisible = false;

        public SettingsPage()
        {
            InitializeComponent();
            LoadUserDataAsync();
        }

        
        //  טעינת נתונים לתצוגה הראשית
       



        private async void LoadUserDataAsync()
        {
            //אני ניגש למאגר הנתונים הגלובלי של האפליקציה(Properties) ושולף את ה - ID של המשתמש שהתחבר.אם משום מה לא נמצא ID(למשל אם המשתמש לא עבר תהליך התחברות תקין), אני מגדיר כברירת מחדל את המשתמש עם ID 1, כדי שהאפליקציה לא תקרוס.
            if (Application.Current.Properties["LoggedInUserId"] != null)
                //זהו "מחסן" גלובלי שבו האפליקציה יכולה לשמור נתונים קטנים(כמו ID של משתמש מחובר) שיישארו נגישים מכל עמוד באפליקציה
                currentUserId = (int)Application.Current.Properties["LoggedInUserId"];
            else
                currentUserId = 1; // Fallback

            try
            {

                //אני פונה לשרת ומקבל את כל רשימת המשתמשים. אני משתמש ב - await כי זו פעולה שלוקחת זמן(תקשורת עם השרת).
                var allUsers = await apiService.GetAllUserDetails();
                if (allUsers != null)
                {
                    //וא עובר על רשימה של אובייקטים ומחפש את הפריט הראשון שעונה על התנאי שנתתי לו
                    currentUserDetails = allUsers.FirstOrDefault(u => u.Id == currentUserId);
                    if (currentUserDetails != null)
                    {
                        lblUsername.Text = currentUserDetails.UserName;
                        lblEmail.Text = currentUserDetails.Email;
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("Error loading data: " + ex.Message); }
        }

   
        // צפייה בסיסמה (מצב אימות בלבד)
      
        private void TogglePassword_Click(object sender, RoutedEventArgs e)
        {
            if (!isPasswordVisible)
            {
                // המשתמש רוצה לצפות בסיסמה - דורשים אימות!
                editingField = "ViewPassword";
                txtEditTitle.Text = "VERIFY IDENTITY";

                // מסתירים את כל שדות הקלט החדשים, משאירים רק את אימות הסיסמה הנוכחית
                PanelNewTextValue.Visibility = Visibility.Collapsed;
                PanelNewPasswordValue.Visibility = Visibility.Collapsed;

                lblCurrentPassword.Text = "Enter Password to Reveal";
                btnSaveEdit.Content = "VERIFY"; // משנים את הטקסט של הכפתור

                OpenEditPanel();
            }
            else
            {
                // המשתמש רוצה להסתיר את הסיסמה חזרה (לא דורש אימות)
                lblPasswordDisplay.Text = "********";
                btnTogglePassword.Content = "👁️ View";
                isPasswordVisible = false;
            }
        }

        // כפתורי עריכה 
      
        private void EditUsername_Click(object sender, RoutedEventArgs e)
        {
            editingField = "Username";
            txtEditTitle.Text = "CHANGE USERNAME";

            PanelNewTextValue.Visibility = Visibility.Visible;
            PanelNewPasswordValue.Visibility = Visibility.Collapsed;

            lblNewValue.Text = "New Username";
            txtNewTextValue.Text = currentUserDetails.UserName;

            lblCurrentPassword.Text = "Verify Current Password";
            btnSaveEdit.Content = "SAVE";

            OpenEditPanel();
        }

        private void EditEmail_Click(object sender, RoutedEventArgs e)
        {
            //אני מעדכן את המשתנה editingField ומשנה את הכותרת ל - "CHANGE USERNAME" כדי שהמערכת והמשתמש ידעו מה עורכים
            editingField = "Email";
            txtEditTitle.Text = "CHANGE EMAIL ADDRESS";

            //אני מציג רק את תיבת הטקסט הרלוונטית ומסתיר שדות מיותרים כדי למנוע בלבול
            PanelNewTextValue.Visibility = Visibility.Visible;
            PanelNewPasswordValue.Visibility = Visibility.Collapsed;

            //אני מציב את שם המשתמש הנוכחי בתיבת הטקסט כדי שהמשתמש יוכל לערוך אותו בקלות
            lblNewValue.Text = "New Email Address";
            txtNewTextValue.Text = currentUserDetails.Email;

            lblCurrentPassword.Text = "Verify Current Password";
            btnSaveEdit.Content = "SAVE";

            //אני מעדכן את תווית הסיסמה כדי לבקש אימות לפני השמירה ופותח את הפאנל
            OpenEditPanel();
        }

        private void EditPassword_Click(object sender, RoutedEventArgs e)
        {
            editingField = "Password";
            txtEditTitle.Text = "CHANGE PASSWORD";

            PanelNewTextValue.Visibility = Visibility.Collapsed;
            PanelNewPasswordValue.Visibility = Visibility.Visible;

            lblCurrentPassword.Text = "Enter Old Password";
            btnSaveEdit.Content = "SAVE";

            OpenEditPanel();
        }

        private void OpenEditPanel()
        {
            MainPanel.Visibility = Visibility.Collapsed;
            EditPanel.Visibility = Visibility.Visible;

            // איפוס שדות סיסמה בכל פתיחה
            txtNewPasswordValue.Password = "";
            txtCurrentPassword.Password = "";
        }

        private void CancelEdit_Click(object sender, RoutedEventArgs e)
        {
            EditPanel.Visibility = Visibility.Collapsed;
            MainPanel.Visibility = Visibility.Visible;
        }

        private bool IsValidEmail(string email)
        {
            //לפני שאני מנסה לבדוק אם האימייל תקין, אני בודק אם הוא בכלל קיים.
            if (string.IsNullOrWhiteSpace(email)) return false;
            //אני יוצר תבנית טקסט(Regex) שמוודאת שהאימייל שהמשתמש הזין בנוי בצורה תקינה, כלומר שם משתמש, סימן שטרודל, דומיין וסיומת
            //[^@\s] זה רצף של תווים שאינם שטרודל או רווח
            string strRegex = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
            //זו הפקודה שמשווה בין הכתובת שהמשתמש הקיש לבין התבנית שהגדרנו.
            return Regex.IsMatch(email, strRegex);
        }

      
        //  שמירה / אימות 
      
        private async void SaveEdit_Click(object sender, RoutedEventArgs e)
        {
            string currentPasswordEntered = txtCurrentPassword.Password.Trim();

            // אימות סיסמה נוכחית (חובה לכל פעולה!)
            if (string.IsNullOrEmpty(currentPasswordEntered) || currentPasswordEntered != currentUserDetails.Password)
            {
                MessageBox.Show("Incorrect Current Password. Action denied.", "Security Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            //  אם זו רק פעולת חשיפת סיסמה 
            if (editingField == "ViewPassword")
            {
                lblPasswordDisplay.Text = currentUserDetails.Password; // חושף את הסיסמה!
                btnTogglePassword.Content = "🙈 Hide";
                isPasswordVisible = true;

                EditPanel.Visibility = Visibility.Collapsed;
                MainPanel.Visibility = Visibility.Visible;
                return; // יוצאים מכאן, לא שולחים כלום לשרת
            }

            //  שאר פעולות העריכה (נשלחות לשרת)
            if (editingField == "Username")
            {
                string newUsername = txtNewTextValue.Text.Trim();
                if (string.IsNullOrEmpty(newUsername)) { MessageBox.Show("Username cannot be empty."); return; }

                var allUsers = await apiService.GetAllUserDetails();
                if (allUsers != null && allUsers.Any(u => u.UserName.Equals(newUsername, StringComparison.OrdinalIgnoreCase) && u.Id != currentUserId))
                {
                    MessageBox.Show("This Username is already taken by another user!", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                currentUserDetails.UserName = newUsername;
            }
            else if (editingField == "Email")
            {
                string newEmail = txtNewTextValue.Text.Trim();
                if (!IsValidEmail(newEmail)) { MessageBox.Show("Invalid email format!"); return; }

                currentUserDetails.Email = newEmail;
            }
            else if (editingField == "Password")
            {
                string newPassword = txtNewPasswordValue.Password.Trim();
                if (newPassword.Length < 4) { MessageBox.Show("New password must be at least 4 characters long."); return; }

                currentUserDetails.Password = newPassword;
            }

            // עדכון בשרת
            try
            {
                var response = await directClient.PutAsJsonAsync("/api/Select/UpdateUserDetails", currentUserDetails);

                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show($"{editingField} updated successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                    lblUsername.Text = currentUserDetails.UserName;
                    lblEmail.Text = currentUserDetails.Email;

                    // אם שינה סיסמה כשהיא הייתה במצב "View", נסתיר אותה בחזרה כאמצעי זהירות
                    if (editingField == "Password")
                    {
                        lblPasswordDisplay.Text = "********";
                        btnTogglePassword.Content = "👁️ View";
                        isPasswordVisible = false;
                    }

                    EditPanel.Visibility = Visibility.Collapsed;
                    MainPanel.Visibility = Visibility.Visible;
                }
                else
                {
                    string err = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"Failed to update. Server said:\n{err}", "Server Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex) { MessageBox.Show("Critical Error: " + ex.Message); }
        }

    
        // חזרה
 
        private void Back_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new HomePage());
        }
    }
}
