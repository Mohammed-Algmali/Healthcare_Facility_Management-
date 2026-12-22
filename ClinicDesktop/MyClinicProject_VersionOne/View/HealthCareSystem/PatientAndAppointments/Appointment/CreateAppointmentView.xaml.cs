using MyClinicProject_VersionOne.View.HealthCareSystem.PatientAndAppointments.Patients;
using System.Windows;
using MyClinicProject_VersionOne.ViewModel.HealthCareSystem.PatientAndAppointment.Appointment;

namespace MyClinicProject_VersionOne.View.HealthCareSystem.PatientAndAppointments.Appointment
{
    /// <summary>
    /// Interaction logic for CreateAppointmentView.xaml
    /// </summary>
    public partial class CreateAppointmentView : Window
    {
        public CreateAppointmentView()
        {
            InitializeComponent();
            this.DataContext = new CreateAppointmentViewModel();
        }
        // يفتح نافذة إضافة مريض مع إبقاء نموذج الحجز الحالي مفتوحًا.
        private void OpenPatientAdd_Click(object sender, RoutedEventArgs e)
        {
            var window = new PatientAdd { Owner = this };
            window.ShowDialog();
        }

    }
}
