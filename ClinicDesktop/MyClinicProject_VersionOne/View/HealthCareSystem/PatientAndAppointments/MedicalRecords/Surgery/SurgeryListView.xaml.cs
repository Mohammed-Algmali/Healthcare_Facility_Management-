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

namespace MyClinicProject_VersionOne.View.HealthCareSystem.PatientAndAppointments.MedicalRecords.Surgery
{
    /// <summary>
    /// Interaction logic for SurgeryListView.xaml
    /// </summary>
    public partial class SurgeryListView : UserControl
    {
        public SurgeryListView()
        {
            InitializeComponent();
        }

        private void btsu_Click(object sender, RoutedEventArgs e)
        {
            CreateTestView view = new CreateTestView();
            view.ShowDialog();


        }
    }
}
