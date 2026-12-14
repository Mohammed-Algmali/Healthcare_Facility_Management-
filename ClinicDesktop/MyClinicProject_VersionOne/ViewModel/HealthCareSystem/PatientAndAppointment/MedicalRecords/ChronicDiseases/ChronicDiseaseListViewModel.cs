
using System.Collections.ObjectModel;

using System.Threading.Tasks;
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.PatientAndAppointment.MedicalRecords.ChronicDiseases
{
    public class ChronicDiseaseListViewModel : ViewModelBase
    {
        private readonly ChronicDiseaseListService _chronicDiseaseService;

        // القائمة التي سترتبط بالـ DataGrid
        public ObservableCollection<ChronicDiseaseListModel> ChronicDiseases { get; set; }

        // مؤشر التحميل
        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                _isLoading = value;
                OnPropertyChanged(nameof(IsLoading));
            }
        }

        // أمر إعادة تحميل البيانات
        public RelayCommand RefreshCommand { get; }

        public ChronicDiseaseListViewModel()
        {
            _chronicDiseaseService = new ChronicDiseaseListService();
            ChronicDiseases = new ObservableCollection<ChronicDiseaseListModel>();

            RefreshCommand = new RelayCommand(async _ => await LoadChronicDiseasesAsync());

            // التحميل التلقائي عند فتح الواجهة
            _ = LoadChronicDiseasesAsync();
        }

        // دالة جلب الأمراض المزمنة من السيرفس وتعبئة القائمة
        public async Task LoadChronicDiseasesAsync()
        {
            IsLoading = true;

            var (success, data, errorMessage) =
                await _chronicDiseaseService.GetChronicDiseasesAsync();

            IsLoading = false;

            if (success && data != null)
            {
                ChronicDiseases.Clear();

                foreach (var item in data)
                {
                    ChronicDiseases.Add(item);
                }
            }
            else
            {
                MessageBox.Show(errorMessage, "تنبيه",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}
