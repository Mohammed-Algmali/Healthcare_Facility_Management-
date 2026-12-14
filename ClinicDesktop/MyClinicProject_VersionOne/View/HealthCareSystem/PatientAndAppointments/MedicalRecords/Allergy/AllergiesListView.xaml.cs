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

namespace MyClinicProject_VersionOne.View.HealthCareSystem.PatientAndAppointments.MedicalRecords.Allergy
{
    /// <summary>
    /// Interaction logic for AllergiesListView.xaml
    /// </summary>
    public partial class AllergiesListView : UserControl
    {
        public AllergiesListView()
        {
            InitializeComponent();
            this.DataContext = new AllergyListViewModel();
        }
    }
}
