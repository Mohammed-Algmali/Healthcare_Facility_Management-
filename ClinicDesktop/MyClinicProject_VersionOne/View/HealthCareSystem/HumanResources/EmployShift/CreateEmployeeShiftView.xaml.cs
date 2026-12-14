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

namespace MyClinicProject_VersionOne.View.HealthCareSystem.HumanResources.EmployShift
{
    /// <summary>
    /// Interaction logic for CreateEmployeeShiftView.xaml
    /// </summary>
    public partial class CreateEmployeeShiftView : Window
    {
        public CreateEmployeeShiftView()
        {
            InitializeComponent();
            DataContext = new EmployeeCreateViewModel();
        }
    }
}
