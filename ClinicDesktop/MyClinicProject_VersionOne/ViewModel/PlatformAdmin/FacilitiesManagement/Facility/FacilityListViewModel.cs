
using System;                                                        // استيراد الأنواع الأساسية ومقارنة النصوص
using System.Collections.Generic;                                    // استيراد List لتخزين النسخة الأصلية للمنشآت
using System.Collections.ObjectModel;                                // استيراد ObservableCollection للربط مع الجدول والفلاتر
using System.Linq;                                                   // استيراد دوال LINQ لحساب الإحصائيات والفلترة
using System.Threading;                                              // استيراد CancellationTokenSource للبحث المؤجّل
using System.Threading.Tasks;                                        // استيراد المهام غير المتزامنة
using System.Windows;                                                // استيراد Window و Application و MessageBox

namespace MyClinicProject_VersionOne.ViewModel.PlatformAdmin.FacilitiesManagement.Facility
{
    /// <summary>
    /// نموذج العرض (ViewModel) لشاشة قائمة المنشآت الطبية:
    /// يدير جلب القائمة، بطاقات الإحصائيات الأربع، البحث الذكي، الفلترة بالمحافظة والحالة،
    /// والتحكم الديناميكي بالصلاحيات عبر UserSession و PermissionCodes.
    /// </summary>
    public class FacilityListViewModel : ViewModelBase
    {
        // =========================================================================
        // 1. الثوابت والمتغيرات الداخلية
        // =========================================================================

        private const string AllCitiesOption = "جميع المحافظات";     // خيار عرض جميع المحافظات
        private const string AllStatusesOption = "جميع الحالات";     // خيار عرض جميع الحالات
        private const string ActiveStatusOption = "نشطة";            // خيار فلترة المنشآت النشطة
        private const string InactiveStatusOption = "غير نشطة";      // خيار فلترة المنشآت غير النشطة أو الموقوفة

        private readonly FacilityService _facilityService;           // خدمة الاتصال بنقاط نهاية المنشآت في FastAPI
        private readonly List<FacilityListModel> _allFacilities = new(); // النسخة الأصلية الكاملة للفلترة وحساب البطاقات محلياً
        private CancellationTokenSource? _searchCts;                 // رمز إلغاء طلبات البحث المتلاحقة أثناء الكتابة
        private bool _isUpdatingFilters;                             // علم يمنع تكرار الفلترة أثناء تحديث قائمة المحافظات

        private string _statusMessage = string.Empty;                // رسالة الحالة أو الخطأ
        private bool _isLoading;                                     // مؤشر وجود اتصال جارٍ بالسيرفر
        private string _searchText = string.Empty;                   // نص البحث المدخل من المستخدم
        private FacilityListModel? _selectedFacility;                // المنشأة المحددة حالياً في الجدول

        // متغيرات بطاقات الإحصائيات الأربع
        private int _totalFacilitiesCount;                           // إجمالي المنشآت
        private int _activeFacilitiesCount;                          // عدد المنشآت النشطة
        private int _inactiveFacilitiesCount;                        // عدد المنشآت غير النشطة
        private int _coveredCitiesCount;                             // عدد المحافظات المغطاة

        // متغيرات الفلاتر المختارة
        private string _selectedCityFilter = AllCitiesOption;        // المحافظة المختارة حالياً
        private string _selectedStatusFilter = AllStatusesOption;    // الحالة المختارة حالياً


        // =========================================================================
        // 2. خصائص الصلاحيات الديناميكية (مربوطة مباشرة بالواجهة و CanExecute)
        // =========================================================================

        /// <summary>صلاحية عرض قائمة المنشآت (facilities.view_list).</summary>
        public bool CanViewList => UserSession.HasPermission(PermissionCodes.Facilities.ViewList);

        /// <summary>صلاحية البحث والفلترة في قائمة المنشآت (facilities.search).</summary>
        public bool CanSearch => UserSession.HasPermission(PermissionCodes.Facilities.Search);

        /// <summary>صلاحية إضافة منشأة جديدة (facilities.create).</summary>
        public bool CanCreateFacility => UserSession.HasPermission(PermissionCodes.Facilities.Create);

        /// <summary>صلاحية عرض تفاصيل المنشأة (facilities.view_details).</summary>
        public bool CanViewFacilityDetails => UserSession.HasPermission(PermissionCodes.Facilities.ViewDetails);

        /// <summary>صلاحية تعديل بيانات المنشأة (facilities.update).</summary>
        public bool CanUpdateFacility => UserSession.HasPermission(PermissionCodes.Facilities.Update);


        // =========================================================================
        // 3. المجموعات المرتبطة بالجدول وقوائم الفلترة
        // =========================================================================

        /// <summary>قائمة المنشآت المعروضة في DataGrid بعد تطبيق الفلاتر.</summary>
        public ObservableCollection<FacilityListModel> Facilities { get; } = new();

        /// <summary>قائمة المحافظات المتاحة للفلترة (تُستخرج ديناميكياً من المنشآت المحمّلة).</summary>
        public ObservableCollection<string> CityFilters { get; } = new() { AllCitiesOption };

        /// <summary>قائمة حالات المنشأة المتاحة للفلترة.</summary>
        public ObservableCollection<string> StatusFilters { get; } = new()
        {
            AllStatusesOption,
            ActiveStatusOption,
            InactiveStatusOption
        };


        // =========================================================================
        // 4. خصائص بطاقات الإحصائيات الأربع
        // =========================================================================

        /// <summary>إجمالي المنشآت.</summary>
        public int TotalFacilitiesCount
        {
            get => _totalFacilitiesCount;
            private set { _totalFacilitiesCount = value; OnPropertyChanged(); }
        }

        /// <summary>عدد المنشآت النشطة (Active).</summary>
        public int ActiveFacilitiesCount
        {
            get => _activeFacilitiesCount;
            private set { _activeFacilitiesCount = value; OnPropertyChanged(); }
        }

        /// <summary>عدد المنشآت غير النشطة أو الموقوفة.</summary>
        public int InactiveFacilitiesCount
        {
            get => _inactiveFacilitiesCount;
            private set { _inactiveFacilitiesCount = value; OnPropertyChanged(); }
        }

        /// <summary>عدد المحافظات الفريدة المغطاة.</summary>
        public int CoveredCitiesCount
        {
            get => _coveredCitiesCount;
            private set { _coveredCitiesCount = value; OnPropertyChanged(); }
        }


        // =========================================================================
        // 5. خصائص العنصر المحدد والحالة والبحث والفلاتر
        // =========================================================================

        /// <summary>الصف المحدد حالياً في جدول المنشآت.</summary>
        public FacilityListModel? SelectedFacility
        {
            get => _selectedFacility;
            set { _selectedFacility = value; OnPropertyChanged(); }
        }

        /// <summary>رسالة الحالة الحالية.</summary>
        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnPropertyChanged(); }
        }

        /// <summary>مؤشر التحميل؛ يعيد تقييم حالة الأوامر فوراً عند تغيّره.</summary>
        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                if (_isLoading == value) return;
                _isLoading = value;
                OnPropertyChanged();

                RefreshCommand?.RaiseCanExecuteChanged();
                ViewFacilityCommand?.RaiseCanExecuteChanged();
                EditFacilityCommand?.RaiseCanExecuteChanged();
            }
        }

        /// <summary>نص البحث الذكي مع تأخير 350ms والتحقق من صلاحية البحث.</summary>
        public string SearchText
        {
            get => _searchText;
            set
            {
                if (_searchText == value) return;
                _searchText = value ?? string.Empty;
                OnPropertyChanged();

                if (CanSearch)
                {
                    _ = ExecuteSearchAsync(_searchText);
                }
            }
        }

        /// <summary>فلتر المحافظة المختار حالياً.</summary>
        public string SelectedCityFilter
        {
            get => _selectedCityFilter;
            set
            {
                var nextValue = string.IsNullOrWhiteSpace(value) ? AllCitiesOption : value;
                if (_selectedCityFilter == nextValue) return;
                _selectedCityFilter = nextValue;
                OnPropertyChanged();

                if (!_isUpdatingFilters)
                {
                    ApplyFilters();
                }
            }
        }

        /// <summary>فلتر الحالة المختار حالياً.</summary>
        public string SelectedStatusFilter
        {
            get => _selectedStatusFilter;
            set
            {
                var nextValue = string.IsNullOrWhiteSpace(value) ? AllStatusesOption : value;
                if (_selectedStatusFilter == nextValue) return;
                _selectedStatusFilter = nextValue;
                OnPropertyChanged();

                if (!_isUpdatingFilters)
                {
                    ApplyFilters();
                }
            }
        }


        // =========================================================================
        // 6. الأوامر (RelayCommand)
        // =========================================================================

        public RelayCommand RefreshCommand { get; }                  // أمر إعادة تحميل القائمة
        public RelayCommand OpenCreateFacilityCommand { get; }       // أمر فتح نافذة إضافة منشأة
        public RelayCommand ViewFacilityCommand { get; }             // أمر عرض تفاصيل المنشأة
        public RelayCommand EditFacilityCommand { get; }             // أمر فتح نافذة تعديل المنشأة


        // =========================================================================
        // 7. دالة البناء (Constructor)
        // =========================================================================

        public FacilityListViewModel()
        {
            _facilityService = new FacilityService();

            // ربط الأوامر بشروط الصلاحيات عبر canExecute
            RefreshCommand = new RelayCommand(
                executeAsync: async _ => await LoadFacilitiesAsync(),
                canExecute: _ => CanViewList && !IsLoading
            );

            OpenCreateFacilityCommand = new RelayCommand(
                execute: _ => ExecuteOpenCreateFacility(),
                canExecute: _ => CanCreateFacility
            );

            ViewFacilityCommand = new RelayCommand(
                executeAsync: async param => await ExecuteViewFacilityAsync(param),
                canExecute: _ => CanViewFacilityDetails && !IsLoading
            );

            EditFacilityCommand = new RelayCommand(
                executeAsync: async param => await ExecuteEditFacilityAsync(param),
                canExecute: _ => CanUpdateFacility && !IsLoading
            );

            // تحميل القائمة تلقائياً فقط إذا كان المستخدم يمتلك صلاحية العرض
            if (CanViewList)
            {
                _ = LoadFacilitiesAsync();
            }
        }


        // =========================================================================
        // 8. تحميل البيانات وحساب الإحصائيات والفلترة
        // =========================================================================

        /// <summary>جلب جميع المنشآت من الخادم وتحديث الإحصائيات والفلاتر والجدول.</summary>
        public async Task LoadFacilitiesAsync()
        {
            if (!CanViewList)
            {
                StatusMessage = "ليس لديك صلاحية عرض قائمة المنشآت.";
                ToastNotificationWindow.ShowToast(StatusMessage, isError: true);
                return;
            }

            try
            {
                IsLoading = true;
                var (success, data, errorMessage) = await _facilityService.GetAllFacilitiesAsync();

                if (success && data != null)
                {
                    SetFacilitiesSource(data);
                    StatusMessage = string.Empty;
                }
                else
                {
                    StatusMessage = errorMessage;
                    ToastNotificationWindow.ShowToast(errorMessage, isError: true);
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"تعذر تحميل قائمة المنشآت: {ex.Message}";
                ToastNotificationWindow.ShowToast(StatusMessage, isError: true);
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>تحديث المخزن الداخلي وإعادة حساب الإحصائيات وتحديث الفلاتر والجدول.</summary>
        private void SetFacilitiesSource(IEnumerable<FacilityListModel> items)
        {
            _allFacilities.Clear();
            _allFacilities.AddRange(items);

            UpdateStatistics();
            RefreshCityFilters();
            ApplyFilters();
        }

        /// <summary>حساب أرقام البطاقات الأربع من المخزن الداخلي.</summary>
        private void UpdateStatistics()
        {
            TotalFacilitiesCount = _allFacilities.Count;

            ActiveFacilitiesCount = _allFacilities.Count(f =>
                string.Equals(f.FacilityStatus?.Trim(), "Active", StringComparison.OrdinalIgnoreCase));

            InactiveFacilitiesCount = TotalFacilitiesCount - ActiveFacilitiesCount;

            CoveredCitiesCount = _allFacilities
                .Select(f => f.FacilityCity?.Trim())
                .Where(city => !string.IsNullOrWhiteSpace(city))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count();
        }

        /// <summary>تعبئة قائمة المحافظات تلقائياً من المنشآت المحمّلة مع حفظ الاختيار الحالي.</summary>
        private void RefreshCityFilters()
        {
            _isUpdatingFilters = true;
            try
            {
                var previousSelection = SelectedCityFilter;
                var cities = _allFacilities
                    .Select(f => f.FacilityCity?.Trim())
                    .Where(city => !string.IsNullOrWhiteSpace(city))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(city => city)
                    .ToList();

                CityFilters.Clear();
                CityFilters.Add(AllCitiesOption);

                foreach (var city in cities)
                {
                    CityFilters.Add(city!);
                }

                SelectedCityFilter = CityFilters.Contains(previousSelection)
                    ? previousSelection
                    : AllCitiesOption;
            }
            finally
            {
                _isUpdatingFilters = false;
            }
        }

        /// <summary>تطبيق فلتر المحافظة والحالة محلياً على القائمة المعروضة في الجدول.</summary>
        private void ApplyFilters()
        {
            IEnumerable<FacilityListModel> query = _allFacilities;

            if (!string.Equals(SelectedCityFilter, AllCitiesOption, StringComparison.Ordinal))
            {
                query = query.Where(f =>
                    string.Equals(f.FacilityCity?.Trim(), SelectedCityFilter, StringComparison.OrdinalIgnoreCase));
            }

            if (string.Equals(SelectedStatusFilter, ActiveStatusOption, StringComparison.Ordinal))
            {
                query = query.Where(f =>
                    string.Equals(f.FacilityStatus?.Trim(), "Active", StringComparison.OrdinalIgnoreCase));
            }
            else if (string.Equals(SelectedStatusFilter, InactiveStatusOption, StringComparison.Ordinal))
            {
                query = query.Where(f =>
                    !string.Equals(f.FacilityStatus?.Trim(), "Active", StringComparison.OrdinalIgnoreCase));
            }

            Facilities.Clear();
            foreach (var item in query)
            {
                Facilities.Add(item);
            }
        }


        // =========================================================================
        // 9. تنفيذ أوامر الإضافة، العرض، التعديل، والبحث الذكي
        // =========================================================================

        /// <summary>فتح نافذة إضافة منشأة جديدة وتحديث الإحصائيات والجدول محلياً فور النجاح.</summary>
        private void ExecuteOpenCreateFacility()
        {
            if (!CanCreateFacility)
            {
                ToastNotificationWindow.ShowToast("ليس لديك صلاحية إضافة منشأة جديدة.", isError: true);
                return;
            }

            var createVm = new CreateFacilityViewModel();
            var createWindow = new CreateFacilityView
            {
                DataContext = createVm,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = Application.Current.MainWindow
            };

            createVm.CloseWithSuccess = () =>
            {
                createWindow.DialogResult = true;
                createWindow.Close();
            };

            if (createWindow.ShowDialog() == true && createVm.CreatedFacility != null)
            {
                _allFacilities.Insert(0, createVm.CreatedFacility);
                UpdateStatistics();
                RefreshCityFilters();
                ApplyFilters();
            }
        }

        /// <summary>جلب وعرض تفاصيل المنشأة المحددة عند النقر على زر «👁️ عرض».</summary>
        private async Task ExecuteViewFacilityAsync(object? parameter)
        {
            if (!CanViewFacilityDetails)
            {
                ToastNotificationWindow.ShowToast("ليس لديك صلاحية عرض تفاصيل المنشأة.", isError: true);
                return;
            }

            if (parameter == null || !int.TryParse(parameter.ToString(), out int facilityId))
                return;

            try
            {
                IsLoading = true;
                var (success, data, errorMessage) = await _facilityService.GetFacilityByIdAsync(facilityId);

                if (!success || data == null)
                {
                    ToastNotificationWindow.ShowToast($"تعذر جلب تفاصيل المنشأة: {errorMessage}", isError: true);
                    return;
                }

                var detailsSummary =
                    $"اسم المنشأة: {data.FacilityName}\n" +
                    $"الرمز: {data.FacilityCode}\n" +
                    $"النوع: {data.FacilityType}\n" +
                    $"الحالة: {data.FacilityStatus}\n" +
                    $"رقم الترخيص: {data.FacilityLicenseNumber}\n" +
                    $"الموقع: {data.FacilityCountry} - {data.FacilityCity} - {data.FacilityAddress}\n" +
                    $"الهاتف: {data.FacilityPhone}\n" +
                    $"البريد الإلكتروني: {data.FacilityEmail}\n" +
                    $"الموقع الإلكتروني: {data.FacilityWebsiteUrl}";

                MessageBox.Show(
                    detailsSummary,
                    $"تفاصيل المنشأة - {data.FacilityName}",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information
                );
            }
            catch (Exception ex)
            {
                ToastNotificationWindow.ShowToast($"حدث خطأ أثناء عرض تفاصيل المنشأة: {ex.Message}", isError: true);
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>جلب بيانات منشأة محددة وفتح نافذة التعديل بعد التحقق من الصلاحية.</summary>
        private async Task ExecuteEditFacilityAsync(object? parameter)
        {
            if (!CanUpdateFacility)
            {
                ToastNotificationWindow.ShowToast("ليس لديك صلاحية تعديل بيانات المنشأة.", isError: true);
                return;
            }

            if (parameter == null || !int.TryParse(parameter.ToString(), out int facilityId))
                return;

            try
            {
                IsLoading = true;
                var (success, data, errorMessage) = await _facilityService.GetFacilityByIdAsync(facilityId);
                IsLoading = false;

                if (!success || data == null)
                {
                    ToastNotificationWindow.ShowToast($"تعذر جلب بيانات المنشأة: {errorMessage}", isError: true);
                    return;
                }

                var editViewModel = new EditFacilityViewModel(data);
                var editWindow = new EditFacilityView
                {
                    DataContext = editViewModel,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    Owner = Application.Current.MainWindow
                };

                if (editWindow.ShowDialog() == true)
                {
                    await LoadFacilitiesAsync();
                }
            }
            catch (Exception ex)
            {
                IsLoading = false;
                ToastNotificationWindow.ShowToast($"حدث خطأ أثناء فتح التعديل: {ex.Message}", isError: true);
            }
        }

        /// <summary>البحث الذكي (Debounce) بعد 350ms وتحديث الإحصائيات والفلاتر بنتائج البحث.</summary>
        private async Task ExecuteSearchAsync(string query)
        {
            if (!CanSearch) return;

            _searchCts?.Cancel();
            _searchCts = new CancellationTokenSource();
            var token = _searchCts.Token;

            try
            {
                await Task.Delay(350, token);

                if (string.IsNullOrWhiteSpace(query))
                {
                    await LoadFacilitiesAsync();
                    return;
                }

                IsLoading = true;
                var (success, result, error) = await _facilityService.SearchFacilitiesForAdminAsync(
                    search: query,
                    page: 1,
                    pageSize: 20
                );

                if (token.IsCancellationRequested) return;

                if (success && result != null)
                {
                    SetFacilitiesSource(result.Data);
                    StatusMessage = string.Empty;
                }
                else
                {
                    StatusMessage = error;
                }
            }
            catch (TaskCanceledException)
            {
            }
            catch (Exception ex)
            {
                StatusMessage = $"تعذر تنفيذ البحث: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }
    }
}
