using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Windows;
using Model;
using Service;

namespace CountriesApplication.Windows
{
    public partial class AddActivitiesWindow : Window
    {
        private Trips _trip;
        private ApiService apiService = new ApiService();
        private HttpClient directClient = new HttpClient() { BaseAddress = new Uri("https://localhost:7290") };

        public AddActivitiesWindow(Trips trip)
        {
            InitializeComponent();
            _trip = trip;
            lblTripTitle.Text = $"Adding to: {trip.TripName}";
            dpActivityDate.SelectedDate = trip.StartDate;

            LoadAttractions();
            LoadCategories();
        }

        private async void LoadAttractions()
        {
            try
            {
                var allAttractions = await apiService.GetAllAttractions();

                // סינון: מציג רק אטרקציות במדינה של הטיול הנוכחי
                var countryAttractions = allAttractions.Where(a => a.Country != null && a.Country.Id == _trip.Country.Id).ToList();

                cbAttractions.ItemsSource = countryAttractions;

                if (countryAttractions.Count == 0)
                {
                    MessageBox.Show("No attractions found for this country. Please create one!", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                    NewAttractionPanel.Visibility = Visibility.Visible;
                }
            }
            catch { }
        }

        private async void LoadCategories()
        {
            try
            {
                cbCategories.ItemsSource = await apiService.GetAllCategory();
            }
            catch { }
        }

        private void ShowNewAttraction_Click(object sender, RoutedEventArgs e)
        {
            NewAttractionPanel.Visibility = NewAttractionPanel.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        }
  // שמירת אטרקציה חדשה (כולל מילוי שדות חסרים למניעת שגיאה 400)
     
        private async void SaveNewAttraction_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtNewAttractionName.Text) || cbCategories.SelectedItem == null)
            {
                MessageBox.Show("Please fill the attraction name and select a category.");
                return;
            }

            Category selectedCategory = (Category)cbCategories.SelectedItem;

            // חומת מגן לקטגוריה: וולידציה של התיאור
            if (string.IsNullOrEmpty(selectedCategory.Description))
            {
                selectedCategory.Description = selectedCategory.CategoryName;
            }

            Attractions newAttr = new Attractions
            {
                AttractionName = txtNewAttractionName.Text,
                // חומת מגן לאטרקציה: וולידציה של התיאור
                Description = string.IsNullOrWhiteSpace(txtNewAttractionDesc.Text) ? txtNewAttractionName.Text : txtNewAttractionDesc.Text,
                Category = selectedCategory,
                Country = _trip.Country // משייך אוטומטית למדינה של הטיול
            };

            var res = await directClient.PostAsJsonAsync("/api/Select/InsertAttractions", newAttr);

            if (res.IsSuccessStatusCode)
            {
                MessageBox.Show("New attraction created!");
                NewAttractionPanel.Visibility = Visibility.Collapsed;
                txtNewAttractionName.Clear();
                txtNewAttractionDesc.Clear();
                LoadAttractions(); // מרענן את רשימת האטרקציות שב-ComboBox
            }
            else
            {
                string err = await res.Content.ReadAsStringAsync();
                MessageBox.Show("Failed to create attraction:\n" + err);
            }
        }

        // הוספת הפעילות לטיול (כולל מילוי שדות פנימיים למניעת שגיאה 400)
    
        private async void AddActivity_Click(object sender, RoutedEventArgs e)
        {
            if (cbAttractions.SelectedItem == null)
            {
                MessageBox.Show("Please select an attraction!");
                return;
            }

            try
            {
                var selectedAttraction = (Attractions)cbAttractions.SelectedItem;

                // חומת מגן 1: תיאור האטרקציה
                if (string.IsNullOrEmpty(selectedAttraction.Description))
                    selectedAttraction.Description = selectedAttraction.AttractionName;

                // חומת מגן 2: ייצור קטגוריה אם היא לא חזרה מה-DB, או מילוי תיאור חסר
                if (selectedAttraction.Category == null)
                {
                    selectedAttraction.Category = new Category
                    {
                        Id = 1,
                        CategoryName = "General",
                        Description = "General"
                    };
                }
                else if (string.IsNullOrEmpty(selectedAttraction.Category.Description))
                {
                    selectedAttraction.Category.Description = selectedAttraction.Category.CategoryName;
                }

                // חומת מגן 3: מדינה
                if (selectedAttraction.Country == null)
                {
                    selectedAttraction.Country = _trip.Country;
                }

                TripActivities newActivity = new TripActivities
                {
                    TripId = _trip,
                    AttractionId = selectedAttraction,
                    ActivityDate = dpActivityDate.SelectedDate ?? DateTime.Now,
                    Comments = string.IsNullOrWhiteSpace(txtComments.Text) ? "No comments" : txtComments.Text
                };

                var response = await directClient.PostAsJsonAsync("/api/Select/InsertActivity", newActivity);

                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Activity added to your trip!");
                    cbAttractions.SelectedItem = null;
                    txtComments.Clear();
                }
                else
                {
                    string errorDetails = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"Failed to save activity.\nStatus Code: {response.StatusCode}\nDetails: {errorDetails}");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("System Error: " + ex.Message);
            }
        }

        private void Finish_Click(object sender, RoutedEventArgs e) => this.Close();
    }
}