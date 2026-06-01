using System;
using System.Linq;
using System.Windows;
using Model;
using Service;
using System.Net.Http;
using System.Net.Http.Json;

namespace CountriesApplication.Windows
{
    public partial class AddTripWindow : Window
    {
        private ApiService apiService = new ApiService();
        private HttpClient directClient = new HttpClient() { BaseAddress = new Uri("https://localhost:7290") };
        private int _userId;

        public AddTripWindow(int userId)
        {
            InitializeComponent();
            _userId = userId;
            LoadCountries();
        }

        private async void LoadCountries()
        {
            try
            {
                var list = await apiService.GetAllCountries();
                cbCountries.ItemsSource = list;
            }
            catch { }
        }

        private async void Create_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtTripName.Text) || cbCountries.SelectedItem == null ||
                dpStart.SelectedDate == null || dpEnd.SelectedDate == null)
            {
                MessageBox.Show("Please fill in ALL fields to plan your trip!");
                return;
            }

            try
            {
                // התיקון ל-BadRequest: שולפים את המשתמש המלא כדי שהשרת לא יתלונן שחסר אימייל/סיסמה
                var allUsers = await apiService.GetAllUserDetails();
                var currentUser = allUsers.FirstOrDefault(u => u.Id == _userId);

                if (currentUser == null)
                {
                    MessageBox.Show("Error: Could not find full details for the logged-in user.");
                    return;
                }

                Trips newTrip = new Trips
                {
                    UserId = currentUser,
                    TripName = txtTripName.Text,
                    Country = (Countries)cbCountries.SelectedItem,
                    StartDate = dpStart.SelectedDate.Value,
                    EndDate = dpEnd.SelectedDate.Value
                };

                var response = await directClient.PostAsJsonAsync("/api/Select/InsertTrip", newTrip);

                if (response.IsSuccessStatusCode)
                {
                    // התיקון למלכודת ה-ID המזויף: מושכים את הטיול החדש כדי לקבל את ה-ID האמיתי ש-Access חילק
                    var allTrips = await directClient.GetFromJsonAsync<System.Collections.Generic.List<Trips>>("/api/Select/TripsSelector");
                    var realTrip = allTrips?.Where(t => t.UserId != null && t.UserId.Id == currentUser.Id)
                                           .OrderByDescending(t => t.Id)
                                           .FirstOrDefault();

                    var res = MessageBox.Show("Trip Saved! Want to add Activities (Attractions) to this trip?",
                                             "Activities", MessageBoxButton.YesNo, MessageBoxImage.Question);

                    if (res == MessageBoxResult.Yes)
                    {
                        AddActivitiesWindow actWin = new AddActivitiesWindow(realTrip ?? newTrip);
                        actWin.ShowDialog();
                    }

                    this.DialogResult = true;
                    this.Close();
                }
                else
                {
                    string errorDetails = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"Failed to save trip.\nStatus Code: {response.StatusCode}\nDetails: {errorDetails}");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("System Error: " + ex.Message);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => this.Close();
    }
}