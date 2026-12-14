

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.HumanResources
{
    /// ViewModel شاشة إدارة الموظفين؛ يدير جلب البيانات، البحث الفوري، الفلترة، وفتح نوافذ الإضافة والتعديل
    /// </summary>
    public class EmployeeListViewModel : ViewModelBase
    {
        // خدمة الاتصال بمسارات الموظفين في خادم FastAPI
        private readonly EmployeeService _employeeService;

        // القائمة الكاملة المحفوظة في الذاكرة لتسريع البحث والفلترة بدون طلب السيرفر في كل مرة
        private List<EmployeeListModel> _allEmployees = new();

        // =====================================================================
        // 1. القوائم المرتبطة بالواجهة (الجدول + قوائم الفلاتر)
        // =====================================================================
        /// <summary>
        /// القائمة المراقبة المرتبطة بالـ DataGrid لعرض الموظفين بعد الفلترة
        /// </summary>
        public ObservableCollection<EmployeeListModel> Employees { get; set; }

        /// <summary>
        /// خيارات فلتر الدور الوظيفي (تتعبأ تلقائياً من السيرفر وتبدأ بخيار "الكل")
        /// </summary>
        public ObservableCollection<string> RoleFilters { get; } = new() { "الكل" };

        /// <summary>
        /// خيارات فلتر الحالة الوظيفية (الكل، نشط، غير نشط)
        /// </summary>
        public ObservableCollection<string> StatusFilters { get; } = new() { "الكل", "Active", "Inactive" };

        // =====================================================================
        // 2. خصائص البحث والفلترة وعداد البطاقة ومؤشر التحميل
        // =====================================================================
        private string _searchText = string.Empty;
        /// <summary>
        /// نص البحث بالاسم أو رقم الهاتف؛ كل تغيير فيه ينفذ الفلترة فوراً
        /// </summary>
        public string SearchText
        {
            get => _searchText;
            set { _searchText = value; OnPropertyChanged(); ApplyFilter(); } // تحديث الخاصية ثم إعادة الفلترة
        }

        private string _selectedRoleFilter = "الكل";
        /// <summary>
        /// الدور الوظيفي المختار من القائمة المنسدلة للفلترة
        /// </summary>
        public string SelectedRoleFilter
        {
            get => _selectedRoleFilter;
            set { _selectedRoleFilter = value; OnPropertyChanged(); ApplyFilter(); } // إعادة الفلترة عند تغيير الدور
        }

        private string _selectedStatusFilter = "الكل";
        /// <summary>
        /// الحالة الوظيفية المختارة من القائمة المنسدلة للفلترة
        /// </summary>
        public string SelectedStatusFilter
        {
            get => _selectedStatusFilter;
            set { _selectedStatusFilter = value; OnPropertyChanged(); ApplyFilter(); } // إعادة الفلترة عند تغيير الحالة
        }

        private int _totalEmployeesCount;
        /// <summary>
        /// إجمالي عدد الموظفين المسجلين (يُعرض في البطاقة الإحصائية)
        /// </summary>
        public int TotalEmployeesCount
        {
            get => _totalEmployeesCount;
            set { _totalEmployeesCount = value; OnPropertyChanged(); }
        }

        private bool _isLoading;
        /// <summary>
        /// مؤشر التحميل أثناء جلب البيانات أو حفظها مع السيرفر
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
        // 3. الأوامر والمشيّد (Commands & Constructor)
        // =====================================================================
        /// <summary>أمر إعادة تحميل قائمة الموظفين من السيرفر</summary>
        public RelayCommand RefreshCommand { get; }

        /// <summary>أمر فتح نافذة إضافة موظف جديد</summary>
        public RelayCommand OpenCreateEmployeeCommand { get; }

        /// <summary>أمر فتح نافذة تعديل بيانات الموظف المحدد في الجدول</summary>
        public RelayCommand EditEmployeeCommand { get; }

        /// <summary>
        /// المشيد (Constructor): تهيئة الخدمة، القوائم، والأوامر وتحميل الموظفين
        /// </summary>
        public EmployeeListViewModel()
        {
            _employeeService = new EmployeeService();
            Employees = new ObservableCollection<EmployeeListModel>();

            // ربط أمر التحديث بدالة الجلب غير المتزامنة
            RefreshCommand = new RelayCommand(async _ => await LoadEmployeesAsync());

            // ربط أمر الإضافة بدالة فتح نافذة الإنشاء
            OpenCreateEmployeeCommand = new RelayCommand(_ => ExecuteOpenCreateEmployee());

            // ربط أمر التعديل بدالة جلب تفاصيل الموظف وفتح نافذة التعديل
            EditEmployeeCommand = new RelayCommand(async param => await ExecuteEditEmployeeAsync(param));

            // تحميل الموظفين تلقائياً عند فتح الشاشة لأول مرة
            _ = LoadEmployeesAsync();
        }

        // =====================================================================
        // 4. دوال الجلب، الفلترة، الإضافة، والتعديل
        // =====================================================================
        /// <summary>
        /// جلب قائمة موظفي المنشأة من الـ API وتعبئة الفلاتر والجدول
        /// </summary>
        public async Task LoadEmployeesAsync()
        {
            IsLoading = true; // تفعيل مؤشر التحميل

            // استدعاء السيرفس لجلب موظفي المنشأة الحالية
            var (success, data, errorMessage) = await _employeeService.GetEmployeesAsync();

            IsLoading = false; // إيقاف مؤشر التحميل

            if (success && data != null)
            {
                _allEmployees = data;                        // حفظ النسخة الكاملة في الذاكرة
                TotalEmployeesCount = _allEmployees.Count;   // تحديث عداد البطاقة الإحصائية

                // تعبئة فلتر الأدوار تلقائياً من البيانات المجلوبة بدون تكرار
                RoleFilters.Clear();
                RoleFilters.Add("الكل");
                foreach (var role in data.Select(e => e.RoleName).Where(r => !string.IsNullOrWhiteSpace(r)).Distinct())
                {
                    RoleFilters.Add(role);
                }
                SelectedRoleFilter = "الكل"; // ضبط الاختيار الافتراضي على "الكل"

                ApplyFilter(); // عرض البيانات في الجدول
            }
            else
            {
                // إظهار رسالة تنبيه في حال فشل الاتصال أو حدوث خطأ من السيرفر
                MessageBox.Show(errorMessage, "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        /// <summary>
        /// تصفية الموظفين محلياً حسب (البحث النصي + الدور الوظيفي + الحالة)
        /// </summary>
        private void ApplyFilter()
        {
            // تفريغ القائمة الظاهرة في الجدول قبل إعادة تعبئتها بالنتائج المطابقة
            Employees.Clear();

            // المرور على كل موظف (e) والتحقق من 3 شروط معاً (&&)
            var filtered = _allEmployees.Where(e =>
                // 1. شرط البحث النصي: إذا كان مربع البحث فارغاً تجاوز الشرط، وإلا ابحث في الاسم أو رقم الهاتف
                (string.IsNullOrWhiteSpace(SearchText) ||
                 (e.UserFullName?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false) ||
                 (e.UserPhone?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false)) &&

                // 2. شرط الدور الوظيفي: إذا كان الفلتر فارغاً أو "الكل" اقبل الجميع، وإلا طابق الدور المختار
                (string.IsNullOrEmpty(SelectedRoleFilter) || SelectedRoleFilter == "الكل" ||
                 e.RoleName == SelectedRoleFilter) &&

                // 3. شرط الحالة: إذا كان الفلتر فارغاً أو "الكل" اقبل الجميع، وإلا طابق الحالة المختارة
                (string.IsNullOrEmpty(SelectedStatusFilter) || SelectedStatusFilter == "الكل" ||
                 e.EmployeeStatus == SelectedStatusFilter));

            // إضافة الموظفين المطابقين للشروط إلى ObservableCollection ليظهروا في DataGrid فوراً
            foreach (var item in filtered)
            {
                Employees.Add(item);
            }
        }

        /// <summary>
        /// فتح نافذة إضافة موظف جديد وإضافته للجدول محلياً بدون إعادة تحميل من السيرفر
        /// </summary>
        private void ExecuteOpenCreateEmployee()
        {
            // إنشاء ViewModel الإضافة ونافذة الإضافة وتوسيطها فوق النافذة الرئيسية
            var vm = new CreateEmployeeViewModel();
            var view = new CreateEmployeeView
            {
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = Application.Current.MainWindow
            };

            // ربط دالة الإغلاق عند نجاح الحفظ بإرجاع true لـ ShowDialog()
            vm.CloseWithSuccess = () => view.DialogResult = true;
            view.DataContext = vm;

            // فتح النافذة والانتظار؛ إذا تم الحفظ بنجاح نضيف الموظف الجديد محلياً
            if (view.ShowDialog() == true && vm.CreatedEmployee != null)
            {
                _allEmployees.Insert(0, vm.CreatedEmployee); // إدراج الموظف في أول القائمة
                TotalEmployeesCount = _allEmployees.Count;   // تحديث عداد البطاقة

                // إضافة الدور الجديد إلى قائمة الفلترة إن لم يكن موجوداً
                if (!string.IsNullOrWhiteSpace(vm.CreatedEmployee.RoleName) &&
                    !RoleFilters.Contains(vm.CreatedEmployee.RoleName))
                {
                    RoleFilters.Add(vm.CreatedEmployee.RoleName);
                }

                ApplyFilter(); // تحديث الجدول الظاهر فوراً
            }
        }

        /// <summary>
        /// جلب البيانات الكاملة للموظف المحدد وفتح نافذة التعديل ثم تحديث الجدول عند الحفظ
        /// </summary>
        private async Task ExecuteEditEmployeeAsync(object parameter)
        {
            // التأكد من أن المعرف الممرر من زر التعديل رقم صحيح
            if (parameter == null || !int.TryParse(parameter.ToString(), out int employeeId))
                return;

            // جلب كامل تفاصيل الموظف من السيرفر قبل فتح نافذة التعديل
            IsLoading = true;
            var (success, data, errorMessage) = await _employeeService.GetEmployeeByIdAsync(employeeId);
            IsLoading = false;

            // في حال فشل الجلب، عرض رسالة خطأ وإيقاف العملية
            if (!success || data == null)
            {
                MessageBox.Show($"تعذر جلب بيانات الموظف:\n{errorMessage}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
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

            // فتح النافذة؛ وإذا أُغلقت بعد حفظ ناجح، نحدّث الجدول
            if (editWindow.ShowDialog() == true)
            {
                await LoadEmployeesAsync();
            }
        }
    }

}