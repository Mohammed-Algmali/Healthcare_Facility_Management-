

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.PlatformAdmin.UserAndPermissions.PlatformTeam
{
    /// <summary>
    /// فيومودل شاشة إدارة المستخدمين الموحدة مع التحديث المحلي التلقائي للجدول والإحصائيات
    /// </summary>
    public class PlatformTeamListViewModel : ViewModelBase
    {
        private readonly UserService _userService = new UserService();

        // نسخة كاملة في الذاكرة لتسريع البحث والتحديث المحلي بدون طلبات متكررة للسيرفر
        private List<UserManagementModel> _allUsers = new();

        // =====================================================================
        // 1. خصائص بطاقات الإحصائيات
        // =====================================================================

        private int _totalUsersCount;
        public int TotalUsersCount
        {
            get => _totalUsersCount;
            set { _totalUsersCount = value; OnPropertyChanged(); } // إجمالي جميع المستخدمين
        }

        private int _activeUsersCount;
        public int ActiveUsersCount
        {
            get => _activeUsersCount;
            set { _activeUsersCount = value; OnPropertyChanged(); } // عدد الحسابات النشطة
        }

        private int _facilityManagersCount;
        public int FacilityManagersCount
        {
            get => _facilityManagersCount;
            set { _facilityManagersCount = value; OnPropertyChanged(); } // عدد مستخدمي ومدراء المنشآت
        }

        private int _platformTeamCount;
        public int PlatformTeamCount
        {
            get => _platformTeamCount;
            set { _platformTeamCount = value; OnPropertyChanged(); } // عدد أعضاء فريق المنصة (المنشأة 1)
        }

        // =====================================================================
        // 2. خصائص الجدول والبحث والفلترة والتحميل
        // =====================================================================

        /// <summary>
        /// قائمة المستخدمين المعروضة في DataGrid
        /// </summary>
        public ObservableCollection<UserManagementModel> UsersList { get; } = new();

        private UserManagementModel? _selectedUser;
        public UserManagementModel? SelectedUser
        {
            get => _selectedUser;
            set { _selectedUser = value; OnPropertyChanged(); }  // الصف المحدد حالياً في الجدول
        }

        /// <summary>
        /// قائمة فلترة النطاق (فريق المنصة / المنشآت)
        /// </summary>
        public ObservableCollection<string> UserScopeFilters { get; } = new()
        {
            "الكل",
            "فريق المنصة",
            "مدراء ومستخدمو المنشآت"
        };

        private string _selectedScopeFilter = "الكل";
        public string SelectedScopeFilter
        {
            get => _selectedScopeFilter;
            set { _selectedScopeFilter = value; OnPropertyChanged(); ApplyFilter(); } // تطبيق الفلتر فوراً
        }

        /// <summary>
        /// قائمة فلترة حالة الحساب
        /// </summary>
        public ObservableCollection<string> StatusFilters { get; } = new()
        {
            "الكل",
            "Active",
            "Inactive"
        };

        private string _selectedStatusFilter = "الكل";
        public string SelectedStatusFilter
        {
            get => _selectedStatusFilter;
            set { _selectedStatusFilter = value; OnPropertyChanged(); ApplyFilter(); } // تطبيق الفلتر فوراً
        }

        private string _searchText = string.Empty;
        /// <summary>
        /// نص البحث؛ كل تغيير فيه يفلتر الجدول فوراً
        /// </summary>
        public string SearchText
        {
            get => _searchText;
            set
            {
                _searchText = value;
                OnPropertyChanged();
                ApplyFilter();                                   // تنفيذ التصفية بمجرد الكتابة
            }
        }

        private bool _isLoading;
        /// <summary>
        /// مؤشر حالة التحميل أثناء جلب البيانات من السيرفر
        /// </summary>
        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(); }
        }

        // =====================================================================
        // 3. الأوامر (Commands)
        // =====================================================================

        public RelayCommand RefreshCommand { get; }              // أمر تحديث القائمة يدوياً
        public RelayCommand AddUserCommand { get; }              // أمر فتح نافذة إضافة مستخدم جديد
        public RelayCommand EditUserCommand { get; }             // أمر فتح نافذة تعديل بيانات المستخدم
        public RelayCommand ResetPasswordCommand { get; }        // أمر فتح نافذة إعادة تعيين كلمة المرور

        public PlatformTeamListViewModel()
        {
            RefreshCommand = new RelayCommand(async _ => await LoadUsersAsync());

            // 1. أمر إضافة مستخدم جديد وتحديث الجدول والإحصائيات محلياً بدون طلب السيرفر
            AddUserCommand = new RelayCommand(_ =>
            {
                // var vm = new CreateUserViewModel();
                // var win = new CreateUserView { Owner = Application.Current.MainWindow };
                // vm.CloseWithSuccess = () => win.DialogResult = true;
                // vm.CloseCancel = () => win.DialogResult = false;
                // win.DataContext = vm;
                //
                // if (win.ShowDialog() == true && vm.CreatedUser != null)
                // {
                //     _allUsers.Insert(0, vm.CreatedUser);      // إدراج المستخدم الجديد في أول القائمة محلياً
                //     UpdateStatistics();                       // إعادة حساب عدادات البطاقات الأربع
                //     ApplyFilter();                            // تحديث الجدول الظاهر في الشاشة فوراً
                // }
            });

            // 2. أمر تعديل بيانات المستخدم واستبدال الصف محلياً بدون طلب السيرفر
            EditUserCommand = new RelayCommand(p =>
            {
                if (p is UserManagementModel row)
                {
                    // var editVm = new EditUserViewModel();
                    // editVm.LoadUserData(row);
                    //
                    // var editWin = new EditUserView { Owner = Application.Current.MainWindow };
                    // editVm.CloseWithSuccess = () => editWin.DialogResult = true;
                    // editVm.CloseCancel = () => editWin.DialogResult = false;
                    // editWin.DataContext = editVm;
                    //
                    // if (editWin.ShowDialog() == true && editVm.UpdatedUser != null)
                    // {
                    //     int index = _allUsers.FindIndex(u => u.UserId == editVm.UpdatedUser.UserId);
                    //     if (index >= 0) _allUsers[index] = editVm.UpdatedUser; // استبدال الصف القديم بالمحدث
                    //     UpdateStatistics();                   // إعادة حساب عدادات البطاقات الأربع
                    //     ApplyFilter();                        // تحديث الجدول الظاهر في الشاشة فوراً
                    // }
                }
            });

            // 3. أمر فتح نافذة إعادة تعيين كلمة المرور للمستخدم المحدد
            ResetPasswordCommand = new RelayCommand(p =>
            {
                if (p is UserManagementModel row)
                {
                     var resetVm = new ResetPasswordViewModel(row.UserId, row.FullName);
                     var resetWin = new ResetPasswordView { Owner = Application.Current.MainWindow, DataContext = resetVm };
                     resetWin.ShowDialog();
                }
            });

            // تحميل جميع المستخدمين تلقائياً بمجرد فتح الشاشة
            _ = LoadUsersAsync();
        }

        // =====================================================================
        // 4. دوال الجلب والإحصائيات والفلترة المحلية
        // =====================================================================

        /// <summary>
        /// جلب جميع المستخدمين من FastAPI وتحديث الإحصائيات والجدول
        /// </summary>
        public async Task LoadUsersAsync()
        {
            IsLoading = true;
            try
            {
                var (ok, data, error) = await _userService.GetAllUsersAsync();
                if (ok && data != null)
                {
                    _allUsers = data;
                    UpdateStatistics();                          // تحديث أرقام بطاقات الإحصائيات
                    ApplyFilter();                               // عرض البيانات حسب الفلاتر الحالية
                }
                else
                {
                    MessageBox.Show($"تعذر تحميل بيانات المستخدمين:\n{error}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// حساب وتحديث عدادات بطاقات الإحصائيات الأربع
        /// </summary>
        private void UpdateStatistics()
        {
            TotalUsersCount = _allUsers.Count;
            ActiveUsersCount = _allUsers.Count(u => string.Equals(u.UserStatus, "Active", StringComparison.OrdinalIgnoreCase));
            PlatformTeamCount = _allUsers.Count(u => !u.FacilityId.HasValue || u.FacilityId.Value == 1);
            FacilityManagersCount = _allUsers.Count(u => u.FacilityId.HasValue && u.FacilityId.Value != 1);
        }

        /// <summary>
        /// تصفية المستخدمين محلياً حسب البحث والنطاق والحالة
        /// </summary>
        private void ApplyFilter()
        {
            UsersList.Clear();

            var filtered = _allUsers.Where(u =>
                // الشرط الأول: البحث بالاسم الكامل أو اسم الدخول أو الهاتف
                (string.IsNullOrWhiteSpace(SearchText) ||
                 (u.FullName?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false) ||
                 (u.UserName?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false) ||
                 (u.UserPhone?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false)) &&

                // الشرط الثاني: فلتر النطاق (الكل / فريق المنصة / المنشآت)
                (string.IsNullOrEmpty(SelectedScopeFilter) || SelectedScopeFilter == "الكل" ||
                 (SelectedScopeFilter == "فريق المنصة" && (!u.FacilityId.HasValue || u.FacilityId.Value == 1)) ||
                 (SelectedScopeFilter == "مدراء ومستخدمو المنشآت" && u.FacilityId.HasValue && u.FacilityId.Value != 1)) &&

                // الشرط الثالث: فلتر الحالة (الكل / Active / Inactive)
                (string.IsNullOrEmpty(SelectedStatusFilter) || SelectedStatusFilter == "الكل" ||
                 string.Equals(u.UserStatus, SelectedStatusFilter, StringComparison.OrdinalIgnoreCase)));

            foreach (var item in filtered)
            {
                UsersList.Add(item);
            }
        }
    }
}