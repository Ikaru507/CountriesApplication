using System;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace CountriesApplication
{
    public partial class DynamicRecordWindow : Window
    {
        public object Record { get; private set; }
        private Type _recordType;

        public DynamicRecordWindow(object record)
        {
            InitializeComponent();
            Record = record;
            _recordType = record.GetType();
            GenerateFields();
        }

        private void GenerateFields()
        {
            foreach (PropertyInfo prop in _recordType.GetProperties())
            {
                if (prop.Name.Equals("Id", StringComparison.OrdinalIgnoreCase)) continue; // לא להציג מפתח ראשי

                // אם זו רשימה (כמו CountriesList בתוך יבשת), פשוט מדלגים
                if (typeof(System.Collections.IEnumerable).IsAssignableFrom(prop.PropertyType) && prop.PropertyType != typeof(string)) continue;

                StackPanel sp = new StackPanel { Margin = new Thickness(0, 5, 0, 10) };

                // הוספת תווית
                sp.Children.Add(new TextBlock { Text = prop.Name, Foreground = Brushes.White, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 5) });

                TextBox tb = new TextBox { Name = "txt_" + prop.Name, Height = 30, Padding = new Thickness(5), FontSize = 14 };

                var val = prop.GetValue(Record);
                if (val != null)
                {
                    // טיפול באובייקטים מקושרים (למשל אם יש תכונה Continent בתוך Country)
                    if (prop.PropertyType.IsClass && prop.PropertyType != typeof(string))
                    {
                        var idProp = prop.PropertyType.GetProperty("Id");
                        if (idProp != null)
                        {
                            var idVal = idProp.GetValue(val);
                            if (idVal != null && idVal.ToString() != "0") tb.Text = idVal.ToString();
                        }
                    }
                    else if (val.ToString() != "0" && !val.ToString().Contains("1/1/0001"))
                    {
                        tb.Text = val.ToString();
                    }
                }

                sp.Children.Add(tb);
                FieldsPanel.Children.Add(sp);
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            foreach (StackPanel sp in FieldsPanel.Children)
            {
                TextBlock label = sp.Children[0] as TextBlock;
                TextBox tb = sp.Children[1] as TextBox;

                if (label != null && tb != null && !string.IsNullOrWhiteSpace(tb.Text))
                {
                    PropertyInfo prop = _recordType.GetProperty(label.Text);
                    if (prop != null)
                    {
                        Type pType = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;
                        try
                        {
                            // אם מדובר באובייקט שלם מקושר (כמו UserDetails בטבלת Trips)
                            if (pType.IsClass && pType != typeof(string))
                            {
                                // התיקון: שולפים את האובייקט הקיים כדי לא לאבד את האימייל והסיסמה שלו שעוברים ולידציה בשרת
                                var complexObj = prop.GetValue(Record);
                                if (complexObj == null)
                                {
                                    complexObj = Activator.CreateInstance(pType);
                                }

                                var idProp = pType.GetProperty("Id");
                                if (idProp != null)
                                {
                                    idProp.SetValue(complexObj, Convert.ChangeType(tb.Text, idProp.PropertyType));
                                    prop.SetValue(Record, complexObj);
                                }
                            }
                            else
                            {
                                prop.SetValue(Record, Convert.ChangeType(tb.Text, pType));
                            }
                        }
                        catch
                        {
                            MessageBox.Show($"Invalid input for {label.Text}", "Input Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }
                    }
                }
            }
            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
