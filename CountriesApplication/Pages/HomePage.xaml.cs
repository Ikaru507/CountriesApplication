using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace CountriesApplication.Pages
{
    public partial class HomePage : Page
    {
        public HomePage()
        {
            InitializeComponent();
        }

        private void Profile_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new ProfilePage());
        }

        private void Explore_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new ExplorePage());
        }

        private void MyList_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new MyListPage());
        }

        private void WorldMap_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new WorldMapPage());
        }

        private void Settings_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new SettingsPage());
        }
    }
}