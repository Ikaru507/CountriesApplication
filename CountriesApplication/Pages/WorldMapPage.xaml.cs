using Model; 
using Service; 
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq; 
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using static OpenTK.Graphics.OpenGL.GL;


namespace CountriesApplication.Pages
{
    public partial class WorldMapPage : Page
    {
        private readonly string _googleApiKey = "AIzaSyDrRxdC95u5n7MbMU5N-qHPNELt9I04Ft4";

        // הוספנו את הסרוויס שלך!
        private ApiService apiService = new ApiService();

        private double _currentLat = 31.0461;
        private double _currentLng = 34.8516;
        private int _currentZoom = 5;

        public WorldMapPage()
        {
            InitializeComponent();
        }

        private async void SearchMap_Click(object sender, RoutedEventArgs e)
        {
            string country = txtCountrySearch.Text.Trim();
            if (string.IsNullOrEmpty(country)) return;

            _currentZoom = 5;

            //פונה ל-API של גוגל(Geocoding) כדי לתרגם את שם המדינה לקואורדינטות(קו רוחב וקו אורך)
            bool success = await UpdateCoordinatesFromAddress(country);

            if (success)
            {
                //שתמש בקואורדינטות האלו כדי לבקש מגוגל תמונה סטטית של המפה(StaticMap) ומציג אותה בתוך imgMap
                LoadMapByCoords();

                // 2. קריאה לפונקציה החדשה שעובדת דרך ה-API
                await LoadCountryDetailsAsync(country);

                ResultsGrid.Visibility = Visibility.Visible;
            }
        }

        // הפונקציה החדשה והמקצועית שעובדת עם המודלים שלך
        private async Task LoadCountryDetailsAsync(string countryName)
        {
            lblCountryTitle.Text = countryName.ToUpper();
            lblContinent.Text = "Loading...";
            lblLanguage.Text = "Loading...";
            lblWeather.Text = "Loading...";

            int targetCountryId = -1;

            try
            {
                // 1. שליפת מדינה (עובד תקין)
                var allCountries = await apiService.GetAllCountries();
                var country = allCountries.FirstOrDefault(c => c.CountryName.ToLower() == countryName.ToLower());

                if (country == null)
                {
                    lblContinent.Text = "Not in DB";
                    lblLanguage.Text = "Not in DB";
                    lblWeather.Text = "Not in DB";
                    return;
                }

                targetCountryId = country.Id;
                //השורה מוודאת ששם היבשת יוצג בבטחה, ומציגה "Unknown" במקרה שהנתונים חסרים במקום לגרום לתוכנה להפסיק לעבוד
                lblContinent.Text = country.Continent?.ContinentName ?? "Unknown";

                // הגדרת בסיס הכתובת (מתוך ה-Service)
                string baseUri = "https://localhost:7290";

           
                try
                {
                    // פנייה ישירה לנתיב הנכון ב-SelectController
                    var allLanguagesCountries = await apiService.client.GetFromJsonAsync<Languages_CountriesList>(baseUri + "/api/Select/LanguagesCountriesSelector");
                    var allLanguages = await apiService.GetAllLanguages();

                    List<string> foundLanguages = new List<string>();

                    //אני מוודא ששתי הרשימות(גם טבלת הקשר וגם הרשימה המלאה של השפות) לא ריקות, כדי למנוע קריסה.
                    if (allLanguagesCountries != null && allLanguages != null)
                    {
                        //אני עובר אחד - אחד על כל השורות בטבלת הקשר(Languages_Countries), שמחזיקה את הזוגות של "איזו שפה שייכת לאיזו מדינה".
                        foreach (var lc in allLanguagesCountries)
                        {
                            //בכל שורה בטבלת הקשר, אני בודק אם ה - CountryId מתאים למדינה שאנחנו מחפשים כרגע(targetCountryId).אם לא – אני מדלג הלאה
                            if (lc.CountryId != null && lc.CountryId.Id == targetCountryId)
                            {
                                //אני הולך לרשימה המלאה של השפות(allLanguages), מחפש את השפה הספציפית לפי ה-Id שלה, ואם מצאתי – אני מוסיף את השם שלה לרשימת השפות שמצאנו עבור המדינה הזו
                                var lang = allLanguages.FirstOrDefault(l => l.Id == lc.LanguageId.Id);
                                if (lang != null) foundLanguages.Add(lang.LanguageName);
                            }
                        }
                    }
                    //פקודה הזו לוקחת את כל השמות ברשימה ומחברת אותם למחרוזת אחת ארוכה, כשביניהם מפריד פסיק ורווח
                    //אם הרשימה ריקה(התנאי הוא false), אני מחזיר את המילה "None", כדי שהמשתמש יבין שלא נמצאו שפות למדינה הזו במערכת
                    lblLanguage.Text = foundLanguages.Count > 0 ? string.Join(", ", foundLanguages) : "None";
                }
                catch (Exception ex) { lblLanguage.Text = "None"; }

              
              
           
                try
                {
                    // פנייה ישירה לנתיב הנכון ב-SelectController
                    var allWeatherCountries = await apiService.client.GetFromJsonAsync<Weather_CountriesList>(baseUri + "/api/Select/WeatherCountriesSelector");
                    var allWeathers = await apiService.GetAllWeather();

                    List<string> foundWeathers = new List<string>();

                    if (allWeatherCountries != null && allWeathers != null)
                    {
                        foreach (var wc in allWeatherCountries)
                        {
                            if (wc.Country != null && wc.Country.Id == targetCountryId)
                            {
                                var weather = allWeathers.FirstOrDefault(w => w.Id == wc.Weather.Id);
                                if (weather != null) foundWeathers.Add(weather.WeatherName);
                            }
                        }
                    }
                    lblWeather.Text = foundWeathers.Count > 0 ? string.Join(", ", foundWeathers) : "None";
                }
                catch (Exception ex) { lblWeather.Text = "None"; }
            }
            catch (Exception ex)
            {
                lblContinent.Text = "Error";
            }
        }  

        private async Task<bool> UpdateCoordinatesFromAddress(string address)
        {
            string url = $"https://maps.googleapis.com/maps/api/geocode/json?address={Uri.EscapeDataString(address)}&key={_googleApiKey}";

            using (HttpClient client = new HttpClient())
            {
                try
                {
                    string response = await client.GetStringAsync(url);

                    //אנחנו "מנתחים" את הטקסט בעזרת JsonDocument. זה הופך את הטקסט לאובייקט שאפשר לטייל בתוכו כמו בעץ: לכל נקודה יש "ענפים"(מאפיינים) ו"עלים"(ערכים)
                    using (JsonDocument doc = JsonDocument.Parse(response))
                    {
                        var root = doc.RootElement;
                        string status = root.GetProperty("status").GetString();

                        if (status == "OK")
                        {
                            var location = root.GetProperty("results")[0]
                                               .GetProperty("geometry")
                                               .GetProperty("location");

                            _currentLat = location.GetProperty("lat").GetDouble();
                            _currentLng = location.GetProperty("lng").GetDouble();
                            return true;
                        }
                        else
                        {
                            MessageBox.Show($"Google Geocoding failed: {status}");
                            return false;
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Network Error: " + ex.Message);
                    return false;
                }
            }
        }

        private void LoadMapByCoords()
        {
            //"מצב ניטרלי" שמבטיח שנתונים טכניים(מספרים ותאריכים) ייראו ויתנהגו בדיוק אותו דבר בכל מחשב בעולם, בלי להיות מושפעים מהגדרות השפה של המשתמש
            string coords = _currentLat.ToString(CultureInfo.InvariantCulture) + "," +
                           _currentLng.ToString(CultureInfo.InvariantCulture);
            //ה - "כתובת" של התמונה בונים אותה 
            string mapUrl = $"https://maps.googleapis.com/maps/api/staticmap?center={coords}&zoom={_currentZoom}&size=600x400&maptype=terrain&key={_googleApiKey}";

            //נחנו יוצרים אובייקט BitmapImage מתוך הכתובת שבנינו, ומציבים אותו בתוך ה-imgMap(האלמנט הגרפי שמופיע למשתמש ב - XAML).ברגע הזה, התמונה נטענת מהשרת של גוגל ומופיעה על המסך
            try { imgMap.Source = new BitmapImage(new Uri(mapUrl)); }
            catch (Exception ex) { MessageBox.Show("Map Loading Error: " + ex.Message); }
        }

        //השורה מחשבת כמה המפה צריכה לזוז בכל לחיצה, כך שהתנועה תהיה מהירה כשרואים את כל העולם ואיטית ומדויקת כשמסתכלים על עיר
        private double GetMoveStep() => 60.0 / Math.Pow(2, _currentZoom);
        private void MoveUp_Click(object sender, RoutedEventArgs e) { _currentLat += GetMoveStep(); LoadMapByCoords(); }
        private void MoveDown_Click(object sender, RoutedEventArgs e) { _currentLat -= GetMoveStep(); LoadMapByCoords(); }
        private void MoveLeft_Click(object sender, RoutedEventArgs e) { _currentLng -= GetMoveStep(); LoadMapByCoords(); }
        private void MoveRight_Click(object sender, RoutedEventArgs e) { _currentLng += GetMoveStep(); LoadMapByCoords(); }
        private void ZoomIn_Click(object sender, RoutedEventArgs e) { if (_currentZoom < 21) { _currentZoom++; LoadMapByCoords(); } }
        private void ZoomOut_Click(object sender, RoutedEventArgs e) { if (_currentZoom > 0) { _currentZoom--; LoadMapByCoords(); } }

        private void Back_Click(object sender, RoutedEventArgs e) => NavigationService.Navigate(new HomePage());
    }
}