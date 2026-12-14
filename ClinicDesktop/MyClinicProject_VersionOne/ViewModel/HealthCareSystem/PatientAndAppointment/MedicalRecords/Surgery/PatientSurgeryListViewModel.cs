using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.PatientAndAppointment.MedicalRecords.Surgery
{
    public class PatientSurgeryListViewModel : ViewModelBase
    {
        private readonly SurgeryService _surgeryService;

        private readonly long _medicalFileId;

        public ObservableCollection<PatientSurgeryListModel>
            PatientSurgeries
        { get; set; }

        public PatientSurgeryListViewModel(long medicalFileId)
        {
            _surgeryService = new SurgeryService();

            _medicalFileId = medicalFileId;

            PatientSurgeries =
                new ObservableCollection<PatientSurgeryListModel>();

            _ = LoadPatientSurgeriesAsync();
        }

        public async Task LoadPatientSurgeriesAsync()
        {
            var (success, data, errorMessage) =
                await _surgeryService.GetPatientSurgeriesAsync(_medicalFileId);

            if (success && data != null)
            {
                PatientSurgeries.Clear();

                foreach (var surgery in data)
                {
                    PatientSurgeries.Add(surgery);
                }
            }
            else
            {
                MessageBox.Show(errorMessage);
            }
        }
    }
}