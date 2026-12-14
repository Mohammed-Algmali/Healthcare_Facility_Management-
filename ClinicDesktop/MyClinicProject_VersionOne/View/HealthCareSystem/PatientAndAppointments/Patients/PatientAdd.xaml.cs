
using System.Windows;


namespace MyClinicProject_VersionOne.View.HealthCareSystem.PatientAndAppointments.Patients
{
    /// <summary>
    /// Interaction logic for PatientAdd.xaml
    /// </summary>
    public partial class PatientAdd : Window
    {
        public PatientAdd()
        {
            InitializeComponent();

            this.DataContext = new PatientAddViewModel();
        }
        private void txtPatientEditExit_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

    }
}
