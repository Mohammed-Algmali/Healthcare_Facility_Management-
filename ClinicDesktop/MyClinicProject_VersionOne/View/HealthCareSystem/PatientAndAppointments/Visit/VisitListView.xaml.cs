using System.Windows.Controls;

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