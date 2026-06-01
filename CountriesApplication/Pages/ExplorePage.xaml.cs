using Microsoft.Win32;
using Model;
using Service;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Net.NetworkInformation;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace CountriesApplication.Pages
{
    public partial class ExplorePage : Page
    {
        private ApiService apiService = new ApiService();
        private int currentUserId;

        public ExplorePage()
        {
            InitializeComponent();
            LoadData();

            // שליפת מזהה המשתמש המחובר כרגע
            if (Application.Current.Properties["LoggedInUserId"] is int id)
                currentUserId = id;
            else
                currentUserId = 1; // ברירת מחדל לבדיקות
        }

        private async void LoadData()
        {
            try
            {
                cbContinents.ItemsSource = await apiService.GetAllContinents();
                cbWeather.ItemsSource = await apiService.GetAllWeather();
                cbLanguages.ItemsSource = await apiService.GetAllLanguages();
                cbCategories.ItemsSource = await apiService.GetAllCategory();
            }
            catch { }
        }

        
        // פותח ישירות את החלון החדש
       
        private void ShowPlan_Click(object sender, RoutedEventArgs e)
        {
            Windows.AddTripWindow tripWin = new Windows.AddTripWindow(currentUserId);
            tripWin.ShowDialog();
        }

     
        // סינון מדינות 
        
        private void Filter_Toggle(object sender, RoutedEventArgs e)
        {
            if (cbContinents == null) return;
            cbContinents.Visibility = chkContinent.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            cbWeather.Visibility = chkWeather.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            cbLanguages.Visibility = chkLanguage.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            cbCategories.Visibility = chkCategory.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        }

        private async void SearchCountries_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var allCountries = await apiService.GetAllCountries();
                IEnumerable<Countries> filtered = allCountries;

                // יצירת לקוח ישיר לעקיפת הנתיבים השגויים ב-ApiService
                var directClient = new HttpClient() { BaseAddress = new Uri("https://localhost:7290") };

                // סינון לפי יבשת
                if (chkContinent.IsChecked == true && cbContinents.SelectedItem != null)
                {
                    int selectedContinentId = ((Continents)cbContinents.SelectedItem).Id;
                    filtered = filtered.Where(c => c.Continent != null && c.Continent.Id == selectedContinentId);
                }

                // סינון לפי שפה (נתיב מתוקן ל-SelectController)
                if (chkLanguage.IsChecked == true && cbLanguages.SelectedItem != null)
                {
                    int selectedLangId = ((Languages)cbLanguages.SelectedItem).Id;
                    var langCountries = await directClient.GetFromJsonAsync<Languages_CountriesList>("/api/Select/LanguagesCountriesSelector");

                    if (langCountries != null)
                    {
                        var matchingIds = langCountries.Where(lc => lc.LanguageId != null && lc.LanguageId.Id == selectedLangId)
                                       .Select(lc => lc.CountryId.Id).ToList();
                        filtered = filtered.Where(c => matchingIds.Contains(c.Id));
                    }
                }

                // סינון לפי מזג אוויר (נתיב מתוקן ל-SelectController)
                if (chkWeather.IsChecked == true && cbWeather.SelectedItem != null)
                {
                    int selectedWeatherId = ((Weather)cbWeather.SelectedItem).Id;
                    var weatherCountries = await directClient.GetFromJsonAsync<Weather_CountriesList>("/api/Select/WeatherCountriesSelector");

                    if (weatherCountries != null)
                    {
                        var matchingIds = weatherCountries.Where(wc => wc.Weather != null && wc.Weather.Id == selectedWeatherId)
                                         .Select(wc => wc.Country.Id).ToList();
                        filtered = filtered.Where(c => matchingIds.Contains(c.Id));
                    }
                }

                var results = filtered.ToList();

                // הצגת תוצאות בתוך ה-ListBox
                if (results.Count > 0)
                {
                    lbFilteredCountries.ItemsSource = results;
                    lbFilteredCountries.Visibility = Visibility.Visible;
                }
                else
                {
                    lbFilteredCountries.ItemsSource = null;
                    lbFilteredCountries.Visibility = Visibility.Collapsed;
                    MessageBox.Show("No countries match your exact selection.", "No Matches", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Search Error: " + ex.Message);
            }
        }

        //  זיהוי תמונה 
       
        private async void ScanImage_Click(object sender, RoutedEventArgs e)
        {
            //אני מגדיר חלון שיפתח למשתמש ומגביל אותו לראות רק קבצי תמונה(JPG, PNG, JPEG), כדי למנוע טעויות
            OpenFileDialog op = new OpenFileDialog();
            op.Filter = "Images|*.jpg;*.png;*.jpeg";
            if (op.ShowDialog() == true)
            {
                //ם המשתמש בחר תמונה ולחץ "אישור", אני מציג את התמונה בתוך האפליקציה(imgToIdentify) ומשנה את הטקסט ל-"Analyzing..." כדי שהמשתמש ידע שהתהליך התחיל
                imgToIdentify.Source = new BitmapImage(new Uri(op.FileName));
                lblVisionResult.Text = "Analyzing...";

                //שולחת את הקובץ לשרת בינה מלאכותית. בגלל שזה תהליך אינטרנטי שלוקח זמן, אני משתמש ב-await כדי שהאפליקציה לא תיתקע בזמן הניתוח
                string landmark = await CallVisionApi(op.FileName);
                lblVisionResult.Text = "Identified: " + landmark;
            }
        }

        private readonly string _googleApiKey = "AIzaSyB49cH_eu_3Ocy3QR6jfJWTPuwU9WqH0Js";

        // 2. הפונקציה המעודכנת לזיהוי תמונות
        private async Task<string> CallVisionApi(string path)
        {
            try
            {
                //זהו ייצוג של תמונה כרצף ארוך מאוד של תווים טקסטואליים שהאינטרנט יודע להעביר בקלות
                byte[] bytes = File.ReadAllBytes(path);
                string base64 = Convert.ToBase64String(bytes);

                //אובייקט שאומר לגוגל: "הנה תמונה, בבקשה תשתמש בפיצ'ר שנקרא LANDMARK_DETECTION (זיהוי אתרים מפורסמים) ותחזיר לי רק את התוצאה הכי טובה
                var body = new
                {
                    requests = new[]
                    {
                new
                {
                    image = new { content = base64 },
                    features = new[] { new { type = "LANDMARK_DETECTION", maxResults = 1 } }
                }
            }
                };

                using (HttpClient client = new HttpClient())
                {
                    //שולחים את הבקשה
                    var res = await client.PostAsJsonAsync($"https://vision.googleapis.com/v1/images:annotate?key={_googleApiKey}", body);

                    if (res.IsSuccessStatusCode)
                    {
                        //המערכת מעבדת את נתוני השרת תוך כדי הגעתם, מה שחוסך משאבי זיכרון יקרים ומונע עומס על האפליקציה
                        using (var jsonDoc = await JsonDocument.ParseAsync(await res.Content.ReadAsStreamAsync()))
                        {
                            //אנו ניגשים לנקודת ההתחלה של אובייקט ה - JSON כדי להתחיל לנווט בהיררכיה המובנית של גוגל
                            var root = jsonDoc.RootElement;
                            //אנו נכנסים ישירות לתוך רשימת התוצאות ושולפים את האיבר הראשון, שכן הוא מכיל את המידע הרלוונטי ביותר עבור התמונה ששלחנ
                            var responses = root.GetProperty("responses")[0];

                            //אנו מוודאים שקיימת תווית של זיהוי אתרים(Landmark) מבלי לגרום לתוכנה לקרוס אם המידע הזה חסר בשרת
                            //אנו מוודאים שרשימת הממצאים אינה ריקה, כדי להבטיח שבאמת נמצא אתר מצולם לפני שאנחנו מנסים לגשת לשם שלו
                            if (responses.TryGetProperty("landmarkAnnotations", out var landmarks) && landmarks.GetArrayLength() > 0)
                            {
                                //אם כל הבדיקות עברו, אנו שולפים את שם האתר הספציפי והופכים אותו לטקסט קריא עבור המשתמש
                                return landmarks[0].GetProperty("description").GetString();
                            }
                            else
                            {
                                return "No landmark detected";
                            }
                        }
                    }
                    else
                    {
                        // במקרה של שגיאה (כמו 401 Unauthorized), נציג את הסטטוס
                        return "API Error: " + res.StatusCode;
                    }
                }
            }
            catch (Exception ex)
            {
                return "Error: " + ex.Message;
            }
        }

        // ניווט פנימי בין הפאנלים
        private void ShowDiscover_Click(object sender, RoutedEventArgs e) => SwitchView(DiscoverPanel);
        private void ShowVision_Click(object sender, RoutedEventArgs e) => SwitchView(VisionPanel);
        private void BackToMenu_Click(object sender, RoutedEventArgs e) => SwitchView(MainMenu);

        private void SwitchView(FrameworkElement view)
        {
            MainMenu.Visibility = Visibility.Collapsed;
            DiscoverPanel.Visibility = Visibility.Collapsed;
            VisionPanel.Visibility = Visibility.Collapsed;
            view.Visibility = Visibility.Visible;
            lbFilteredCountries.Visibility = Visibility.Collapsed; // איפוס רשימת התוצאות במעבר מסך
        }

        private void BackToHome_Click(object sender, RoutedEventArgs e)
        {
            // ניווט לדף הבית
            NavigationService?.Navigate(new HomePage());
        }
    }
}