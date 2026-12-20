using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using MyClinicProject_VersionOne.View.HealthCareSystem.HumanResources.Shifts;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.HumanResources.Shift
{
    /// <summary>
    /// نموذج العرض الرئيسي لشاشة إدارة الورديات.
    /// مسؤول عن تحميل الورديات والبحث فيها وحساب الإحصائيات
    /// والتحكم في الصلاحيات وفتح نوافذ الإنشاء والتعديل.
    /// </summary>
    public class ShiftListViewModel : ViewModelBase
    {
        // خدمة الاتصال بمسارات الورديات في الباك إند
        private readonly ShiftService _shiftService;

        // نسخة كاملة في الذاكرة لتسهيل البحث المحلي دون طلبات متكررة للسيرفر
        private List<ShiftResponseModel> _allShifts = new();

        // =====================================================================
        // 1. خصائص الصلاحيات المرتبطة بالواجهة
        // =====================================================================

        /// <summary>
        /// تحديد امتلاك المستخدم صلاحية إنشاء وردية جديدة.
        /// </summary>
        public bool CanCreateShift =>
            UserSession.HasPermission(PermissionCodes.Shifts.Create);

        /// <summary>
        /// تحديد امتلاك المستخدم صلاحية عرض تفاصيل الوردية.
        /// </summary>
        public bool CanViewShiftDetails =>
            UserSession.HasPermission(PermissionCodes.Shifts.ViewDetails);

        /// <summary>
        /// تحديد امتلاك المستخدم صلاحية تعديل الورديات.
        /// </summary>
        public bool CanEditShift =>
            UserSession.HasPermission(PermissionCodes.Shifts.Update);

        // =====================================================================
        // 2. القائمة المرتبطة بالجدول
        // =====================================================================

        /// <summary>
        /// القائمة المراقبة المرتبطة بالـ DataGrid لعرض الورديات.
        /// </summary>
        public ObservableCollection<ShiftResponseModel> Shifts { get; } = new();

        // =====================================================================
        // 3. إحصائيات الورديات المرتبطة ببطاقات الشاشة
        // =====================================================================

        private int _totalShiftsCount;

        /// <summary>
        /// إجمالي عدد الورديات المسجلة في المنشأة الحالية.
        /// </summary>
        public int TotalShiftsCount
        {
            get => _totalShiftsCount;
            set
            {
                _totalShiftsCount = value;
                OnPropertyChanged();
            }
        }

        private int _activeShiftsCount;

        /// <summary>
        /// عدد الورديات النشطة.
        /// </summary>
        public int ActiveShiftsCount
        {
            get => _activeShiftsCount;
            set
            {
                _activeShiftsCount = value;
                OnPropertyChanged();
            }
        }

        private int _morningShiftsCount;

        /// <summary>
        /// عدد الورديات الصباحية.
        /// </summary>
        public int MorningShiftsCount
        {
            get => _morningShiftsCount;
            set
            {
                _morningShiftsCount = value;
                OnPropertyChanged();
            }
        }

        private int _eveningShiftsCount;

        /// <summary>
        /// عدد الورديات المسائية.
        /// </summary>
        public int EveningShiftsCount
        {
            get => _eveningShiftsCount;
            set
            {
                _eveningShiftsCount = value;
                OnPropertyChanged();
            }
        }

        private int _nightShiftsCount;

        /// <summary>
        /// عدد الورديات الليلية.
        /// </summary>
        public int NightShiftsCount
        {
            get => _nightShiftsCount;
            set
            {
                _nightShiftsCount = value;
                OnPropertyChanged();
            }
        }

        // =====================================================================
        // 4. خصائص البحث ومؤشر التحميل ورسائل الحالة
        // =====================================================================

        private bool _isLoading;

        /// <summary>
        /// مؤشر التحميل أثناء الاتصال بالسيرفر.
        /// </summary>
        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                _isLoading = value;
                OnPropertyChanged();
            }
        }

        private string _errorMessage = string.Empty;

        /// <summary>
        /// الاحتفاظ برسالة الخطأ عند الحاجة إليها داخل الواجهة.
        /// </summary>
        public string ErrorMessage
        {
            get => _errorMessage;
            set
            {
                _errorMessage = value;
                OnPropertyChanged();
            }
        }

        private string _searchText = string.Empty;

        /// <summary>
        /// نص البحث في اسم الوردية أو نوعها.
        /// يتم تحديث القائمة فور تغيير النص.
        /// </summary>
        public string SearchText
        {
            get => _searchText;
            set
            {
                _searchText = value;
                OnPropertyChanged();
                ApplyFilter();
            }
        }

        // =====================================================================
        // 5. الأوامر
        // =====================================================================

        /// <summary>
        /// أمر إعادة تحميل قائمة الورديات.
        /// </summary>
        public RelayCommand RefreshCommand { get; }

        /// <summary>
        /// أمر فتح نافذة إنشاء وردية جديدة.
        /// </summary>
        public RelayCommand OpenCreateShiftCommand { get; }

        /// <summary>
        /// أمر فتح نافذة تعديل الوردية المحددة.
        /// </summary>
        public RelayCommand EditShiftCommand { get; }

        // =====================================================================
        // 6. المُنشئ
        // =====================================================================

        public ShiftListViewModel()
        {
            _shiftService = new ShiftService();

            // ربط أمر تحديث القائمة بدالة تحميل الورديات
            RefreshCommand = new RelayCommand(
                async _ => await LoadShiftsAsync()
            );

            // ربط أمر إنشاء وردية جديدة مع التحقق من الصلاحية
            OpenCreateShiftCommand = new RelayCommand(
                execute: async _ => await ExecuteOpenCreateShiftAsync(),
                canExecute: _ => CanCreateShift
            );

            // ربط أمر تعديل الوردية بدالة فتح نافذة التعديل
            EditShiftCommand = new RelayCommand(
                async parameter => await ExecuteEditShiftAsync(parameter)
            );

            // تحميل الورديات تلقائياً عند فتح الشاشة
            _ = LoadShiftsAsync();
        }

        // =====================================================================
        // 7. تحميل قائمة الورديات
        // =====================================================================

        /// <summary>
        /// جلب جميع الورديات التابعة للمنشأة الحالية من السيرفر.
        /// </summary>
        public async Task LoadShiftsAsync()
        {
            IsLoading = true;
            ErrorMessage = string.Empty;

            try
            {
                // استدعاء الخدمة لجلب الورديات
                var (success, data, error) =
                    await _shiftService.GetAllShiftsAsync();

                if (success && data != null)
                {
                    // حفظ نسخة البيانات الكاملة في الذاكرة
                    _allShifts = data;

                    // تحديث البطاقات الإحصائية بعد تحميل البيانات
                    UpdateShiftStatistics();

                    // تطبيق البحث وعرض النتائج
                    ApplyFilter();
                }
                else
                {
                    // تحديد رسالة الخطأ
                    ErrorMessage = string.IsNullOrWhiteSpace(error)
                        ? "تعذر تحميل قائمة الورديات."
                        : error;

                    // عرض إشعار الخطأ الموحد
                    ToastNotificationWindow.ShowToast(
                        ErrorMessage,
                        isError: true
                    );
                }
            }
            catch
            {
                // التعامل مع الأخطاء غير المتوقعة
                ErrorMessage = "حدث خطأ غير متوقع أثناء تحميل قائمة الورديات.";

                // عرض إشعار الخطأ الموحد
                ToastNotificationWindow.ShowToast(
                    ErrorMessage,
                    isError: true
                );
            }
            finally
            {
                // إيقاف مؤشر التحميل سواء نجحت العملية أو فشلت
                IsLoading = false;
            }
        }

        // =====================================================================
        // 8. حساب إحصائيات الورديات
        // =====================================================================

        /// <summary>
        /// حساب إحصائيات الورديات لتحديث البطاقات في واجهة العرض.
        /// </summary>
        private void UpdateShiftStatistics()
        {
            // إجمالي الورديات
            TotalShiftsCount = _allShifts.Count;

            // الورديات النشطة
            ActiveShiftsCount = _allShifts.Count(s =>
                string.Equals(
                    s.ShiftStatus,
                    "Active",
                    StringComparison.OrdinalIgnoreCase
                )
            );

            // الورديات الصباحية
            MorningShiftsCount = _allShifts.Count(s =>
                string.Equals(
                    s.ShiftType,
                    "صباحية",
                    StringComparison.OrdinalIgnoreCase
                )
                ||
                string.Equals(
                    s.ShiftType,
                    "Morning",
                    StringComparison.OrdinalIgnoreCase
                )
            );

            // الورديات المسائية
            EveningShiftsCount = _allShifts.Count(s =>
                string.Equals(
                    s.ShiftType,
                    "مسائية",
                    StringComparison.OrdinalIgnoreCase
                )
                ||
                string.Equals(
                    s.ShiftType,
                    "Evening",
                    StringComparison.OrdinalIgnoreCase
                )
            );

            // الورديات الليلية
            NightShiftsCount = _allShifts.Count(s =>
                string.Equals(
                    s.ShiftType,
                    "ليلية",
                    StringComparison.OrdinalIgnoreCase
                )
                ||
                string.Equals(
                    s.ShiftType,
                    "Night",
                    StringComparison.OrdinalIgnoreCase
                )
            );
        }

        // =====================================================================
        // 9. فتح نافذة إنشاء وردية جديدة
        // =====================================================================

        /// <summary>
        /// فتح نافذة إنشاء وردية جديدة بعد التحقق من صلاحية المستخدم.
        /// </summary>
        /// <summary>
        /// فتح نافذة إنشاء وردية جديدة بعد التحقق من صلاحية المستخدم.
        /// </summary>
        private async Task ExecuteOpenCreateShiftAsync()
        {
            // التحقق من امتلاك صلاحية إنشاء وردية
            if (!CanCreateShift)
            {
                ToastNotificationWindow.ShowToast(
                    "ليس لديك صلاحية إنشاء وردية جديدة.",
                    isError: true
                );

                return;
            }

            // إنشاء نموذج العرض الخاص بإضافة الوردية
            var createViewModel = new CreateShiftViewModel();

            // إنشاء نافذة الإضافة وربطها بنموذج العرض
            var createWindow = new CreateShiftView
            {
                DataContext = createViewModel,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = Application.Current.MainWindow
            };

            // ربط نجاح الإنشاء بإغلاق النافذة بنتيجة نجاح
            createViewModel.CloseWithSuccess = () =>
                createWindow.DialogResult = true;

            // فتح النافذة وانتظار نتيجة الإغلاق
            if (createWindow.ShowDialog() == true)
            {
                // تحديث قائمة الورديات والبطاقات بعد نجاح الإنشاء
                await LoadShiftsAsync();
            }
        }

        // =====================================================================
        // 10. البحث والفلترة المحلية
        // =====================================================================

        /// <summary>
        /// تصفية الورديات حسب اسم الوردية أو نوعها.
        /// </summary>
        private void ApplyFilter()
        {
            // تفريغ القائمة الظاهرة قبل إعادة تعبئتها
            Shifts.Clear();

            // تطبيق البحث محلياً على البيانات المحملة
            var filtered = string.IsNullOrWhiteSpace(SearchText)
                ? _allShifts
                : _allShifts.Where(s =>
                    (!string.IsNullOrEmpty(s.ShiftName) &&
                     s.ShiftName.Contains(
                         SearchText,
                         StringComparison.OrdinalIgnoreCase
                     ))
                    ||
                    (!string.IsNullOrEmpty(s.ShiftType) &&
                     s.ShiftType.Contains(
                         SearchText,
                         StringComparison.OrdinalIgnoreCase
                     ))
                );

            // إضافة النتائج المطابقة إلى الجدول
            foreach (var shift in filtered)
            {
                Shifts.Add(shift);
            }
        }

        // =====================================================================
        // 11. فتح نافذة تعديل الوردية
        // =====================================================================

        /// <summary>
        /// فتح نافذة تعديل بيانات الوردية المحددة بعد التحقق من الصلاحية.
        /// </summary>
        private async Task ExecuteEditShiftAsync(object? parameter)
        {
            // التأكد من أن العنصر المحدد يمثل وردية
            if (parameter is not ShiftResponseModel selectedShift)
                return;

            // التحقق من امتلاك صلاحية تعديل الورديات
            if (!CanEditShift)
            {
                ToastNotificationWindow.ShowToast(
                    "ليس لديك صلاحية تعديل الورديات.",
                    isError: true
                );

                return;
            }

            // إنشاء نموذج العرض الخاص بالتعديل
            var editVm = new EditShiftViewModel(selectedShift);

            // إنشاء نافذة التعديل وتوسيطها فوق النافذة الرئيسية
            var editWindow = new EditShiftView
            {
                DataContext = editVm,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = Application.Current.MainWindow
            };

            // تحديث القائمة والبطاقات عند نجاح التعديل
            if (editWindow.ShowDialog() == true)
            {
                await LoadShiftsAsync();
            }
        }
    }
}