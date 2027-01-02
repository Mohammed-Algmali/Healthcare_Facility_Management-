
using System;                                                          // استخدام StringComparison في البحث النصي
using System.Collections.Generic;                                      // استخدام List لحفظ النسخة الكاملة من الأدوار
using System.Collections.ObjectModel;                                  // استخدام ObservableCollection لتحديث DataGrid
using System.Linq;                                                     // استخدام LINQ للتصفية وحساب الإحصائيات
using System.Threading.Tasks;                                          // دعم الدوال غير المتزامنة
using System.Windows;                                                  // التعامل مع نوافذ WPF
using MyClinicProject_VersionOne.Helpers;                              // استخدام نافذة الإشعارات Toast

namespace MyClinicProject_VersionOne.ViewModel.PlatformAdmin.UserAndPermissions.RoleAndPermissios
{
    public class RoleListViewModel : ViewModelBase
    {
        private readonly RoleService _roleService = new();             // خدمة التواصل مع API الأدوار
        private List<RoleListModel> _allRoles = new();                 // نسخة كاملة من الأدوار في الذاكرة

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
            set { _activeRolesCount = value; OnPropertyChanged(); }    // تحديث الإجمالي
        }

        private int _inactiveRolesCount;                               // عدد الأدوار الموقفة
        public int InactiveRolesCount
        {
            get => _inactiveRolesCount;                                // إرجاع الموقفة
            set { _inactiveRolesCount = value; OnPropertyChanged(); }  // تحديث الإجمالي
        }

        private int _cancelledRolesCount;                              // عدد الأدوار الملغاة
        public int CancelledRolesCount
        {
            get => _cancelledRolesCount;                               // إرجاع الملغاة
            set { _cancelledRolesCount = value; OnPropertyChanged(); } // تحديث الإجمالي
        }

        // =====================================================================
        // فلاتر مستوى الدور وحالته
        // =====================================================================

        public ObservableCollection<string> LevelFilters { get; } = new() { "كل الأدوار" };

        private string _selectedLevelFilter = "كل الأدوار";
        public string SelectedLevelFilter
        {
            get => _selectedLevelFilter;
            set
            {
                _selectedLevelFilter = value;
                OnPropertyChanged();
                ApplyFilter();
            }
        }

        public ObservableCollection<string> StatusFilters { get; } =
            new() { "كل الحالات", "Active", "Inactive", "Cancelled" };

        private string _selectedStatusFilter = "كل الحالات";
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
        // البحث النصي
        // =====================================================================

        private string _searchText = string.Empty;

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
        // حالة تحميل البيانات
        // =====================================================================

        private bool _isLoading;

        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                _isLoading = value;
                OnPropertyChanged();
            }
        }

        // =====================================================================
        // أوامر الواجهة
        // =====================================================================

        public RelayCommand RefreshCommand { get; }
        public RelayCommand EditRoleCommand { get; }
        public RelayCommand OpenAddRoleCommand { get; }

        // =====================================================================
        // المشيد
        // =====================================================================

        public RoleListViewModel()
        {
            // أمر تحديث قائمة الأدوار
            RefreshCommand = new RelayCommand(
                async _ => await LoadRolesAsync()
            );

            // =================================================================
            // فتح نافذة إضافة دور جديد
            // =================================================================

            OpenAddRoleCommand = new RelayCommand(_ =>
            {
                var vm = new CreateRoleViewModel();

                var win = new CreateRoleView
                {
                    Owner = Application.Current.MainWindow
                };

                // ربط إغلاق النافذة بنتيجة نجاح العملية
                vm.CloseWithSuccess = () => win.DialogResult = true;

                // تعيين ViewModel للنافذة
                win.DataContext = vm;

                // عرض النافذة وانتظار نتيجة الإغلاق
                if (win.ShowDialog() == true && vm.CreatedRole != null)
                {
                    // إضافة الدور الجديد محلياً إلى بداية القائمة
                    _allRoles.Insert(0, vm.CreatedRole);

                    // تحديث إحصائيات الأدوار
                    UpdateStatistics();

                    // إضافة المستوى إلى قائمة الفلترة إذا لم يكن موجوداً
                    if (vm.CreatedRole.RoleLevel > 0)
                    {
                        string level = $"المستوى {vm.CreatedRole.RoleLevel}";

                        if (!LevelFilters.Contains(level))
                        {
                            LevelFilters.Add(level);
                        }
                    }

                    // تحديث الجدول حسب الفلاتر الحالية
                    ApplyFilter();
                }
            });

            // =================================================================
            // أمر تعديل الدور
            // =================================================================

            EditRoleCommand = new RelayCommand(parameter =>
            {
                if (parameter is RoleListModel row)
                {
                    // سيتم ربط نافذة تعديل الدور عند تنفيذها.
                }
            });

            // تحميل الأدوار تلقائياً عند فتح الشاشة
            _ = LoadRolesAsync();
        }

        // =====================================================================
        // جلب جميع الأدوار من FastAPI
        // =====================================================================

        /// <summary>
        /// جلب الأدوار المسجلة في النظام وتحديث الجدول والإحصائيات.
        /// </summary>
        public async Task LoadRolesAsync()
        {
            IsLoading = true;

            try
            {
                // طلب جميع الأدوار من الخادم
                var (ok, data, error) =
                    await _roleService.GetAllRolesAsync();

                if (ok && data != null)
                {
                    // حفظ القائمة الكاملة في الذاكرة
                    _allRoles = data;

                    // تفريغ فلاتر المستويات السابقة
                    LevelFilters.Clear();

                    // إضافة الخيار الافتراضي
                    LevelFilters.Add("كل الأدوار");

                    // استخراج المستويات بدون تكرار
                    foreach (var level in data
                        .Where(r => r.RoleLevel > 0)
                        .Select(r => $"المستوى {r.RoleLevel}")
                        .Distinct())
                    {
                        LevelFilters.Add(level);
                    }

                    // إعادة تحديد الفلتر الافتراضي
                    SelectedLevelFilter = "كل الأدوار";

                    // تحديث إحصائيات الأدوار
                    UpdateStatistics();

                    // تحديث الجدول
                    ApplyFilter();
                }
                else
                {
                    // عرض الخطأ باستخدام إشعار النظام بدلاً من MessageBox
                    ToastNotificationWindow.ShowToast(
                        string.IsNullOrWhiteSpace(error)
                            ? "تعذر تحميل قائمة الأدوار."
                            : $"تعذر تحميل الأدوار: {error}",
                        true
                    );
                }
            }
            catch (Exception ex)
            {
                // معالجة أخطاء الاتصال أو التنفيذ
                ToastNotificationWindow.ShowToast(
                    $"حدث خطأ أثناء تحميل الأدوار: {ex.Message}",
                    true
                );
            }
            finally
            {
                // إيقاف مؤشر التحميل في جميع الحالات
                IsLoading = false;
            }
        }

        // =====================================================================
        // حساب وتحديث إحصائيات الأدوار
        // =====================================================================

        /// <summary>
        /// حساب إجمالي الأدوار والنشطة والموقفة والملغاة.
        /// </summary>
        private void UpdateStatistics()
        {
            TotalRolesCount = _allRoles.Count;

            ActiveRolesCount = _allRoles.Count(r =>
                string.IsNullOrEmpty(r.RoleStatus) ||
                string.Equals(
                    r.RoleStatus,
                    "Active",
                    StringComparison.OrdinalIgnoreCase
                )
            );

            InactiveRolesCount = _allRoles.Count(r =>
                string.Equals(
                    r.RoleStatus,
                    "Inactive",
                    StringComparison.OrdinalIgnoreCase
                )
            );

            CancelledRolesCount = _allRoles.Count(r =>
                string.Equals(
                    r.RoleStatus,
                    "Cancelled",
                    StringComparison.OrdinalIgnoreCase
                )
            );
        }

        // =====================================================================
        // تصفية الأدوار محلياً
        // =====================================================================

        /// <summary>
        /// تصفية الأدوار حسب الاسم والوصف والمستوى والحالة.
        /// </summary>
        private void ApplyFilter()
        {
            // تفريغ الجدول قبل إعادة التعبئة
            RolesList.Clear();

            var filtered = _allRoles.Where(r =>

                // البحث بالاسم أو الوصف
                (string.IsNullOrWhiteSpace(SearchText) ||
                 (r.RoleName?.Contains(
                     SearchText,
                     StringComparison.OrdinalIgnoreCase
                 ) ?? false) ||
                 (r.RoleDescription?.Contains(
                     SearchText,
                     StringComparison.OrdinalIgnoreCase
                 ) ?? false))

                &&

                // فلترة مستوى الدور
                (string.IsNullOrEmpty(SelectedLevelFilter) ||
                 SelectedLevelFilter == "كل الأدوار" ||
                 $"المستوى {r.RoleLevel}" == SelectedLevelFilter)

                &&

                // فلترة حالة الدور
                (string.IsNullOrEmpty(SelectedStatusFilter) ||
                 SelectedStatusFilter == "كل الحالات" ||
                 string.Equals(
                     r.RoleStatus ?? "Active",
                     SelectedStatusFilter,
                     StringComparison.OrdinalIgnoreCase
                 ))
            );

            // إضافة النتائج المطابقة إلى الجدول
            foreach (var item in filtered)
            {
                RolesList.Add(item);
            }
        }
    }
}
