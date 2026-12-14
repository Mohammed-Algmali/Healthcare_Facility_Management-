using MyClinicProject_VersionOne.ViewModel.HealthCareSystem.MedicalAdministration.Laboratory;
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

namespace MyClinicProject_VersionOne.View.HealthCareSystem.MedicalAdministration.Laboratory
{
    /// <summary>
    /// Interaction logic for CreateTestView.xaml
    /// </summary>
    public partial class CreateTestView : Window
    {
        public CreateTestView()
        {
            InitializeComponent();
            DataContext = new CreateLabOrderViewModel();
        }
    }
}
