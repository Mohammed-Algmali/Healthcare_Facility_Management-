using System;
using System.Collections.Generic;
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

namespace MyClinicProject_VersionOne.View.HealthCareSystem.PatientAndAppointments
{
    /// <summary>
    /// Interaction logic for PatientListView.xaml
    /// </summary>
    public partial class PatientListView : UserControl
    {
        public PatientListView()
        {
            InitializeComponent();
            DataContext = new PatientListViewModel();
        }

        private void btnAddPatient_Click(object sender, RoutedEventArgs e)
        {
            PatientAdd view = new PatientAdd();
            view.ShowDialog();

        }
        private void ViewMedicalRecord_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button &&
                button.DataContext is PatientListModel patient)
            {
                if (Window.GetWindow(this)?.DataContext is DashboardViewModel dashboard)
                {
                    dashboard.CurrentView = new MedicalRecordView(patient);
                }
            }
        }
    }
}
