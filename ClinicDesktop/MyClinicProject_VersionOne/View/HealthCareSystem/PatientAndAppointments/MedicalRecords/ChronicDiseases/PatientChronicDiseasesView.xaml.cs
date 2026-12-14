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

namespace MyClinicProject_VersionOne.View.HealthCareSystem.PatientAndAppointments.MedicalRecords.ChronicDiseases
{
    /// <summary>
    /// Interaction logic for PatientChronicDiseasesView.xaml
    /// </summary>
    public partial class PatientChronicDiseasesView : UserControl
    {
        private readonly long _medicalFileId;

        private readonly PatientChronicDiseaseListViewModel _viewModel;

        public PatientChronicDiseasesView(long medicalFileId)
        {
            InitializeComponent();

            _medicalFileId = medicalFileId;

            _viewModel = new PatientChronicDiseaseListViewModel(medicalFileId);

            DataContext = _viewModel;
        }


        // فتح نافذة إضافة مرض مزمن للمريض
        private async void AddChronicDisease_Click(
            object sender,
            RoutedEventArgs e)
        {
            AddPatientChronicDiseases window =
                new AddPatientChronicDiseases(_medicalFileId);

            window.ShowDialog();

            // تحديث الجدول بعد إغلاق نافذة الإضافة
            await _viewModel.LoadPatientChronicDiseasesAsync();
        }
    }
}
