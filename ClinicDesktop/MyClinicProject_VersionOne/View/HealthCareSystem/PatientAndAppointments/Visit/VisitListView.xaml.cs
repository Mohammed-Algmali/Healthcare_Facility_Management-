using System.Windows.Controls;
using MyClinicProject_VersionOne.ViewModel.HealthCareSystem.PatientAndAppointment.MedicalRecords.Visits;

namespace MyClinicProject_VersionOne.View.HealthCareSystem.PatientAndAppointments.Visit
{
    public partial class VisitListView : UserControl
    {
        public VisitListView()
        {
            InitializeComponent();
            DataContext = new VisitListViewModel();
        }
    }
}