
using System.Windows.Controls;


namespace MyClinicProject_VersionOne.View.HealthCareSystem.PatientAndAppointments.MedicalRecords.ChronicDiseases
{
    /// <summary>
    /// Interaction logic for ChronicDiseasesListView.xaml
    /// </summary>
    public partial class ChronicDiseasesListView : UserControl
    {
        public ChronicDiseasesListView()
        {
            InitializeComponent();
            DataContext = new ChronicDiseaseListViewModel();
        }


       
    }
}
