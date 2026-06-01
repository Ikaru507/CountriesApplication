using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;
using System.Net.Http;
using System.Net.Http.Json;
using Model;
using Service;
using CountriesApplication.Pages;

namespace CountriesApplication
{
    public partial class AdminPage : Page
    {
        //אני מכין "עובד" שכל התפקיד שלו הוא לנהל את הפניות לשרת
        private ApiService apiService = new ApiService();
        //ה-apiService הוא המוח שמתכנן את הפעולות, וה-directClient הוא הכלי הטכני שבאמצעותו הוא מבצע אותן מול השרת
        private HttpClient directClient = new HttpClient() { BaseAddress = new Uri("https://localhost:7290") };

        public AdminPage()
        {
            InitializeComponent();
            //השורה הזו היא "פקודת האזנה" שבה אני אומר לטבלה להפעיל פונקציה מיוחדת שלי בכל פעם שהיא בונה עמודה באופן אוטומטי.אני עושה את זה כדי לקבל שליטה מלאה על איך העמודות נראות, אילו מהן מוצגות ומה יהיה השם שלהן, במקום לתת לתוכנה להחליט בשבילי
            dgAdmin.AutoGeneratingColumn += dgAdmin_AutoGeneratingColumn;
        }

   
        //  תיקון תצוגת הטבלה
    
        private void dgAdmin_AutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
        {
            //אני מוודא שהעמודה היא מסוג טקסט, ואם כן, אני נותן לה שם זמני כדי שאוכל לשנות את הערכים והכותרת שלה בבטחה.
            if (e.Column is DataGridTextColumn textColumn)
            {
                string typeName = e.PropertyType.Name;

                if (typeName == "UserDetails" || e.PropertyType == typeof(UserDetails))
                {
                    //זהו המנגנון שמחבר באופן אוטומטי בין המידע שנמצא בזיכרון של התוכנית לבין הרכיב הוויזואלי במסך, כך שכל שינוי בנתונים יתעדכן מיד בתצוגה
                    textColumn.Binding = new System.Windows.Data.Binding(e.PropertyName + ".UserName");
                    e.Column.Header = "User";
                }
                //אני משתמש בשרשור הכתובת(e.PropertyName +".CountryName") כדי "לצלול" לתוך אובייקט הנתונים ולשלוף רק את השם, ובמקביל משנה את כותרת העמודה ל-"Country" כדי להציג מידע קריא וברור למשתמש
                else if (typeName == "Countries" || e.PropertyType == typeof(Countries))
                {
                    textColumn.Binding = new System.Windows.Data.Binding(e.PropertyName + ".CountryName");
                    e.Column.Header = "Country";
                }
                else if (typeName == "Continents" || e.PropertyType == typeof(Continents))
                {
                    textColumn.Binding = new System.Windows.Data.Binding(e.PropertyName + ".ContinentName");
                    e.Column.Header = "Continent";
                }
                else if (typeName == "Category" || e.PropertyType == typeof(Category))
                {
                    textColumn.Binding = new System.Windows.Data.Binding(e.PropertyName + ".CategoryName");
                    e.Column.Header = "Category";
                }
                else if (typeName == "Weather" || e.PropertyType == typeof(Weather))
                {
                    textColumn.Binding = new System.Windows.Data.Binding(e.PropertyName + ".WeatherName");
                    e.Column.Header = "Weather";
                }
                else if (typeName == "Languages" || e.PropertyType == typeof(Languages))
                {
                    textColumn.Binding = new System.Windows.Data.Binding(e.PropertyName + ".LanguageName");
                    e.Column.Header = "Language";
                }
                else if (typeName == "Trips" || e.PropertyType == typeof(Trips))
                {
                    textColumn.Binding = new System.Windows.Data.Binding(e.PropertyName + ".TripName");
                    e.Column.Header = "Trip";
                }
                else if (typeName == "Attractions" || e.PropertyType == typeof(Attractions))
                {
                    textColumn.Binding = new System.Windows.Data.Binding(e.PropertyName + ".AttractionName");
                    e.Column.Header = "Attraction";
                }
            }

            if (e.PropertyName == "BaseEntity" || e.PropertyName == "Id")
            {
                e.Column.Visibility = Visibility.Collapsed;
            }
        }

        //  טעינת הנתונים 
     

        //ברגע שהמשתמש בוחר אפשרות חדשה בתפריט, אני מפעיל אוטומטית פעולה אסינכרונית שמושכת את הנתונים העדכניים לטבלה בלי להקפיא את האפליקציה
        private async void cbTableSelector_SelectionChanged(object sender, SelectionChangedEventArgs e) => await LoadDataAsync();
        private async void View_Click(object sender, RoutedEventArgs e) => await LoadDataAsync();

        private async Task LoadDataAsync()
        {
            if (cbTableSelector.SelectedItem == null || dgAdmin == null) return;
            string table = (cbTableSelector.SelectedItem as ComboBoxItem).Content.ToString();
            txtTableTitle.Text = table.ToUpper() + " TABLE";

            try
            {
                switch (table)
                {
                    //כשהמשתמש בוחר "Countries", אני פונה לכתובת הספציפית בשרת, מחכה לרשימת המדינות שתגיע, ומציב אותה בטבלה כדי שהיא תוצג למשתמש
                    case "Countries": dgAdmin.ItemsSource = await directClient.GetFromJsonAsync<System.Collections.Generic.List<Countries>>("/api/Select/CountriesSelector"); break;
                    case "Continents": dgAdmin.ItemsSource = await directClient.GetFromJsonAsync<System.Collections.Generic.List<Continents>>("/api/Select/ContinentsSelector"); break;
                    case "Languages": dgAdmin.ItemsSource = await directClient.GetFromJsonAsync<System.Collections.Generic.List<Languages>>("/api/Select/LanguagesSelector"); break;
                    case "Weather": dgAdmin.ItemsSource = await directClient.GetFromJsonAsync<System.Collections.Generic.List<Weather>>("/api/Select/WeatherSelector"); break;
                    case "UserDetails": dgAdmin.ItemsSource = await directClient.GetFromJsonAsync<System.Collections.Generic.List<UserDetails>>("/api/Select/UserDetailsSelector"); break;
                    case "UserProfile": dgAdmin.ItemsSource = await directClient.GetFromJsonAsync<System.Collections.Generic.List<UserProfile>>("/api/Select/UserProfileSelector"); break;
                    case "Category": dgAdmin.ItemsSource = await directClient.GetFromJsonAsync<System.Collections.Generic.List<Category>>("/api/Select/CategorySelector"); break;
                    case "Attractions": dgAdmin.ItemsSource = await directClient.GetFromJsonAsync<System.Collections.Generic.List<Attractions>>("/api/Select/AttractionsSelector"); break;
                    case "Languages_Countries": dgAdmin.ItemsSource = await directClient.GetFromJsonAsync<System.Collections.Generic.List<Languages_Countries>>("/api/Select/LanguagesCountriesSelector"); break;
                    case "Weather_Countries": dgAdmin.ItemsSource = await directClient.GetFromJsonAsync<System.Collections.Generic.List<Weather_Countries>>("/api/Select/WeatherCountriesSelector"); break;

                    // התיקון לנתיב המדויק של הפעילויות:
                    case "TripActivities": dgAdmin.ItemsSource = await directClient.GetFromJsonAsync<System.Collections.Generic.List<TripActivities>>("/api/Select/ActivitiesSelector"); break;

                    case "Trips": dgAdmin.ItemsSource = await directClient.GetFromJsonAsync<System.Collections.Generic.List<Trips>>("/api/Select/TripsSelector"); break;
                    case "VisitedCountries": dgAdmin.ItemsSource = await directClient.GetFromJsonAsync<System.Collections.Generic.List<VisitedCountries>>("/api/Select/VisitedCountriesSelector"); break;
                }
            }
            catch (Exception ex) { MessageBox.Show($"Load Error: Could not load data.\n{ex.Message}", "Connection Error", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

      
        //הוספה 
 
        private async void Add_Click(object sender, RoutedEventArgs e)
        {
            //אני לוקח את מה שהמשתמש בחר בתיבה, מוודא שזה מסוג ComboBoxItem, ושומר את זה בתוך משתנה כדי שאוכל לחלץ ממנו את המידע שאני צריך(כמו השם של הטבלה)
            var selectedItem = cbTableSelector.SelectedItem as ComboBoxItem;
            if (selectedItem == null) return;
            string table = selectedItem.Content.ToString();

            //אני מנסה ליצור אובייקט חדש וריק עבור הטבלה שבחרתי, ואם היצירה נכשלה – אני עוצר הכל כדי למנוע טעויות
            object newRecord = CreateEmptyRecord(table);
            if (newRecord == null) return;


            //אני פותח חלון קופץ חדש שבו המשתמש יכול להזין את הפרטים של הרשומה החדשה
            DynamicRecordWindow dialog = new DynamicRecordWindow(newRecord);

            //אני עוצר ומחכה שהמשתמש ימלא את הפרטים וילחץ על "אישור".אם הוא לחץ על אישור, אני ממשיך הלאה
            if (dialog.ShowDialog() == true)
            {

                //אני מגדיר באופן דינמי את הכתובת בשרת שאליה אני שולח את הנתונים החדשים
                string actionName = GetActionName(table, "Insert");
                try
                {

                    //אני שולח את פרטי הרשומה לשרת ומחכה בסבלנות לתגובה בלי להקפיא את המסך
                    var response = await directClient.PostAsJsonAsync($"/api/Select/{actionName}", dialog.Record);
                    if (response.IsSuccessStatusCode)
                    {
                        //אם הצלחתי, אני מעדכן את המשתמש ומרענן את הטבלה כדי להציג את המידע העדכני
                        MessageBox.Show("Record added successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                        await LoadDataAsync();
                    }
                    else
                    {
                        //אם השרת דחה את הפעולה, אני שולף את הסבר השגיאה ומציג אותו למשתמש
                        string err = await response.Content.ReadAsStringAsync();
                        MessageBox.Show($"Failed to add record. Server returned:\n{err}", "Server Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                catch (Exception ex) { MessageBox.Show($"Connection Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error); }
            }
        }

    
        //  עריכה 
      
        private async void Edit_Click(object sender, RoutedEventArgs e)
        {
            if (dgAdmin.SelectedItem == null)
            {
                MessageBox.Show("Please select a row to edit.", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var selectedItem = cbTableSelector.SelectedItem as ComboBoxItem;
            if (selectedItem == null) return;
            string table = selectedItem.Content.ToString();

            DynamicRecordWindow dialog = new DynamicRecordWindow(dgAdmin.SelectedItem);

            if (dialog.ShowDialog() == true)
            {
                string actionName = GetActionName(table, "Update");
                try
                {
                    var response = await directClient.PutAsJsonAsync($"/api/Select/{actionName}", dialog.Record);
                    if (response.IsSuccessStatusCode)
                    {
                        MessageBox.Show("Record updated successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                        await LoadDataAsync();
                    }
                    else
                    {
                        string err = await response.Content.ReadAsStringAsync();
                        MessageBox.Show($"Failed to update record. Server returned:\n{err}", "Server Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                catch (Exception ex) { MessageBox.Show($"Connection Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error); }
            }
            else
            {
                await LoadDataAsync();
            }
        }

    
        // מחיקה 
   
        private async void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (dgAdmin.SelectedItem == null) return;
            if (MessageBox.Show("Are you sure you want to delete this record?", "Confirm", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.No) return;

            var selectedItem = cbTableSelector.SelectedItem as ComboBoxItem;
            if (selectedItem == null) return;
            string table = selectedItem.Content.ToString();

            int id = ((BaseEntity)dgAdmin.SelectedItem).Id;
            string actionName = GetActionName(table, "Delete");

            try
            {
                var response = await directClient.DeleteAsync($"/api/Select/{actionName}/{id}");

                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Record deleted successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                    await LoadDataAsync();
                }
                else
                {
                    MessageBox.Show("Failed to delete record.\n\nReason: This record is likely linked to other data (Database Constraints).", "Deletion Blocked", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex) { MessageBox.Show($"Server Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        
        // ניווט 
      
        private void Navigate_SelectionChanged(object sender, SelectionChangedEventArgs e) { }

        private void Navigate_Click(object sender, RoutedEventArgs e)
        {
            if (cbNavigation.SelectedItem is ComboBoxItem item)
            {
                string page = item.Content.ToString();
                switch (page)
                {
                    case "Landing Page": NavigationService.Navigate(new LandingPage()); break;
                    case "Home Page": NavigationService.Navigate(new HomePage()); break;
                    case "Explore": NavigationService.Navigate(new ExplorePage()); break; // התיקון ל-Explore
                    case "Profile Page": NavigationService.Navigate(new ProfilePage()); break;
                    case "My List Page": NavigationService.Navigate(new MyListPage()); break;
                }
            }
            else
            {
                MessageBox.Show("Please select a page to navigate to.", "Navigation", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

       
        // פונקציות עזר 
     

        //הפונקציה הזו היא ה"מחסן" שלי – כשאני מבקש ממנה את השם של הטבלה, היא מייצרת עבורי בזיכרון אובייקט ריק וחדש מאותו הסוג, כדי שאוכל להעביר אותו לחלון העריכה ולהתחיל למלא בו נתונים
        private object CreateEmptyRecord(string table)
        {
            switch (table)
            {
                case "Countries": return new Countries();
                case "Continents": return new Continents();
                case "Languages": return new Languages();
                case "Weather": return new Weather();
                case "UserDetails": return new UserDetails();
                case "UserProfile": return new UserProfile();
                case "Category": return new Category();
                case "Attractions": return new Attractions();
                case "Languages_Countries": return new Languages_Countries();
                case "Weather_Countries": return new Weather_Countries();
                case "Trips": return new Trips();
                case "TripActivities": return new TripActivities();
                case "VisitedCountries": return new VisitedCountries();
                default: return null;
            }
        }

        //ה-prefix(קידומת) הוא מילת הפעולה שאני רוצה לבצע, כמו "Insert", "Update" או "Delete". זהו משתנה שמאפשר לי להשתמש באותה פונקציה בדיוק כדי לבנות כתובות שונות עבור פעולות שונות

        //הפונקציה בונה את שם הפעולה המדויק שאני צריך לשלוח לשרת על ידי חיבור של פעולה(prefix) ושם הטבלה, מה שמונע ממני לכתוב המון שורות קוד חוזרות עבור כל פעולה
        private string GetActionName(string table, string prefix)
        {
            switch (table)
            {
                case "Countries": return $"{prefix}Country";
                case "Continents": return $"{prefix}Continent";
                case "Languages": return $"{prefix}Language";
                case "Weather": return $"{prefix}Weather";
                case "UserDetails": return $"{prefix}UserDetails";
                case "UserProfile": return $"{prefix}UserProfile";
                case "Category": return $"{prefix}Category";
                case "Attractions": return $"{prefix}Attractions";
                case "Languages_Countries": return $"{prefix}LanguageCountry";
                case "Weather_Countries": return $"{prefix}WeatherCountry";
                case "Trips": return $"{prefix}Trip";
                case "TripActivities": return $"{prefix}Activity";
                case "VisitedCountries": return $"{prefix}Visited";
                default: return $"{prefix}{table}";
            }
        }
    }
}