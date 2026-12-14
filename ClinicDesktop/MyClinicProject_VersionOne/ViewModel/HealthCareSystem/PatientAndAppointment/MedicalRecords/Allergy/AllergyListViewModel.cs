
using System.Collections.ObjectModel;

using System.Threading.Tasks;
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.PatientAndAppointment.MedicalRecords.Allergy
{
    public class AllergyListViewModel : ViewModelBase
    {
        private readonly AllergyListService _allergyService;

        // القائمة التي سترتبط بالـ DataGrid
        public ObservableCollection<AllergyListModel> Allergies { get; set; }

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

        public AllergyListViewModel()
        {
            _allergyService = new AllergyListService();
            Allergies = new ObservableCollection<AllergyListModel>();

            RefreshCommand = new RelayCommand(async _ => await LoadAllergiesAsync());

            // التحميل التلقائي عند فتح الواجهة
            _ = LoadAllergiesAsync();
        }

        // دالة جلب البيانات من السيرفس وتعبئة القائمة
        public async Task LoadAllergiesAsync()
        {
            IsLoading = true;

            var (success, data, errorMessage) =
                await _allergyService.GetAllergiesAsync();

            IsLoading = false;

            if (success && data != null)
            {
                Allergies.Clear();

                foreach (var item in data)
                {
                    Allergies.Add(item);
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

