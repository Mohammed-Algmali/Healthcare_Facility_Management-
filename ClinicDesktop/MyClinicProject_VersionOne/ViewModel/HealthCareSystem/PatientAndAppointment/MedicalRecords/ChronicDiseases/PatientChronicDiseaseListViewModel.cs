using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.PatientAndAppointment.MedicalRecords.ChronicDiseases
{

    public class PatientChronicDiseaseListViewModel : ViewModelBase
    {
        private readonly ChronicDiseaseListService _chronicDiseaseService;

        private readonly long _medicalFileId;

        public ObservableCollection<PatientChronicDiseaseListModel> PatientChronicDiseases { get; set; }


        public PatientChronicDiseaseListViewModel(long medicalFileId)
        {
            _chronicDiseaseService = new ChronicDiseaseListService();

            _medicalFileId = medicalFileId;

            PatientChronicDiseases =
                new ObservableCollection<PatientChronicDiseaseListModel>();

            _ = LoadPatientChronicDiseasesAsync();
        }


        // عرض الأمراض المزمنة الخاصة بالمريض
        public async Task LoadPatientChronicDiseasesAsync()
        {
            var (success, data, errorMessage) =
                await _chronicDiseaseService.GetPatientChronicDiseasesAsync(_medicalFileId);

            if (success && data != null)
            {
                PatientChronicDiseases.Clear();

                foreach (var disease in data)
                {
                    PatientChronicDiseases.Add(disease);
                }
            }
            else
            {
                MessageBox.Show(errorMessage);
            }
        }
    }
}
