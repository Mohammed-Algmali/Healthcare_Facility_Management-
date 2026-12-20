
// ==============================================================================
// نموذج العرض الرئيسي لشاشة إدارة الموظفين (EmployeeListViewModel)
//
// المسؤوليات الرئيسية:
// 1. جلب قائمة الموظفين وعرضها مع دعم البحث الفوري والفلترة بالدور والحالة.
// 2. حساب إحصائيات الموظفين حسب إجمالي الموظفين وحالاتهم الوظيفية.
// 3. التحكم في ظهور زر الإضافة والعرض والتعديل حسب الصلاحيات.
// 4. إدراج الموظف الجديد محلياً في الجدول فور إغلاق نافذة الإضافة بنجاح.
// 5. عرض التنبيهات والأخطاء عبر ToastNotificationWindow الموحد.
// ==============================================================================

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using MyClinicProject_VersionOne.Services;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.HumanResources
{
    /// <summary>
    /// ViewModel شاشة إدارة الموظفين؛ يدير جلب البيانات والإحصائيات
    /// والبحث والفلترة وفتح نوافذ الإضافة والتعديل.
    /// </summary>
    public class EmployeeListViewModel : ViewModelBase
    {
        // خدمة الاتصال بمسارات الموظفين في خادم FastAPI
        private readonly EmployeeService _employeeService;

        // القائمة الكاملة المحفوظة في الذاكرة لتسريع البحث والفلترة
        // دون الحاجة إلى إرسال طلب جديد إلى السيرفر عند كل تغيير.
        private List<EmployeeListModel> _allEmployees = new();

        // =====================================================================
        // 1. خصائص الصلاحيات المرتبطة بالواجهة
        // =====================================================================

        /// <summary>
        /// يحدد ما إذا كان المستخدم يملك صلاحية تسجيل موظف جديد.
        /// يُستخدم لإظهار زر الإضافة في الواجهة.
        /// </summary>
        public bool CanCreateEmployee =>
            UserSession.HasPermission(PermissionCodes.Employees.Create);

        /// <summary>
        /// التحقق من صلاحية عرض تفاصيل الموظف.
        /// </summary>
        public bool CanViewEmployeeDetails =>
            UserSession.HasPermission(PermissionCodes.Employees.ViewDetails);

        /// <summary>
        /// التحقق من صلاحية تعديل الموظف.
        /// يشترط امتلاك صلاحية عرض التفاصيل وصلاحية التعديل معاً،
        /// لأن فتح نافذة التعديل يحتاج أولاً إلى جلب بيانات الموظف.
        /// </summary>
        public bool CanEditEmployee =>
            UserSession.HasAllPermissions(
                PermissionCodes.Employees.ViewDetails,
                PermissionCodes.Employees.Update
            );

        /// <summary>
        /// تحديد ظهور زر عرض تفاصيل الموظف أو إخفائه بالكامل.
        /// </summary>
        public Visibility ViewEmployeeButtonVisibility =>
            CanViewEmployeeDetails
                ? Visibility.Visible
                : Visibility.Collapsed;

        /// <summary>
        /// تحديد ظهور زر تعديل الموظف أو إخفائه بالكامل.
        /// </summary>
        public Visibility EditEmployeeButtonVisibility =>
            CanEditEmployee
                ? Visibility.Visible
                : Visibility.Collapsed;


        // =====================================================================
        // 2. القوائم المرتبطة بالواجهة (الجدول + قوائم الفلاتر)
        // =====================================================================

        /// <summary>
        /// القائمة المراقبة المرتبطة بالـ DataGrid لعرض الموظفين بعد الفلترة.
        /// </summary>
        public ObservableCollection<EmployeeListModel> Employees { get; set; }

        /// <summary>
        /// خيارات فلتر الدور الوظيفي.
        /// تبدأ بخيار عرض جميع الأدوار.
        /// </summary>
        public ObservableCollection<string> RoleFilters { get; }
            = new() { "الكل" };

        /// <summary>
        /// خيارات فلتر الحالة الوظيفية.
        /// تشمل جميع الحالات المعتمدة للموظفين.
        /// </summary>
        public ObservableCollection<string> StatusFilters { get; }
            = new() { "الكل", "Active", "Inactive", "Suspended" };


        // =====================================================================
        // 3. خصائص البحث والفلترة
        // =====================================================================

        private string _searchText = string.Empty;

        /// <summary>
        /// نص البحث بالاسم أو رقم الهاتف.
        /// كل تغيير فيه ينفذ الفلترة فوراً.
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

        private string _selectedRoleFilter = "الكل";

        /// <summary>
        /// الدور الوظيفي المختار من القائمة المنسدلة للفلترة.
        /// </summary>
        public string SelectedRoleFilter
        {
            get => _selectedRoleFilter;
            set
            {
                _selectedRoleFilter = value;
                OnPropertyChanged();
                ApplyFilter();
            }
        }

        private string _selectedStatusFilter = "الكل";

        /// <summary>
        /// الحالة الوظيفية المختارة من القائمة المنسدلة للفلترة.
        /// </summary>
        public string SelectedStatusFilter
        {
            get => _selectedStatusFilter;
            set
            {
                _selectedStatusFilter = value;
                OnPropertyChanged();
                ApplyFilter();
            }
        }


        // =====================================================================
        // 4. خصائص بطاقات إحصائيات الموظفين
        // =====================================================================

        private int _totalEmployeesCount;

        /// <summary>
        /// إجمالي عدد الموظفين المسجلين في المنشأة الحالية.
        /// يشمل جميع حالات الموظفين.
        /// </summary>
        public int TotalEmployeesCount
        {
            get => _totalEmployeesCount;
            set
            {
                _totalEmployeesCount = value;
                OnPropertyChanged();
            }
        }

        private int _activeEmployeesCount;

        /// <summary>
        /// عدد الموظفين الذين حالتهم الوظيفية Active.
        /// </summary>
        public int ActiveEmployeesCount
        {
            get => _activeEmployeesCount;
            set
            {
                _activeEmployeesCount = value;
                OnPropertyChanged();
            }
        }

        private int _inactiveEmployeesCount;

        /// <summary>
        /// عدد الموظفين الذين حالتهم الوظيفية Inactive.
        /// </summary>
        public int InactiveEmployeesCount
        {
            get => _inactiveEmployeesCount;
            set
            {
                _inactiveEmployeesCount = value;
                OnPropertyChanged();
            }
        }

        private int _suspendedEmployeesCount;

        /// <summary>
        /// عدد الموظفين الذين حالتهم الوظيفية Suspended.
        /// </summary>
        public int SuspendedEmployeesCount
        {
            get => _suspendedEmployeesCount;
            set
            {
                _suspendedEmployeesCount = value;
                OnPropertyChanged();
            }
        }


        // =====================================================================
        // 5. مؤشر التحميل
        // =====================================================================

        private bool _isLoading;

        /// <summary>
        /// مؤشر التحميل أثناء جلب البيانات أو تنفيذ العمليات مع السيرفر.
        /// </summary>
        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                _isLoading = value;
                OnPropertyChanged(nameof(IsLoading));
            }
        }


        // =====================================================================
        // 6. الأوامر والمشيّد (Commands & Constructor)
        // =====================================================================

        /// <summary>
        /// أمر إعادة تحميل قائمة الموظفين من السيرفر.
        /// </summary>
        public RelayCommand RefreshCommand { get; }

        /// <summary>
        /// أمر فتح نافذة إضافة موظف جديد.
        /// </summary>
        public RelayCommand OpenCreateEmployeeCommand { get; }

        /// <summary>
        /// أمر فتح نافذة تعديل بيانات الموظف المحدد في الجدول.
        /// </summary>
        public RelayCommand EditEmployeeCommand { get; }

        /// <summary>
        /// المشيّد: تهيئة الخدمة والقوائم والأوامر وتحميل الموظفين.
        /// </summary>
        public EmployeeListViewModel()
        {
            _employeeService = new EmployeeService();

            Employees = new ObservableCollection<EmployeeListModel>();

            // ربط أمر التحديث بدالة الجلب غير المتزامنة
            RefreshCommand = new RelayCommand(
                async _ => await LoadEmployeesAsync()
            );

            // ربط أمر الإضافة بدالة فتح نافذة الإنشاء
            // مع التحقق من صلاحية employees.create
            OpenCreateEmployeeCommand = new RelayCommand(
                execute: _ => ExecuteOpenCreateEmployee(),
                canExecute: _ => CanCreateEmployee
            );

            // ربط أمر التعديل بدالة جلب تفاصيل الموظف وفتح نافذة التعديل
            // مع منع التنفيذ عند عدم امتلاك الصلاحيات المطلوبة.
            EditEmployeeCommand = new RelayCommand(
                async param => await ExecuteEditEmployeeAsync(param),
                _ => CanEditEmployee
            );

            // تحميل الموظفين تلقائياً عند فتح الشاشة لأول مرة
            _ = LoadEmployeesAsync();
        }


        // =====================================================================
        // 7. دوال جلب الموظفين وتحديث الإحصائيات
        // =====================================================================

        /// <summary>
        /// جلب قائمة موظفي المنشأة من API وتعبئة الفلاتر والجدول والإحصائيات.
        /// </summary>
        public async Task LoadEmployeesAsync()
        {
            // تفعيل مؤشر التحميل
            IsLoading = true;

            try
            {
                // استدعاء الخدمة لجلب موظفي المنشأة الحالية
                var (success, data, errorMessage) =
                    await _employeeService.GetEmployeesAsync();

                if (success && data != null)
                {
                    // حفظ القائمة الكاملة للموظفين في الذاكرة
                    _allEmployees = data;

                    // تحديث بطاقات إحصائيات الموظفين
                    UpdateEmployeeStatistics();

                    // ---------------------------------------------------------
                    // تعبئة فلتر الأدوار تلقائياً من البيانات المجلوبة
                    // مع منع تكرار أسماء الأدوار.
                    // ---------------------------------------------------------

                    RoleFilters.Clear();
                    RoleFilters.Add("الكل");

                    foreach (var role in data
                        .Select(e => e.RoleName)
                        .Where(r => !string.IsNullOrWhiteSpace(r))
                        .Distinct())
                    {
                        RoleFilters.Add(role);
                    }

                    // ضبط الاختيار الافتراضي على جميع الأدوار
                    SelectedRoleFilter = "الكل";

                    // عرض البيانات في الجدول بعد تطبيق الفلاتر
                    ApplyFilter();
                }
                else
                {
                    // إظهار إشعار الخطأ عند فشل الاتصال أو رفض الصلاحية
                    ToastNotificationWindow.ShowToast(
                        errorMessage,
                        isError: true
                    );
                }
            }
            catch (Exception ex)
            {
                // عرض الأخطاء غير المتوقعة من خلال نظام الإشعارات الموحد
                ToastNotificationWindow.ShowToast(
                    $"تعذر تحميل قائمة الموظفين: {ex.Message}",
                    isError: true
                );
            }
            finally
            {
                // إيقاف مؤشر التحميل دائماً
                IsLoading = false;
            }
        }

        /// <summary>
        /// حساب إجمالي الموظفين وتوزيعهم حسب الحالة الوظيفية.
        /// يتم الحساب من القائمة الكاملة دون التأثر بالبحث أو الفلاتر.
        /// </summary>
        private void UpdateEmployeeStatistics()
        {
            // حساب إجمالي جميع الموظفين
            TotalEmployeesCount = _allEmployees.Count;

            // حساب الموظفين النشطين
            ActiveEmployeesCount = _allEmployees.Count(e =>
                string.Equals(
                    e.EmployeeStatus,
                    "Active",
                    StringComparison.OrdinalIgnoreCase
                )
            );

            // حساب الموظفين غير النشطين
            InactiveEmployeesCount = _allEmployees.Count(e =>
                string.Equals(
                    e.EmployeeStatus,
                    "Inactive",
                    StringComparison.OrdinalIgnoreCase
                )
            );

            // حساب الموظفين الموقوفين
            SuspendedEmployeesCount = _allEmployees.Count(e =>
                string.Equals(
                    e.EmployeeStatus,
                    "Suspended",
                    StringComparison.OrdinalIgnoreCase
                )
            );
        }


        // =====================================================================
        // 8. دالة البحث والفلترة
        // =====================================================================

        /// <summary>
        /// تصفية الموظفين محلياً حسب البحث النصي والدور والحالة الوظيفية.
        /// </summary>
        private void ApplyFilter()
        {
            // تفريغ القائمة الظاهرة في الجدول قبل إعادة تعبئتها
            Employees.Clear();

            // المرور على الموظفين والتحقق من شروط البحث والفلترة
            var filtered = _allEmployees.Where(e =>

                // 1. شرط البحث النصي:
                // البحث في الاسم الكامل أو رقم الهاتف.
                (string.IsNullOrWhiteSpace(SearchText) ||
                 (e.UserFullName?.Contains(
                     SearchText,
                     StringComparison.OrdinalIgnoreCase
                 ) ?? false) ||
                 (e.UserPhone?.Contains(
                     SearchText,
                     StringComparison.OrdinalIgnoreCase
                 ) ?? false)) &&

                // 2. شرط الدور الوظيفي:
                // قبول جميع الأدوار عند اختيار "الكل".
                (string.IsNullOrEmpty(SelectedRoleFilter) ||
                 SelectedRoleFilter == "الكل" ||
                 e.RoleName == SelectedRoleFilter) &&

                // 3. شرط الحالة الوظيفية:
                // قبول جميع الحالات عند اختيار "الكل".
                (string.IsNullOrEmpty(SelectedStatusFilter) ||
                 SelectedStatusFilter == "الكل" ||
                 e.EmployeeStatus == SelectedStatusFilter)
            );

            // إضافة الموظفين المطابقين للشروط إلى الجدول
            foreach (var item in filtered)
            {
                Employees.Add(item);
            }
        }


        // =====================================================================
        // 9. دوال إضافة الموظفين
        // =====================================================================

        /// <summary>
        /// فتح نافذة إضافة موظف جديد وإضافته للجدول محلياً
        /// بعد إتمام عملية الحفظ بنجاح.
        /// </summary>
        private void ExecuteOpenCreateEmployee()
        {
            // التحقق من امتلاك صلاحية إضافة موظف جديد
            if (!CanCreateEmployee)
            {
                ToastNotificationWindow.ShowToast(
                    "ليس لديك صلاحية إضافة موظف أو طبيب جديد.",
                    isError: true
                );

                return;
            }

            // إنشاء ViewModel الإضافة ونافذة الإضافة
            // وتوسيط النافذة فوق النافذة الرئيسية
            var vm = new CreateEmployeeViewModel();

            var view = new CreateEmployeeView
            {
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = Application.Current.MainWindow
            };

            // ربط دالة الإغلاق عند نجاح الحفظ
            // بإرجاع true من ShowDialog()
            vm.CloseWithSuccess = () => view.DialogResult = true;

            view.DataContext = vm;

            // فتح النافذة وانتظار نتيجة الحفظ
            if (view.ShowDialog() == true &&
                vm.CreatedEmployee != null)
            {
                // إدراج الموظف الجديد في أول القائمة الكاملة
                _allEmployees.Insert(0, vm.CreatedEmployee);

                // تحديث إحصائيات الموظفين بعد الإضافة
                UpdateEmployeeStatistics();

                // إضافة الدور الجديد إلى قائمة الفلترة إن لم يكن موجوداً
                if (!string.IsNullOrWhiteSpace(
                        vm.CreatedEmployee.RoleName) &&
                    !RoleFilters.Contains(
                        vm.CreatedEmployee.RoleName))
                {
                    RoleFilters.Add(vm.CreatedEmployee.RoleName);
                }

                // تحديث الجدول الظاهر بعد الإضافة
                ApplyFilter();
            }
        }


        // =====================================================================
        // 10. دوال تعديل الموظفين
        // =====================================================================

        /// <summary>
        /// جلب البيانات الكاملة للموظف المحدد وفتح نافذة التعديل،
        /// ثم تحديث الجدول بعد نجاح الحفظ.
        /// </summary>
        private async Task ExecuteEditEmployeeAsync(object parameter)
        {
            // التحقق من الصلاحيات قبل تنفيذ العملية
            if (!CanEditEmployee)
            {
                ToastNotificationWindow.ShowToast(
                    "ليس لديك صلاحية عرض تفاصيل الموظف وتعديله.",
                    isError: true
                );

                return;
            }

            // التأكد من أن المعرف الممرر من زر التعديل رقم صحيح
            if (parameter == null ||
                !int.TryParse(parameter.ToString(), out int employeeId))
            {
                return;
            }

            try
            {
                // جلب كامل تفاصيل الموظف من السيرفر قبل فتح نافذة التعديل
                IsLoading = true;

                var (success, data, errorMessage) =
                    await _employeeService.GetEmployeeByIdAsync(employeeId);

                // في حال فشل الجلب، عرض إشعار الخطأ وإيقاف العملية
                if (!success || data == null)
                {
                    ToastNotificationWindow.ShowToast(
                        $"تعذر جلب بيانات الموظف: {errorMessage}",
                        isError: true
                    );

                    return;
                }

                // تهيئة ViewModel التعديل وتمرير بيانات الموظف إليه
                var editViewModel = new EditEmployeeViewMode(data);

                // إنشاء نافذة التعديل وتوسيطها فوق النافذة الرئيسية
                var editWindow = new EditEmployeeView
                {
                    DataContext = editViewModel,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    Owner = Application.Current.MainWindow
                };

                // فتح نافذة التعديل
                // وإذا أُغلقت بعد حفظ ناجح، نعيد تحميل القائمة والإحصائيات
                if (editWindow.ShowDialog() == true)
                {
                    await LoadEmployeesAsync();
                }
            }
            catch (Exception ex)
            {
                // عرض أي خطأ غير متوقع باستخدام نظام الإشعارات الموحد
                ToastNotificationWindow.ShowToast(
                    $"تعذر فتح نافذة تعديل الموظف: {ex.Message}",
                    isError: true
                );
            }
            finally
            {
                // إيقاف مؤشر التحميل بعد انتهاء العملية
                IsLoading = false;
            }
        }
    }
}
