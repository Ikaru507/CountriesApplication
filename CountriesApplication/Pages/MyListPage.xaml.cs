using HarfBuzzSharp;
using Model;
using Service;
using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace CountriesApplication.Pages
{
    public partial class MyListPage : Page
    {
        private HttpClient directClient = new HttpClient() { BaseAddress = new Uri("https://localhost:7290") };
        private int currentUserId;
        private string currentMode = "None";
        private int selectedTripId = 0;

        // התיקון: זיכרון מקומי לאפליקציה ששומר את המדינות שהרגע הוספנו
        private System.Collections.Generic.List<VisitedCountries> localNewVisited = new System.Collections.Generic.List<VisitedCountries>();

        public MyListPage()
        {
            InitializeComponent();
            if (Application.Current.Properties["LoggedInUserId"] != null)
                currentUserId = (int)Application.Current.Properties["LoggedInUserId"];
            else
                currentUserId = 1;
        }

      
        // תצוגת הטבלה
        
        private void dgMyList_AutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
        {
            if (e.PropertyType == typeof(UserDetails))
            {
                (e.Column as DataGridTextColumn).Binding = new System.Windows.Data.Binding(e.PropertyName + ".UserName");
                e.Column.Header = "User";
            }
            else if (e.PropertyType == typeof(Countries))
            {
                (e.Column as DataGridTextColumn).Binding = new System.Windows.Data.Binding(e.PropertyName + ".CountryName");
                e.Column.Header = "Country";
            }
            else if (e.PropertyType == typeof(Trips))
            {
                (e.Column as DataGridTextColumn).Binding = new System.Windows.Data.Binding(e.PropertyName + ".TripName");
                e.Column.Header = "Trip";
            }
            else if (e.PropertyType == typeof(Attractions))
            {
                (e.Column as DataGridTextColumn).Binding = new System.Windows.Data.Binding(e.PropertyName + ".AttractionName");
                e.Column.Header = "Attraction";
            }

            if (e.PropertyName == "Id" || e.PropertyName == "BaseEntity")
            {
                e.Column.Visibility = Visibility.Collapsed;
            }
        }

        // תפריט וניווט

        private void WhatToSee_Click(object sender, RoutedEventArgs e)
        {
            if (OptionsPanel.Visibility == Visibility.Collapsed)
            {
                //אני משנה את ה-Visibility שלו ל-Visible כדי להציג אותו ומשנה את הטקסט בכפתור כדי לציין שהוא פתוח
                OptionsPanel.Visibility = Visibility.Visible;
                btnWhatToSee.Content = "WHAT WOULD YOU LIKE TO SEE? 🔼";
            }
            else
            {
                //אני משנה את ה-Visibility שלו ל-Collapsed כדי להסתיר אותו ומשנה את הטקסט בכפתור כדי לציין שהוא סגור
                OptionsPanel.Visibility = Visibility.Collapsed;
                btnWhatToSee.Content = "WHAT WOULD YOU LIKE TO SEE? 🔽";
            }
        }

        private async void ViewVisited_Click(object sender, RoutedEventArgs e) => await LoadVisitedCountriesAsync();
        private async void ViewTrips_Click(object sender, RoutedEventArgs e) => await LoadTripsAsync();

        private async Task LoadVisitedCountriesAsync()
        {
            currentMode = "Visited";
            txtPageTitle.Text = "VISITED COUNTRIES";
            txtSubTitle.Text = "Places you have already explored";

            //אני מסתיר את כפתורי הפעולה, כי אולי בעמוד הזה אני לא רוצה לתת למשתמש לערוך נתונים
            ActionButtonsPanel.Visibility = Visibility.Collapsed;

            try
            {

                //ני בונה כתובת שכוללת DateTime.Now.Ticks(חותמת זמן).זהו טריק שמוודא שהדפדפן או השרת לא יביאו לי נתונים "ישנים" מהזיכרון(Cache), אלא יביאו את המידע הכי חדש
                string url = $"/api/Select/VisitedCountriesSelector?t={DateTime.Now.Ticks}";

                var allVisited = await directClient.GetFromJsonAsync<System.Collections.Generic.List<VisitedCountries>>(url);
                if (allVisited != null)
                {
                    //מכיוון שהשרת שלח לי את כל הנתונים של כל המשתמשים, אני עובר על הרשימה ומסנן אותה כך שיישארו רק המדינות ששייכות למשתמש הנוכחי(currentUserId).
                    var displayList = allVisited.Where(v => v.UserId != null && v.UserId.Id == currentUserId).ToList();

                    // טריק ה-Optimistic UI: מוסיפים את מה שהשרת עצלן מדי להחזיר לנו
                    foreach (var item in localNewVisited)
                    {

                        //אני מציג למשתמש את הנתונים מהשרת ומשלב בהם ידנית פעולות מקומיות שלו, כדי שיראה את העדכונים שלו באופן מיידי בלי לחכות לשרת
                        if (!displayList.Any(x => x.CountryId.Id == item.CountryId.Id))
                        {
                            displayList.Add(item);
                        }
                    }
                    //אני מושך מהשרת את כל הנתונים, מסנן אותם לפי המשתמש שמחובר כרגע, ומשלב אותם עם פעולות מקומיות שביצע המשתמש כדי ליצור חוויית משתמש חלקה ומהירה
                    dgMyList.ItemsSource = displayList;
                }
            }
            catch (Exception ex) { MessageBox.Show("Error loading visited countries: " + ex.Message); }
        }

        private async Task LoadTripsAsync()
        {
            currentMode = "Trips";
            txtPageTitle.Text = "MY TRIPS";
            txtSubTitle.Text = "Select a trip to edit or view its activities";

            ActionButtonsPanel.Visibility = Visibility.Visible;
            btnViewActivities.Visibility = Visibility.Visible;
            btnCompleteTrip.Visibility = Visibility.Visible;

            try
            {
                var allTrips = await directClient.GetFromJsonAsync<System.Collections.Generic.List<Trips>>("/api/Select/TripsSelector");
                if (allTrips != null)
                {
                    dgMyList.ItemsSource = allTrips.Where(t => t.UserId != null && t.UserId.Id == currentUserId).ToList();
                }
            }
            catch (Exception ex) { MessageBox.Show("Error loading trips: " + ex.Message); }
        }

      
        // סימון טיול כהושלם (הוספה למדינות שבוקרו)
      
        private async void CompleteTrip_Click(object sender, RoutedEventArgs e)
        {
            if (dgMyList.SelectedItem == null)
            {
                MessageBox.Show("Please select a Trip to mark as completed.", "Notice", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (currentMode == "Trips")
            {
                Trips selectedTrip = (Trips)dgMyList.SelectedItem;

                try
                {
                    //סימן השאלה הוא "מתג גמישות" שמאפשר לקוד לטפל במצבים של חוסר בנתונים(null) בצורה בטוחה או לקצר תהליכי קבלת החלטות פשוטים
                    var allUsers = await directClient.GetFromJsonAsync<System.Collections.Generic.List<UserDetails>>("/api/Select/UserDetailsSelector");
                    var fullUser = allUsers?.FirstOrDefault(u => u.Id == currentUserId);

                    if (fullUser == null)
                    {
                        MessageBox.Show("Error: Could not find full details for the logged-in user.");
                        return;
                    }

                    var allVisited = await directClient.GetFromJsonAsync<System.Collections.Generic.List<VisitedCountries>>("/api/Select/VisitedCountriesSelector");

                    // בודקים גם מול השרת וגם מול הזיכרון המקומי שלנו כדי לא לאפשר כפילויות

                    //אני סורק את השרת ואת הזיכרון המקומי כדי לוודא שהמשתמש לא מנסה להוסיף מדינה שבה כבר ביקר
                    bool alreadyVisitedServer = allVisited != null && allVisited.Any(v =>
                        v.UserId != null && v.UserId.Id == currentUserId &&
                        v.CountryId != null && v.CountryId.Id == selectedTrip.Country.Id);

                    bool alreadyVisitedLocally = localNewVisited.Any(v => v.CountryId.Id == selectedTrip.Country.Id);

                    if (alreadyVisitedServer || alreadyVisitedLocally)
                    {
                        MessageBox.Show($"You have already visited {selectedTrip.Country.CountryName}! It is already in your list.", "Already Visited", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }

                    //אני יוצר אובייקט "ביקור" חדש ושולח אותו לשרת לעדכון במסד הנתונים.
                    VisitedCountries newVisited = new VisitedCountries
                    {
                        UserId = fullUser,
                        CountryId = selectedTrip.Country,
                        DateVisited = DateTime.Now
                    };

                    //הפקודה הזו לוקחת את המידע שהכנתי(newVisited), אורזת אותו בפורמט ששרת מבין, ושולחת אותו לכתובת ספציפית בשרת כדי שישמור את המידע במסד הנתונים
                    var response = await directClient.PostAsJsonAsync("/api/Select/InsertVisited", newVisited);

                    if (response.IsSuccessStatusCode)
                    {
                        MessageBox.Show($"Awesome! {selectedTrip.Country.CountryName} has been added to your Visited Countries! 🎉", "Trip Completed", MessageBoxButton.OK, MessageBoxImage.Information);

                        // שומרים בזיכרון המקומי את המדינה החדשה!
                        localNewVisited.Add(newVisited);

                        await LoadTripsAsync();
                    }
                    else
                    {
                        string err = await response.Content.ReadAsStringAsync();
                        MessageBox.Show($"Failed to mark as completed.\nStatus Code: {response.StatusCode}\nServer said: {err}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Connection Error: " + ex.Message);
                }
            }
        }

      
        // פעילויות
      
        private async void ViewActivities_Click(object sender, RoutedEventArgs e)
        {
            if (dgMyList.SelectedItem == null)
            {
                MessageBox.Show("Please select a Trip first.", "Notice", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (currentMode == "Trips")
            {
                Trips selectedTrip = (Trips)dgMyList.SelectedItem;
                selectedTripId = selectedTrip.Id;
                await LoadTripActivitiesAsync(selectedTripId, selectedTrip.TripName);
            }
        }

        private async Task LoadTripActivitiesAsync(int tripId, string tripName)
        {
            currentMode = "Activities";
            txtPageTitle.Text = $"ACTIVITIES: {tripName.ToUpper()}";
            txtSubTitle.Text = "Edit your daily plans for this trip";

            ActionButtonsPanel.Visibility = Visibility.Visible;
            btnViewActivities.Visibility = Visibility.Collapsed;
            btnCompleteTrip.Visibility = Visibility.Collapsed;

            try
            {
                var allActivities = await directClient.GetFromJsonAsync<System.Collections.Generic.List<TripActivities>>("/api/Select/ActivitiesSelector");
                if (allActivities != null)
                {
                    dgMyList.ItemsSource = allActivities.Where(a => a.TripId != null && a.TripId.Id == tripId).ToList();
                }
            }
            catch (Exception ex) { MessageBox.Show("Error loading activities: " + ex.Message); }
        }

      
        // עריכה
      
        private async void Edit_Click(object sender, RoutedEventArgs e)
        {
            if (dgMyList.SelectedItem == null)
            {
                MessageBox.Show("Please select a record to edit.", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var selectedItem = dgMyList.SelectedItem;
            DynamicRecordWindow dialog = new DynamicRecordWindow(selectedItem);

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    string actionName = "";
                    if (currentMode == "Trips") actionName = "UpdateTrip";
                    else if (currentMode == "Activities") actionName = "UpdateActivity";

                    if (!string.IsNullOrEmpty(actionName))
                    {
                        var response = await directClient.PutAsJsonAsync($"/api/Select/{actionName}", dialog.Record);

                        if (response.IsSuccessStatusCode)
                        {
                            MessageBox.Show("Record updated successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                            if (currentMode == "Trips") await LoadTripsAsync();
                            else if (currentMode == "Activities") await LoadTripActivitiesAsync(selectedTripId, "CURRENT TRIP");
                        }
                        else
                        {
                            string err = await response.Content.ReadAsStringAsync();
                            MessageBox.Show($"Failed to update. Server said:\n{err}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
                catch (Exception ex) { MessageBox.Show($"Connection Error: {ex.Message}"); }
            }
            else
            {
                if (currentMode == "Trips") await LoadTripsAsync();
                else if (currentMode == "Activities") await LoadTripActivitiesAsync(selectedTripId, "CURRENT TRIP");
            }
        }

        private void BackToHome_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new HomePage());
        }
    }
}