
using System;                                                          // استخدام StringComparison في البحث النصي
using System.Collections.Generic;                                      // استخدام List لحفظ النسخة الكاملة من الأدوار في الذاكرة
using System.Collections.ObjectModel;                                  // استخدام ObservableCollection لتحديث DataGrid تلقائياً
using System.Linq;                                                     // استخدام LINQ لتصفية الأدوار وحساب الإحصائيات
using System.Threading.Tasks;                                          // دعم الدوال غير المتزامنة async/await
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.PlatformAdmin.UserAndPermissions.RoleAndPermissios
{
    public class RoleListViewModel : ViewModelBase
    {
        private readonly RoleService _roleService = new();             // خدمة التواصل مع API الأدوار
        private List<RoleListModel> _allRoles = new();                 // نسخة كاملة في الذاكرة لتسريع البحث المحلي بدون طلبات متكررة

        public ObservableCollection<RoleListModel> RolesList { get; } = new(); // قائمة الأدوار المعروضة في DataGrid

        private RoleListModel? _selectedRole;                          // الدور المحدد حالياً في الجدول
        public RoleListModel? SelectedRole
        {
            get => _selectedRole;                                      // إرجاع الدور المحدد
            set { _selectedRole = value; OnPropertyChanged(); }        // تحديث الدور المحدد وإشعار الواجهة
        }

        private int _totalRolesCount;                                  // إجمالي عدد الأدوار
        public int TotalRolesCount
        {
            get => _totalRolesCount;                                   // إرجاع الإجمالي
            set { _totalRolesCount = value; OnPropertyChanged(); }     // تحديث الإجمالي
        }

        private int _activeRolesCount;                                 // عدد الأدوار النشطة
        public int ActiveRolesCount
        {
            get => _activeRolesCount;                                  // إرجاع النشطة
            set { _activeRolesCount = value; OnPropertyChanged(); }    // تحديث النشطة
        }

        private int _inactiveRolesCount;                               // عدد الأدوار الموقفة
        public int InactiveRolesCount
        {
            get => _inactiveRolesCount;                                // إرجاع الموقفة
            set { _inactiveRolesCount = value; OnPropertyChanged(); }  // تحديث الموقفة
        }

        private int _cancelledRolesCount;                              // عدد الأدوار الملغاة
        public int CancelledRolesCount
        {
            get => _cancelledRolesCount;                               // إرجاع الملغاة
            set { _cancelledRolesCount = value; OnPropertyChanged(); } // تحديث الملغاة
        }

        public ObservableCollection<string> LevelFilters { get; } = new() { "كل الأدوار" }; // خيارات فلتر المستوى
        private string _selectedLevelFilter = "كل الأدوار";            // المستوى المختار حالياً
        public string SelectedLevelFilter
        {
            get => _selectedLevelFilter;                               // إرجاع المستوى المختار
            set { _selectedLevelFilter = value; OnPropertyChanged(); ApplyFilter(); } // إعادة الفلترة عند التغيير
        }

        public ObservableCollection<string> StatusFilters { get; } = new() { "كل الحالات", "Active", "Inactive", "Cancelled" }; // خيارات فلتر الحالة
        private string _selectedStatusFilter = "كل الحالات";          // الحالة المختارة حالياً
        public string SelectedStatusFilter
        {
            get => _selectedStatusFilter;                              // إرجاع الحالة المختارة
            set { _selectedStatusFilter = value; OnPropertyChanged(); ApplyFilter(); } // إعادة الفلترة عند التغيير
        }

        private string _searchText = string.Empty;                     // نص البحث المباشر
        public string SearchText
        {
            get => _searchText;                                        // إرجاع نص البحث
            set
            {
                _searchText = value;                                   // تحديث نص البحث
                OnPropertyChanged();                                   // إشعار الواجهة
                ApplyFilter();                                         // تنفيذ التصفية بمجرد الكتابة
            }
        }

        private bool _isLoading;                                       // مؤشر حالة التحميل
        public bool IsLoading
        {
            get => _isLoading;                                         // إرجاع حالة التحميل
            set { _isLoading = value; OnPropertyChanged(); }           // تحديث حالة التحميل
        }

        public RelayCommand RefreshCommand { get; }                      // أمر تحديث القائمة يدوياً
        public RelayCommand EditRoleCommand { get; }                     // أمر تعديل الدور المحدد
        public RelayCommand OpenAddRoleCommand { get; }                  // أمر فتح نافذة إضافة دور جديد

        public RoleListViewModel()
        {
            RefreshCommand = new RelayCommand(async _ => await LoadRolesAsync()); // ربط زر التحديث بدالة الجلب

            // أمر فتح نافذة إضافة دور جديد وإضافته للجدول محلياً عند نجاح الحفظ
            OpenAddRoleCommand = new RelayCommand(_ =>
            {
                var vm = new CreateRoleViewModel();                    // إنشاء ViewModel الإضافة
                var win = new CreateRoleView { Owner = Application.Current.MainWindow }; // إنشاء نافذة الإضافة

                vm.CloseWithSuccess = () => win.DialogResult = true;   // ربط دالة الإغلاق بإرجاع true عند نجاح الحفظ
                win.DataContext = vm;                                  // إسناد الـ DataContext للنافذة

                if (win.ShowDialog() == true && vm.CreatedRole != null) // عند إغلاق النافذة بنجاح
                {
                    _allRoles.Insert(0, vm.CreatedRole);               // إدراج الدور الجديد في أول القائمة محلياً بدون طلب السيرفر
                    UpdateStatistics();                                // إعادة حساب عدادات بطاقات الإحصائيات الأربع

                    if (vm.CreatedRole.RoleLevel > 0)                  // إضافة المستوى إلى قائمة الفلتر إذا كان جديداً
                    {
                        string lvl = $"المستوى {vm.CreatedRole.RoleLevel}";
                        if (!LevelFilters.Contains(lvl))
                            LevelFilters.Add(lvl);
                    }

                    ApplyFilter();                                     // تحديث الجدول الظاهر في الشاشة فوراً
                }
            });

            // أمر فتح نافذة تعديل الدور عند النقر على زر "تعديل"
            EditRoleCommand = new RelayCommand(p =>
            {
                if (p is RoleListModel row)                            // التحقق من نوع العنصر الممرر من الصف
                {
                    // سيتم تفعيله عند إنشاء نافذة EditRoleView بنفس الأسلوب
                }
            });

            _ = LoadRolesAsync();                                      // تحميل جميع الأدوار تلقائياً بمجرد فتح الشاشة
        }

        /// <summary>
        /// جلب جميع الأدوار من FastAPI وتحديث الجدول
        /// </summary>
        public async Task LoadRolesAsync()
        {
            IsLoading = true;                                          // تفعيل مؤشر التحميل
            var (ok, data, error) = await _roleService.GetAllRolesAsync(); // طلب جميع الأدوار من السيرفر
            if (ok && data != null)
            {
                _allRoles = data;                                      // حفظ القائمة الكاملة في الذاكرة

                LevelFilters.Clear();                                  // تفريغ قائمة فلتر المستويات القديمة
                LevelFilters.Add("كل الأدوار");                        // إضافة الخيار الافتراضي
                foreach (var lvl in data.Where(r => r.RoleLevel > 0).Select(r => $"المستوى {r.RoleLevel}").Distinct())
                {
                    LevelFilters.Add(lvl);                             // استخراج المستويات بدون تكرار وإضافتها للفلتر
                }

                SelectedLevelFilter = "كل الأدوار";                    // تحديد الخيار الافتراضي
                UpdateStatistics();                                    // تحديث عدادات البطاقات الأربع
                ApplyFilter();                                         // عرض جميع الأدوار وتطبيق الفلترة
            }
            else
            {
                MessageBox.Show($"تعذر تحميل الأدوار:\n{error}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error); // عرض الخطأ إن وجد
            }
            IsLoading = false;                                         // إيقاف مؤشر التحميل
        }

        /// <summary>
        /// حساب وتحديث عدادات بطاقات الإحصائيات الأربع
        /// </summary>
        private void UpdateStatistics()
        {
            TotalRolesCount = _allRoles.Count;                         // إجمالي الأدوار
            ActiveRolesCount = _allRoles.Count(r => string.IsNullOrEmpty(r.RoleStatus) || string.Equals(r.RoleStatus, "Active", StringComparison.OrdinalIgnoreCase)); // النشطة
            InactiveRolesCount = _allRoles.Count(r => string.Equals(r.RoleStatus, "Inactive", StringComparison.OrdinalIgnoreCase)); // الموقفة
            CancelledRolesCount = _allRoles.Count(r => string.Equals(r.RoleStatus, "Cancelled", StringComparison.OrdinalIgnoreCase)); // الملغاة
        }

        /// <summary>
        /// تصفية الأدوار محلياً حسب الاسم أو الوصف أو المستوى أو الحالة
        /// </summary>
        private void ApplyFilter()
        {
            RolesList.Clear();                                         // تفريغ الجدول قبل إعادة التعبئة

            var filtered = _allRoles.Where(r =>
                (string.IsNullOrWhiteSpace(SearchText) ||               // الشرط الأول: البحث بالاسم أو الوصف
                 (r.RoleName?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false) ||
                 (r.RoleDescription?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false)) &&
                (string.IsNullOrEmpty(SelectedLevelFilter) || SelectedLevelFilter == "كل الأدوار" || // الشرط الثاني: فلتر المستوى
                 $"المستوى {r.RoleLevel}" == SelectedLevelFilter) &&
                (string.IsNullOrEmpty(SelectedStatusFilter) || SelectedStatusFilter == "كل الحالات" || // الشرط الثالث: فلتر الحالة
                 string.Equals(r.RoleStatus ?? "Active", SelectedStatusFilter, StringComparison.OrdinalIgnoreCase)));

            foreach (var item in filtered)
            {
                RolesList.Add(item);                                   // إضافة العناصر المطابقة للجدول
            }
        }
    }
}