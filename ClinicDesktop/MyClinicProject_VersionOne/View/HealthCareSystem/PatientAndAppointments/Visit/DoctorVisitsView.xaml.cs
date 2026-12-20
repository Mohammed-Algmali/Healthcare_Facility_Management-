using System.Windows.Controls;
using System.Windows;
using MyClinicProject_VersionOne.Model.HealthCareSystem.PatientAndAppointment.MedicalRecords.Visits;
using MyClinicProject_VersionOne.ViewModel.HealthCareSystem.PatientAndAppointment.MedicalRecords.Visits;
using MyClinicProject_VersionOne.ViewModel.HealthCareSystem.PatientAndAppointment.MedicalRecords.Visits;

namespace MyClinicProject_VersionOne.View.HealthCareSystem.PatientAndAppointments.Visit
{
    /// <summary>
    /// Interaction logic for DoctorVisitsView.xaml
    /// </summary>
    public partial class DoctorVisitsView : UserControl
    {
        public DoctorVisitsView()
        {
            InitializeComponent();
            DataContext = new DoctorVisitsViewModel();
        }
    }
}
