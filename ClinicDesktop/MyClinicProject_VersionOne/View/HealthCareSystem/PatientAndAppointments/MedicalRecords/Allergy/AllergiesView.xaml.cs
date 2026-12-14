
using System.Windows;
using System.Windows.Controls;
namespace MyClinicProject_VersionOne.View.HealthCareSystem.PatientAndAppointments.MedicalRecords.Allergy
{
    /// <summary>
    /// Interaction logic for AllergiesView.xaml
    /// </summary>
    public partial class AllergiesView : UserControl
    {

        private readonly long _medicalFileId;
        private readonly PatientAllergyListViewModel _viewModel;

        public AllergiesView(long medicalFileId)
        {
            InitializeComponent();

            _medicalFileId = medicalFileId;


            _viewModel = new PatientAllergyListViewModel(medicalFileId);

            DataContext = _viewModel;
        }

        private void AddAllergy_Click(object sender, RoutedEventArgs e)
        {
            AddPatientAllergy window = new AddPatientAllergy(_medicalFileId);

            window.ShowDialog();
        }

    }
}
