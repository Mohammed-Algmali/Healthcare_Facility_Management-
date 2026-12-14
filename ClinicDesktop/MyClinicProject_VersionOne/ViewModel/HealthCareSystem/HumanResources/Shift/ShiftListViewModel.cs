

using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.HumanResources.Shift
{
    public class ShiftListViewModel : ViewModelBase
    {
        private readonly ShiftService _shiftService;

        // نسخة كاملة في الذاكرة لتسهيل البحث المحلي بدون طلبات متكررة للسيرفر
        private List<ShiftResponseModel> _allShifts = new();

        // القائمة المرتبطة بالـ DataGrid في الواجهة
        public ObservableCollection<ShiftResponseModel> Shifts { get; } = new();

        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(); }
        }

        private string _errorMessage = string.Empty;
        public string ErrorMessage
        {
            get => _errorMessage;
            set { _errorMessage = value; OnPropertyChanged(); }
        }

        private string _searchText = string.Empty;
        public string SearchText
        {
            get => _searchText;
            set
            {
                _searchText = value;
                OnPropertyChanged();
                ApplyFilter(); // تصفية القائمة فور الكتابة
            }
        }

        // أمر تحديث القائمة يدوياً
        public RelayCommand RefreshCommand { get; }
        public RelayCommand EditShiftCommand { get; }
        public ShiftListViewModel()
        {
            _shiftService = new ShiftService();

            RefreshCommand = new RelayCommand(async _ => await LoadShiftsAsync());

            // ... بقية الأوامر الموجودة لديك مثل LoadShiftsCommand و AddShiftCommand
            EditShiftCommand = new RelayCommand(async param => await ExecuteEditShiftAsync(param));
        

        // تحميل الورديات تلقائياً بمجرد فتح الشاشة
        _ = LoadShiftsAsync();
        }

        /// <summary>
        /// جلب جميع الورديات من السيرفر وتحديث الجدول
        /// </summary>
        public async Task LoadShiftsAsync()
        {
            IsLoading = true;
            ErrorMessage = string.Empty;

            var (success, data, error) = await _shiftService.GetAllShiftsAsync();

            if (success && data != null)
            {
                _allShifts = data;
                ApplyFilter();
            }
            else
            {
                ErrorMessage = error;
            }

            IsLoading = false;
        }

        /// <summary>
        /// تصفية الورديات حسب نص البحث وتحديث ObservableCollection
        /// </summary>
        private void ApplyFilter()
        {
            Shifts.Clear();

            var filtered = string.IsNullOrWhiteSpace(SearchText)
                ? _allShifts
                : _allShifts.Where(s =>
                    (!string.IsNullOrEmpty(s.ShiftName) && s.ShiftName.Contains(SearchText, System.StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(s.ShiftType) && s.ShiftType.Contains(SearchText, System.StringComparison.OrdinalIgnoreCase)));

            foreach (var shift in filtered)
            {
                Shifts.Add(shift);
            }
        }


        private async Task ExecuteEditShiftAsync(object? parameter)
        {
            if (parameter is not ShiftResponseModel selectedShift)
                return;

            // فتح نافذة التعديل مباشرة بالبيانات الكاملة للصف المحدد
            var editVm = new EditShiftViewModel(selectedShift);
            var editWindow = new EditShiftView
            {
                DataContext = editVm,
                Owner = Application.Current.MainWindow
            };

            if (editWindow.ShowDialog() == true)
            {
                // تحديث الجدول وبطاقات الإحصائيات بعد الحفظ بنجاح
                await LoadShiftsAsync();
            }
        }
    }
}
