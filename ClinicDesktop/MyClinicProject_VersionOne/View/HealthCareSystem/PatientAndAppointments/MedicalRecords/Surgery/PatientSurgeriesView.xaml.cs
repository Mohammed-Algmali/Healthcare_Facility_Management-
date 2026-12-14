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
    /// Interaction logic for PatientSurgeriesView.xaml
    /// </summary>
    public partial class PatientSurgeriesView : UserControl
    {
        private readonly long _medicalFileId;

        private readonly PatientSurgeryListViewModel _viewModel;

        public PatientSurgeriesView(long medicalFileId)
        {
            InitializeComponent();

            _medicalFileId = medicalFileId;

            _viewModel = new PatientSurgeryListViewModel(medicalFileId);

            DataContext = _viewModel;
        }

        private void AddSurgery_Click(object sender, RoutedEventArgs e)
        {
            AddPatientSurgery window =
                new AddPatientSurgery(_medicalFileId);

            window.ShowDialog();
        }
    }
}
