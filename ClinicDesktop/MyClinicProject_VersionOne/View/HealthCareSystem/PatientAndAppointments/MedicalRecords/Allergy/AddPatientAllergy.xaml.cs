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

namespace MyClinicProject_VersionOne.View.HealthCareSystem.PatientAndAppointments.MedicalRecords.Allergy
{
    /// <summary>
    /// Interaction logic for AddPatientAllergy.xaml
    /// </summary>
    public partial class AddPatientAllergy : Window
    {
        public AddPatientAllergy()
        {
            InitializeComponent();
        }


        public AddPatientAllergy(long medicalFileId)
        {
            InitializeComponent();
            DataContext = new PatientAllergyCreateViewModel(medicalFileId);
        }
    }
}
