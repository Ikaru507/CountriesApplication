using Microsoft.Win32;
using Model;
using Service;
using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Runtime.Intrinsics.Arm;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;

namespace CountriesApplication.Pages
{
    public partial class ProfilePage : Page
    {
        private HttpClient directClient = new HttpClient() { BaseAddress = new Uri("https://localhost:7290") };
        private ApiService apiService = new ApiService();

        private int currentUserId;
        private UserProfile currentUserProfile;

        // הדגל שיגיד לנו האם צריך לעשות Insert או Update
        private bool isNewProfile = false;

        private string currentBase64Image = "";

        public ProfilePage()
        {
            InitializeComponent();
            LoadUserProfileAsync();
        }

        // טעינת נתונים - זיהוי משתמשים חדשים וישנים
      
        private async void LoadUserProfileAsync()
        {
            if (Application.Current.Properties["LoggedInUserId"] != null)
                currentUserId = (int)Application.Current.Properties["LoggedInUserId"];
            else
                currentUserId = 1;

            try
            {
                var allUsers = await apiService.GetAllUserDetails();
                var baseUser = allUsers.FirstOrDefault(u => u.Id == currentUserId);

                if (baseUser == null)
                {
                    lblUsername.Text = "User Not Found";
                    return;
                }

                var allProfiles = await apiService.GetAllUserProfiles();
                currentUserProfile = allProfiles?.FirstOrDefault(u => u.Id == currentUserId);

                if (currentUserProfile != null)
                {
                    // משתמש ישן
                    isNewProfile = false;
                    lblUsername.Text = currentUserProfile.UserName;
                    txtBio.Text = currentUserProfile.Bio;

                    if (!string.IsNullOrEmpty(currentUserProfile.AvatarImage))
                    {
                        currentBase64Image = currentUserProfile.AvatarImage;
                        LoadImageFromBase64(currentBase64Image);
                    }
                }
                else
                {
                    // משתמש חדש! מסמנים את הדגל כ-true
                    isNewProfile = true;

                    currentUserProfile = new UserProfile
                    {
                        Id = baseUser.Id,
                        UserName = baseUser.UserName,
                        Email = baseUser.Email,
                        Password = baseUser.Password
                    };

                    lblUsername.Text = currentUserProfile.UserName;
                    txtBio.Text = "";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading profile: " + ex.Message);
            }
        }

        private void LoadImageFromBase64(string base64String)
        {
            try
            {
                //היא הופכת את מחרוזת הטקסט הארוכה בחזרה למערך של בתים(Bytes), שזה המבנה הגולמי של הקובץ כפי שהוא נשמר במקור
                byte[] binaryData = Convert.FromBase64String(base64String);
                //אנחנו יוצרים מופע חדש של אובייקט תמונה שהאפליקציה יודעת להציג
                BitmapImage bi = new BitmapImage();
                //"אני עומד להגדיר תכונות לתמונה הזאת, אל תנסה לצייר אותה עדיין".אחרי שסיימנו, EndInit אומר למערכת להתחיל בתהליך הפענוח הגרפי
                bi.BeginInit();
                //די "להזריום" את המידע הבינארי לתוך האובייקט של התמונה
                bi.StreamSource = new MemoryStream(binaryData);
                //זה אומר למערכת להוריד את כל התמונה לזיכרון בבת אחת ולסגור את הזרם(Stream).זה מונע באגים שבהם התמונה נעלמת אם הקובץ המקורי בזיכרון נמחק או משתנה
                bi.CacheOption = BitmapCacheOption.OnLoad;
                bi.EndInit();
                imgProfilePicture.Source = bi;
            }
            catch { }
        }

       
        //  בחירת תמונה והמרתה ל-Base64
    
        private void UploadImage_Click(object sender, RoutedEventArgs e)
{
    OpenFileDialog openFileDialog = new OpenFileDialog();
    openFileDialog.Title = "Select Profile Picture";
    openFileDialog.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp";

    if (openFileDialog.ShowDialog() == true)
    {
        try
        {
            // מנגנון חכם: אנחנו מכווצים את התמונה לפני שהופכים אותה לטקסט
            // אחרת הטקסט יהיה ענק ויקריס את ה-JSON ואת מסד הנתונים!
            
            BitmapImage image = new BitmapImage();
            image.BeginInit();
            image.UriSource = new Uri(openFileDialog.FileName);
            image.DecodePixelWidth = 200; // מקטינים את התמונה לגודל של תמונת פרופיל (200 פיקסלים)
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.EndInit();

            // המרת התמונה המוקטנת לפורמט קל (JPEG)
            JpegBitmapEncoder encoder = new JpegBitmapEncoder();
                    //שורה אורזת את נתוני התמונה לתוך פורמט של "פריים" ומוסיפה אותו לאובייקט ה-Encoder, שמתכונן לכווץ ולשמור את כל המידע הזה לקובץ פיזי על הדיסק
            encoder.Frames.Add(BitmapFrame.Create(image));
            encoder.QualityLevel = 80; // איכות טובה אבל שוקלת מעט
                    //אנחנו פותחים שטח אחסון זמני בזיכרון ה - RAM במקום לשמור קובץ על הדיסק.ה -using מבטיח שהזיכרון ינוקה אוטומטית ברגע שנסיים
            using (System.IO.MemoryStream ms = new System.IO.MemoryStream())
            {
                encoder.Save(ms);
                        //אנחנו מוציאים את כל המידע שכתבנו לזיכרון והופכים אותו למערך של בתים(Bytes). זה המצב הכי בסיסי של קובץ מחשב
                byte[] imageBytes = ms.ToArray();

                        //אנחנו הופכים את מערך הבתים למחרוזת טקסט ארוכה
                currentBase64Image = Convert.ToBase64String(imageBytes);
            }

            // מציגים את התמונה על המסך
            LoadImageFromBase64(currentBase64Image);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Error loading image file: " + ex.Message);
        }
    }
}

        
        //  שמירת הפרופיל והתמונה במסד הנתונים
     
        private async void SaveChanges_Click(object sender, RoutedEventArgs e)
        {
            if (currentUserProfile == null) return;

            currentUserProfile.Bio = txtBio.Text.Trim();
            currentUserProfile.AvatarImage = currentBase64Image;

            try
            {
                HttpResponseMessage response;

                // הפיצול החכם: קוראים לנתיב המתאים לפי סטטוס המשתמש
                if (isNewProfile)
                {
                    // אם זה משתמש חדש, עושים Insert
                    response = await directClient.PostAsJsonAsync("/api/Select/InsertUserProfile", currentUserProfile);
                }
                else
                {
                    // אם זה משתמש קיים, עושים Update
                    response = await directClient.PutAsJsonAsync("/api/Select/UpdateUserProfile", currentUserProfile);
                }

                if (response.IsSuccessStatusCode)
                {
                    isNewProfile = false; // אחרי השמירה הוא כבר לא משתמש חדש!
                    MessageBox.Show("Profile saved successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    string err = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"Failed to save profile.\nStatus Code: {response.StatusCode}\nServer said: {err}", "Server Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            //זוהי שגיאה בזמן ריצה(כמו חוסר באינטרנט, קובץ אקסס חסום או בעיית קוד). אנחנו משתמשים בבלוקים של try-catch כדי "לתפוס" את השגיאות האלו בזמן, למנוע מהתוכנה לקרוס, ולהציג הודעה ברורה למשתמש
            catch (Exception ex)
            {
                MessageBox.Show("Save Error: " + ex.Message);
            }
        }

        //virtual: מילה שכותבים על פונקציה במחלקת האב, שפירושה: "אני נותן כאן מימוש בסיסי, אבל אני מאפשר למחלקות הילדים שלי לשנות אותו".

//override: מילה שכותבים במחלקת הבן, שפירושה: "אני דורס ומחליף את המימוש של ה-virtual של אבא שלי כדי להתאים אותו אליי".
        private void Back_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new HomePage());
        }
    }
}