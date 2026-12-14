
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.PatientAndAppointment.MedicalRecords.Surgery
{
    public class SurgeryListViewModel : ViewModelBase
    {
        private readonly SurgeryService _surgeryService;

        // القائمة التي سترتبط بالـ DataGrid وتحدث الواجهة تلقائياً
        public ObservableCollection<SurgeryListModel> Surgeries { get; set; }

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

        public SurgeryListViewModel()
        {
            _surgeryService = new SurgeryService();
            Surgeries = new ObservableCollection<SurgeryListModel>();

            RefreshCommand = new RelayCommand(async _ => await LoadSurgeriesAsync());

            // التحميل التلقائي عند فتح الواجهة
            _ = LoadSurgeriesAsync();
        }

        // دالة جلب العمليات من السيرفس وتعبئة القائمة
        public async Task LoadSurgeriesAsync()
        {
            IsLoading = true;

            var (success, data, errorMessage) =
                await _surgeryService.GetSurgeriesAsync();

            IsLoading = false;

            if (success && data != null)
            {
                Surgeries.Clear();

                foreach (var item in data)
                {
                    Surgeries.Add(item);
                }
            }
            else
            {
                MessageBox.Show(
                    errorMessage,
                    "تنبيه",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
            }
        }
    }
}



