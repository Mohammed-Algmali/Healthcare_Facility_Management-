
using System.Collections.ObjectModel;

using System.Threading.Tasks;
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.PatientAndAppointment.MedicalRecords.Allergy
{
    public class PatientAllergyListViewModel : ViewModelBase
    {
        private readonly AllergyListService _allergyService;
        private readonly long _medicalFileId;

        public ObservableCollection<PatientAllergyListModel>
            PatientAllergies
        { get; set; }

        public PatientAllergyListViewModel(long medicalFileId)
        {
            _allergyService = new AllergyListService();
            _medicalFileId = medicalFileId;

            PatientAllergies =
                new ObservableCollection<PatientAllergyListModel>();

            _ = LoadPatientAllergiesAsync();
        }

        // جلب الحساسيات الخاصة بالمريض
        public async Task LoadPatientAllergiesAsync()
        {
            var (success, data, errorMessage) =
                await _allergyService.GetPatientAllergiesAsync(
                    _medicalFileId);

            if (success && data != null)
            {
                PatientAllergies.Clear();

                foreach (var allergy in data)
                {
                    PatientAllergies.Add(allergy);
                }
            }
            else
            {
                MessageBox.Show(errorMessage);
            }
        }
    }
}