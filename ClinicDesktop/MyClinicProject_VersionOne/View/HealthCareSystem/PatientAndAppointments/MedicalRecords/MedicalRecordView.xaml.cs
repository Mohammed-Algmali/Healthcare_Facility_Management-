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

namespace MyClinicProject_VersionOne.View.HealthCareSystem.PatientAndAppointments.MedicalRecords
{
    /// <summary>
    /// Interaction logic for MedicalRecordView.xaml
    /// </summary>
    public partial class MedicalRecordView : UserControl
    {
        private PatientListModel? _patient;
        public MedicalRecordView()
        {
            InitializeComponent();
        }
        public MedicalRecordView(PatientListModel patient)
        {
            InitializeComponent();
            _patient = patient;
            DataContext = patient;
        }
        private void Allergies_Click(object sender, RoutedEventArgs e)
        {
            MedicalContentPanel.Content =
                new AllergiesView(_patient!.MedicalFileId);
        }
        private void Surgeries_Click(object sender, RoutedEventArgs e)
        {
            MedicalContentPanel.Content =
                new PatientSurgeriesView(_patient!.MedicalFileId);
        }
        // عرض الأمراض المزمنة الخاصة بالمريض
        private void ChronicDiseases_Click(object sender, RoutedEventArgs e)
        {
            MedicalContentPanel.Content =
                new PatientChronicDiseasesView(_patient!.MedicalFileId);
        }

        // فتح نموذج التاريخ المرضي للمريض المحدد
        private void MedicalHistory_Click(object sender, RoutedEventArgs e)
        {

            MedicalContentPanel.Content = new MedicalHistoryView(_patient!.MedicalFileId);

        }

    }
}
