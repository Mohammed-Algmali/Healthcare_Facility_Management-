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
using System.Windows.Shapes;

namespace MyClinicProject_VersionOne.View.HealthCareSystem.PatientAndAppointments.MedicalRecords.ChronicDiseases
{
    /// <summary>
    /// Interaction logic for AddPatientChronicDiseases.xaml
    /// </summary>
    public partial class AddPatientChronicDiseases : Window
    {
        public AddPatientChronicDiseases()
        {
            InitializeComponent();
        }


        public AddPatientChronicDiseases(long medicalFileId)
        {
            InitializeComponent();

            DataContext = new PatientChronicDiseaseCreateViewModel(medicalFileId);
        }
    }
}
