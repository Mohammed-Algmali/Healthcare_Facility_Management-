
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;


namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.HumanResources.EmployeeShift
{
    /// <summary>
    /// نموذج العرض الخاص بواجهة إدارة إسنادات مناوبات الموظفين.
    ///
    /// المسؤوليات:
    /// 1. جلب إسنادات المناوبات من الباك إند.
    /// 2. حساب بطاقات الإحصائيات.
    /// 3. البحث والفلترة محلياً.
    /// 4. فتح نافذة إسناد مناوبة جديدة.
    /// 5. تحديث قائمة الإسنادات محلياً بعد نجاح الإنشاء.
    /// 6. فتح نافذة تعديل الإسناد.
    /// 7. عرض تفاصيل الإسناد.
    /// 8. إنهاء الإسناد النشط.
    /// 9. التحكم في ظهور وتنفيذ الأوامر وفق صلاحيات المستخدم.
    /// </summary>
    public class DailyShiftsTabViewModel : ViewModelBase
    {
        // =====================================================================
        // 1. خدمة إسناد المناوبات
        // =====================================================================

        private readonly EmployeeShiftService _employeeShiftService;


        // =====================================================================
        // 2. القوائم المرتبطة بالواجهة
        // =====================================================================

        // الاحتفاظ بجميع الإسنادات المحملة لاستخدامها في البحث والفلترة
        private List<EmployeeShiftResponseModel> _allAssignments = new();

        // القائمة التي يعرضها DataGrid بعد تطبيق الفلاتر
        public ObservableCollection<EmployeeShiftResponseModel> AssignmentsList { get; }
            = new();

        // قائمة أسماء الورديات المستخدمة في فلتر الوردية
        public ObservableCollection<string> ShiftFilters { get; }
            = new() { "الكل" };

        // حالات الإسناد المتاحة في الفلتر
        public ObservableCollection<string> StatusFilters { get; }
            = new() { "الكل", "نشطة", "ملغاة" };

        // فترات السريان المتاحة في الفلتر
        public ObservableCollection<string> PeriodFilters { get; }
            = new() { "الكل", "سارية حالياً", "مستمرة", "منتهية", "قادمة" };


        // =====================================================================
        // 3. صلاحيات المستخدم
        // =====================================================================

        // صلاحية دخول صفحة إدارة إسنادات المناوبات
        public bool CanAccessPage =>
            UserSession.HasPermission(PermissionCodes.EmployeeShifts.Page);

        // صلاحية عرض قائمة إسنادات المناوبات
        public bool CanViewAssignments =>
            UserSession.HasPermission(PermissionCodes.EmployeeShifts.ViewAssignments);

        // صلاحية إسناد وردية جديدة
        public bool CanAssignEmployeeShift =>
            UserSession.HasPermission(PermissionCodes.EmployeeShifts.Assign);

        // صلاحية تعديل إسناد المناوبة
        public bool CanUpdateEmployeeShift =>
            UserSession.HasPermission(PermissionCodes.EmployeeShifts.Update);

        // الاسم الذي تستخدمه الواجهة لإظهار زر الإضافة
        public bool CanCreateAssignment => CanAssignEmployeeShift;

        // الاسم الذي تستخدمه الواجهة لإظهار زر التعديل
        public bool CanUpdateAssignment => CanUpdateEmployeeShift;

        // صلاحية عرض التفاصيل تعتمد على صلاحية عرض الإسنادات
        public bool CanViewAssignmentDetails => CanViewAssignments;

        // صلاحية إنهاء الإسناد تتطلب صلاحية التعديل وصلاحية حقل الحالة
        public bool CanEndAssignment =>
            CanUpdateEmployeeShift &&
            UserSession.HasPermission(PermissionCodes.EmployeeShifts.UpdateStatus);


        // =====================================================================
        // 4. البحث والفلترة
        // =====================================================================

        private string _searchText = string.Empty;

        /// <summary>
        /// البحث باسم الموظف أو تخصصه.
        /// </summary>
        public string SearchText
        {
            get => _searchText;

            set
            {
                if (_searchText == value)
                    return;

                _searchText = value ?? string.Empty;

                OnPropertyChanged();

                ApplyFilter();
            }
        }


        private string _selectedShiftFilter = "الكل";

        /// <summary>
        /// الوردية المختارة في فلتر الورديات.
        /// </summary>
        public string SelectedShiftFilter
        {
            get => _selectedShiftFilter;

            set
            {
                if (_selectedShiftFilter == value)
                    return;

                _selectedShiftFilter = value ?? "الكل";

                OnPropertyChanged();

                ApplyFilter();
            }
        }


        private string _selectedStatusFilter = "الكل";

        /// <summary>
        /// حالة الإسناد المختارة في الفلتر.
        /// </summary>
        public string SelectedStatusFilter
        {
            get => _selectedStatusFilter;

            set
            {
                if (_selectedStatusFilter == value)
                    return;

                _selectedStatusFilter = value ?? "الكل";

                OnPropertyChanged();

                ApplyFilter();
            }
        }


        private string _selectedPeriodFilter = "الكل";

        /// <summary>
        /// فترة السريان المختارة في الفلتر.
        /// </summary>
        public string SelectedPeriodFilter
        {
            get => _selectedPeriodFilter;

            set
            {
                if (_selectedPeriodFilter == value)
                    return;

                _selectedPeriodFilter = value ?? "الكل";

                OnPropertyChanged();

                ApplyFilter();
            }
        }


        // =====================================================================
        // 5. بطاقات الإحصائيات
        // =====================================================================

        private int _totalAssignmentsCount;

        /// <summary>
        /// إجمالي عدد الإسنادات المحملة.
        /// </summary>
        public int TotalAssignmentsCount
        {
            get => _totalAssignmentsCount;

            private set
            {
                if (_totalAssignmentsCount == value)
                    return;

                _totalAssignmentsCount = value;

                OnPropertyChanged();
            }
        }


        private int _activeAssignmentsCount;

        /// <summary>
        /// عدد الإسنادات التي حالتها Active.
        /// </summary>
        public int ActiveAssignmentsCount
        {
            get => _activeAssignmentsCount;

            private set
            {
                if (_activeAssignmentsCount == value)
                    return;

                _activeAssignmentsCount = value;

                OnPropertyChanged();
            }
        }


        private int _ongoingAssignmentsCount;

        /// <summary>
        /// عدد الإسنادات النشطة التي لا تملك تاريخ انتهاء.
        /// </summary>
        public int OngoingAssignmentsCount
        {
            get => _ongoingAssignmentsCount;

            private set
            {
                if (_ongoingAssignmentsCount == value)
                    return;

                _ongoingAssignmentsCount = value;

                OnPropertyChanged();
            }
        }


        private int _inactiveOrEndedAssignmentsCount;

        /// <summary>
        /// عدد الإسنادات الملغاة أو التي انتهت فترة سريانها.
        /// </summary>
        public int InactiveOrEndedAssignmentsCount
        {
            get => _inactiveOrEndedAssignmentsCount;

            private set
            {
                if (_inactiveOrEndedAssignmentsCount == value)
                    return;

                _inactiveOrEndedAssignmentsCount = value;

                OnPropertyChanged();
            }
        }


        // =====================================================================
        // 6. ملخص النتائج ومؤشر التحميل
        // =====================================================================

        private string _paginationSummary =
            "إجمالي النتائج المعروضة: 0 من أصل 0 إسناد";

        /// <summary>
        /// ملخص عدد النتائج بعد تطبيق الفلاتر.
        /// </summary>
        public string PaginationSummary
        {
            get => _paginationSummary;

            private set
            {
                if (_paginationSummary == value)
                    return;

                _paginationSummary = value;

                OnPropertyChanged();
            }
        }


        private bool _isLoading;

        /// <summary>
        /// يحدد ما إذا كانت البيانات قيد التحميل.
        /// </summary>
        public bool IsLoading
        {
            get => _isLoading;

            private set
            {
                if (_isLoading == value)
                    return;

                _isLoading = value;

                OnPropertyChanged();
            }
        }


        // =====================================================================
        // 7. الأوامر المرتبطة بالواجهة
        // =====================================================================

        // فتح نافذة إضافة إسناد مناوبة
        public RelayCommand OpenAssignShiftCommand { get; }

        // فتح نافذة تعديل الإسناد
        public RelayCommand EditShiftCommand { get; }

        // عرض تفاصيل الإسناد
        public RelayCommand ViewAssignmentCommand { get; }

        // إنهاء أو إلغاء الإسناد
        public RelayCommand EndAssignmentCommand { get; }


        // =====================================================================
        // 8. المُنشئ
        // =====================================================================

        public DailyShiftsTabViewModel()
        {
            // تهيئة خدمة إسناد المناوبات
            _employeeShiftService = new EmployeeShiftService();


            // -------------------------------------------------------------
            // أمر إضافة إسناد مناوبة
            // -------------------------------------------------------------

            OpenAssignShiftCommand = new RelayCommand(
                execute: _ => ExecuteOpenAssignShift(),
                canExecute: _ => CanAssignEmployeeShift
            );


            // -------------------------------------------------------------
            // أمر تعديل الإسناد
            // -------------------------------------------------------------

            EditShiftCommand = new RelayCommand(
                async parameter => await ExecuteEditEmployeeShiftAsync(parameter),
                parameter =>
                    CanUpdateAssignment &&
                    parameter is EmployeeShiftResponseModel
            );


            // -------------------------------------------------------------
            // أمر عرض التفاصيل
            // -------------------------------------------------------------

            ViewAssignmentCommand = new RelayCommand(
                parameter => ExecuteViewAssignment(parameter),
                parameter =>
                    CanViewAssignmentDetails &&
                    parameter is EmployeeShiftResponseModel
            );


            // -------------------------------------------------------------
            // أمر إنهاء الإسناد
            // -------------------------------------------------------------

            EndAssignmentCommand = new RelayCommand(
                async parameter => await ExecuteEndAssignmentAsync(parameter),
                parameter =>
                    CanEndAssignment &&
                    parameter is EmployeeShiftResponseModel row &&
                    IsActiveAssignment(row)
            );


            // -------------------------------------------------------------
            // التحقق من صلاحية الصفحة
            // -------------------------------------------------------------

            if (!CanAccessPage)
            {
                ToastNotificationWindow.ShowToast(
                    "ليس لديك صلاحية الدخول إلى واجهة إدارة مناوبات الموظفين.",
                    isError: true
                );

                return;
            }


            // -------------------------------------------------------------
            // تحميل البيانات إذا كانت صلاحية العرض متاحة
            // -------------------------------------------------------------

            if (CanViewAssignments)
            {
                _ = LoadAssignmentsAsync();
            }
        }


        // =====================================================================
        // 9. جلب إسنادات المناوبات
        // =====================================================================

        /// <summary>
        /// جلب جميع إسنادات المناوبات التابعة للمنشأة الحالية.
        /// </summary>
        public async Task LoadAssignmentsAsync()
        {
            // التحقق من صلاحية العرض
            if (!CanViewAssignments)
            {
                ToastNotificationWindow.ShowToast(
                    "ليس لديك صلاحية عرض إسنادات المناوبات.",
                    isError: true
                );

                return;
            }

            // منع تنفيذ تحميل متكرر في الوقت نفسه
            if (IsLoading)
                return;

            IsLoading = true;

            try
            {
                // طلب البيانات من خدمة إسناد المناوبات
                var (success, data, errorMessage) =
                    await _employeeShiftService.GetFacilityAssignmentsAsync();

                // التحقق من نتيجة طلب الخادم
                if (!success || data == null)
                {
                    ToastNotificationWindow.ShowToast(
                        string.IsNullOrWhiteSpace(errorMessage)
                            ? "تعذر تحميل إسنادات المناوبات."
                            : errorMessage,
                        isError: true
                    );

                    return;
                }

                // الاحتفاظ بجميع الإسنادات
                _allAssignments = data;

                // تحديث بطاقات الإحصائيات
                UpdateStatistics();

                // تحديث قائمة أسماء الورديات
                UpdateShiftFilters();

                // إعادة تطبيق البحث والفلاتر
                ApplyFilter();
            }
            catch (Exception ex)
            {
                ToastNotificationWindow.ShowToast(
                    $"حدث خطأ أثناء تحميل إسنادات المناوبات: {ex.Message}",
                    isError: true
                );
            }
            finally
            {
                IsLoading = false;
            }
        }


        // =====================================================================
        // 10. تحديث بطاقات الإحصائيات
        // =====================================================================

        /// <summary>
        /// حساب أعداد الإسنادات وتحديث البطاقات الأربع.
        /// </summary>
        private void UpdateStatistics()
        {
            // إجمالي الإسنادات
            TotalAssignmentsCount = _allAssignments.Count;

            // الإسنادات النشطة حسب حالة قاعدة البيانات
            ActiveAssignmentsCount = _allAssignments.Count(
                assignment => IsActiveAssignment(assignment)
            );

            // الإسنادات النشطة التي لا تملك تاريخ انتهاء
            OngoingAssignmentsCount = _allAssignments.Count(
                assignment =>
                    IsActiveAssignment(assignment) &&
                    string.IsNullOrWhiteSpace(assignment.EffectiveTo)
            );

            // الإسنادات الملغاة أو التي انتهت فترة سريانها
            InactiveOrEndedAssignmentsCount = _allAssignments.Count(
                assignment =>
                    IsCancelledAssignment(assignment) ||
                    IsExpiredAssignment(assignment)
            );
        }


        // =====================================================================
        // 11. تحديث قائمة فلتر الورديات
        // =====================================================================

        /// <summary>
        /// بناء قائمة الورديات اعتماداً على الإسنادات المحملة.
        /// </summary>
        private void UpdateShiftFilters()
        {
            // الاحتفاظ بالاختيار السابق إذا كان ما زال متاحاً
            string previousSelection = SelectedShiftFilter;

            ShiftFilters.Clear();

            ShiftFilters.Add("الكل");

            // استخراج أسماء الورديات دون تكرار
            var shiftNames = _allAssignments
                .Select(assignment => assignment.ShiftName)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(name => name);

            foreach (var shiftName in shiftNames)
            {
                ShiftFilters.Add(shiftName!);
            }

            // الاحتفاظ بالفلتر السابق إذا ظل موجوداً
            if (ShiftFilters.Any(
                name => string.Equals(
                    name,
                    previousSelection,
                    StringComparison.OrdinalIgnoreCase
                )))
            {
                _selectedShiftFilter = previousSelection;
            }
            else
            {
                _selectedShiftFilter = "الكل";
            }

            OnPropertyChanged(nameof(SelectedShiftFilter));
        }


        // =====================================================================
        // 12. البحث والفلترة المحلية
        // =====================================================================

        /// <summary>
        /// تطبيق البحث والفلاتر على الإسنادات المحملة.
        /// </summary>
        private void ApplyFilter()
        {
            // تنظيف نتائج الجدول الحالية
            AssignmentsList.Clear();

            string search = SearchText?.Trim() ?? string.Empty;

            // تنفيذ البحث والفلترة محلياً
            var filteredAssignments = _allAssignments.Where(assignment =>
            {
                // البحث باسم الموظف أو التخصص
                bool matchesSearch =
                    string.IsNullOrWhiteSpace(search) ||
                    ContainsText(assignment.EmployeeName, search) ||
                    ContainsText(assignment.Specialization, search);


                // فلتر الوردية
                bool matchesShift =
                    string.IsNullOrWhiteSpace(SelectedShiftFilter) ||
                    SelectedShiftFilter == "الكل" ||
                    string.Equals(
                        assignment.ShiftName,
                        SelectedShiftFilter,
                        StringComparison.OrdinalIgnoreCase
                    );


                // فلتر حالة الإسناد
                bool matchesStatus = SelectedStatusFilter switch
                {
                    "نشطة" => IsActiveAssignment(assignment),

                    "ملغاة" => IsCancelledAssignment(assignment),

                    _ => true
                };


                // فلتر فترة السريان
                bool matchesPeriod = SelectedPeriodFilter switch
                {
                    "سارية حالياً" => IsCurrentlyEffective(assignment),

                    "مستمرة" =>
                        IsActiveAssignment(assignment) &&
                        string.IsNullOrWhiteSpace(assignment.EffectiveTo),

                    "منتهية" => IsExpiredAssignment(assignment),

                    "قادمة" => IsUpcomingAssignment(assignment),

                    _ => true
                };


                return matchesSearch &&
                       matchesShift &&
                       matchesStatus &&
                       matchesPeriod;
            });

            // إضافة النتائج المطابقة إلى الجدول
            foreach (var assignment in filteredAssignments)
            {
                AssignmentsList.Add(assignment);
            }

            // تحديث ملخص النتائج
            PaginationSummary =
                $"إجمالي النتائج المعروضة: {AssignmentsList.Count} من أصل {_allAssignments.Count} إسناد";
        }


        // =====================================================================
        // 13. دوال مساعدة للبحث والحالات والتواريخ
        // =====================================================================

        /// <summary>
        /// البحث داخل النصوص مع تجاهل حالة الأحرف.
        /// </summary>
        private static bool ContainsText(string? source, string search)
        {
            return !string.IsNullOrWhiteSpace(source) &&
                   source.Contains(
                       search,
                       StringComparison.OrdinalIgnoreCase
                   );
        }


        /// <summary>
        /// التحقق من أن الإسناد نشط.
        /// </summary>
        private static bool IsActiveAssignment(
            EmployeeShiftResponseModel assignment)
        {
            return string.Equals(
                assignment.Status,
                "Active",
                StringComparison.OrdinalIgnoreCase
            );
        }


        /// <summary>
        /// التحقق من أن الإسناد ملغى.
        /// </summary>
        private static bool IsCancelledAssignment(
            EmployeeShiftResponseModel assignment)
        {
            return string.Equals(
                assignment.Status,
                "Cancelled",
                StringComparison.OrdinalIgnoreCase
            );
        }


        /// <summary>
        /// التحقق من انتهاء فترة السريان حسب تاريخ النهاية.
        /// </summary>
        private static bool IsExpiredAssignment(
            EmployeeShiftResponseModel assignment)
        {
            if (!TryParseDate(assignment.EffectiveTo, out DateTime endDate))
                return false;

            return endDate.Date < DateTime.Today;
        }


        /// <summary>
        /// التحقق من أن فترة الإسناد سارية في تاريخ اليوم.
        /// </summary>
        private static bool IsCurrentlyEffective(
            EmployeeShiftResponseModel assignment)
        {
            if (!IsActiveAssignment(assignment))
                return false;

            if (!TryParseDate(assignment.EffectiveFrom, out DateTime startDate))
                return false;

            if (startDate.Date > DateTime.Today)
                return false;

            if (TryParseDate(assignment.EffectiveTo, out DateTime endDate))
            {
                return endDate.Date >= DateTime.Today;
            }

            return string.IsNullOrWhiteSpace(assignment.EffectiveTo);
        }


        /// <summary>
        /// التحقق من أن الإسناد يبدأ في تاريخ مستقبلي.
        /// </summary>
        private static bool IsUpcomingAssignment(
            EmployeeShiftResponseModel assignment)
        {
            if (!IsActiveAssignment(assignment))
                return false;

            return TryParseDate(
                assignment.EffectiveFrom,
                out DateTime startDate
            ) && startDate.Date > DateTime.Today;
        }


        /// <summary>
        /// تحويل التاريخ النصي القادم من API إلى DateTime.
        /// </summary>
        private static bool TryParseDate(
            string? value,
            out DateTime parsedDate)
        {
            if (DateTime.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out parsedDate))
            {
                return true;
            }

            return DateTime.TryParse(
                value,
                CultureInfo.CurrentCulture,
                DateTimeStyles.None,
                out parsedDate
            );
        }


        // =====================================================================
        // 14. فتح نافذة إسناد مناوبة جديدة
        // =====================================================================

        /// <summary>
        /// فتح نافذة إنشاء إسناد مناوبة جديد.
        ///
        /// يتم إنشاء ViewModel وربطه بالنافذة هنا،
        /// ثم استقبال سجل الإسناد الجديد بعد نجاح العملية.
        /// </summary>
        private void ExecuteOpenAssignShift()
        {
            // إعادة فحص الصلاحية قبل فتح النافذة
            if (!CanAssignEmployeeShift)
            {
                ToastNotificationWindow.ShowToast(
                    "ليس لديك صلاحية إسناد وردية إلى موظف.",
                    isError: true
                );

                return;
            }

            try
            {
                // -------------------------------------------------------------
                // إنشاء ViewModel الخاص بنافذة الإسناد
                // -------------------------------------------------------------

                var assignViewModel = new EmployeeCreateViewModel();


                // -------------------------------------------------------------
                // إنشاء النافذة وربط ViewModel بها
                // -------------------------------------------------------------

                var assignWindow = new CreateEmployeeShiftView
                {
                    DataContext = assignViewModel,

                    WindowStartupLocation =
                        WindowStartupLocation.CenterOwner
                };


                // -------------------------------------------------------------
                // تحديد النافذة الرئيسية كمالك
                // -------------------------------------------------------------

                if (Application.Current?.MainWindow != null)
                {
                    assignWindow.Owner = Application.Current.MainWindow;
                }


                // -------------------------------------------------------------
                // ربط إغلاق النافذة بعد نجاح الإسناد
                // -------------------------------------------------------------

                assignViewModel.CloseWithSuccess = () =>
                {
                    assignWindow.DialogResult = true;

                    assignWindow.Close();
                };


                // -------------------------------------------------------------
                // فتح النافذة وانتظار نتيجة العملية
                // -------------------------------------------------------------

                bool? dialogResult = assignWindow.ShowDialog();


                // -------------------------------------------------------------
                // استقبال السجل الجديد وتحديث القائمة محلياً
                // -------------------------------------------------------------

                if (dialogResult == true &&
                    assignViewModel.CreatedAssignment != null)
                {
                    AddAssignmentLocally(
                        assignViewModel.CreatedAssignment
                    );
                }
            }
            catch (Exception ex)
            {
                ToastNotificationWindow.ShowToast(
                    $"تعذر فتح نافذة إسناد المناوبة: {ex.Message}",
                    isError: true
                );
            }
        }


        // =====================================================================
        // 15. إضافة إسناد جديد إلى القائمة محلياً
        // =====================================================================

        /// <summary>
        /// إضافة سجل الإسناد الجديد إلى القائمة المحلية.
        /// تحديث الإحصائيات والفلاتر دون إعادة تحميل البيانات من الخادم.
        /// </summary>
        private void AddAssignmentLocally(
            EmployeeShiftResponseModel assignment)
        {
            // التحقق من وجود سجل صالح
            if (assignment == null ||
                assignment.EmployeeShiftId <= 0)
            {
                ToastNotificationWindow.ShowToast(
                    "تم تنفيذ الإسناد، لكن بيانات السجل المستلم غير مكتملة.",
                    isError: true
                );

                return;
            }


            // -------------------------------------------------------------
            // منع تكرار السجل إذا كان موجوداً مسبقاً
            // -------------------------------------------------------------

            int existingIndex = _allAssignments.FindIndex(
                item => item.EmployeeShiftId == assignment.EmployeeShiftId
            );

            if (existingIndex >= 0)
            {
                // تحديث السجل الموجود
                _allAssignments[existingIndex] = assignment;
            }
            else
            {
                // إضافة السجل الجديد في بداية القائمة
                _allAssignments.Insert(0, assignment);
            }


            // -------------------------------------------------------------
            // تحديث بطاقات الإحصائيات
            // -------------------------------------------------------------

            UpdateStatistics();


            // -------------------------------------------------------------
            // تحديث قائمة فلتر الورديات
            // -------------------------------------------------------------

            UpdateShiftFilters();


            // -------------------------------------------------------------
            // إعادة تطبيق البحث والفلاتر الحالية
            // -------------------------------------------------------------

            ApplyFilter();
        }


        // =====================================================================
        // 16. فتح نافذة تعديل الإسناد
        // =====================================================================

        /// <summary>
        /// فتح نافذة تعديل سجل الإسناد المحدد.
        /// </summary>
        private async Task ExecuteEditEmployeeShiftAsync(object? parameter)
        {
            // التحقق من صلاحية التعديل
            if (!CanUpdateEmployeeShift)
            {
                ToastNotificationWindow.ShowToast(
                    "ليس لديك صلاحية تعديل إسناد المناوبات.",
                    isError: true
                );

                return;
            }

            // استخراج سجل الإسناد المحدد
            EmployeeShiftResponseModel? shiftData = null;

            if (parameter is EmployeeShiftResponseModel row)
            {
                shiftData = row;
            }
            else if (
                parameter != null &&
                int.TryParse(parameter.ToString(), out int employeeShiftId)
            )
            {
                shiftData = _allAssignments.FirstOrDefault(
                    item => item.EmployeeShiftId == employeeShiftId
                );
            }

            // التأكد من وجود سجل صالح
            if (shiftData == null)
            {
                ToastNotificationWindow.ShowToast(
                    "يرجى تحديد إسناد المناوبة المطلوب تعديله.",
                    isError: true
                );

                return;
            }

            try
            {
                // إنشاء ViewModel التعديل وتمرير بيانات السجل إليه
                var editViewModel = new EditEmployeeShiftViewModel(shiftData);

                // إنشاء نافذة التعديل
                var editWindow = new EditEmployeeShiftView
                {
                    DataContext = editViewModel,

                    WindowStartupLocation =
                        WindowStartupLocation.CenterOwner
                };

                // تحديد النافذة الرئيسية كمالك
                if (Application.Current?.MainWindow != null)
                {
                    editWindow.Owner = Application.Current.MainWindow;
                }

                // فتح النافذة
                if (editWindow.ShowDialog() == true)
                {
                    // إعادة تحميل البيانات بعد نجاح التعديل
                    if (CanViewAssignments)
                    {
                        await LoadAssignmentsAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                ToastNotificationWindow.ShowToast(
                    $"تعذر فتح نافذة تعديل الإسناد: {ex.Message}",
                    isError: true
                );
            }
        }


        // =====================================================================
        // 17. عرض تفاصيل الإسناد
        // =====================================================================

        /// <summary>
        /// عرض تفاصيل الإسناد المحدد للقراءة فقط.
        /// </summary>
        private void ExecuteViewAssignment(object? parameter)
        {
            // إعادة فحص صلاحية العرض
            if (!CanViewAssignmentDetails)
            {
                ToastNotificationWindow.ShowToast(
                    "ليس لديك صلاحية عرض تفاصيل الإسناد.",
                    isError: true
                );

                return;
            }

            // التأكد من أن المعامل سجل إسناد صحيح
            if (parameter is not EmployeeShiftResponseModel assignment)
            {
                ToastNotificationWindow.ShowToast(
                    "تعذر تحديد سجل الإسناد المطلوب عرضه.",
                    isError: true
                );

                return;
            }

            // تحويل حالة الإسناد إلى وصف عربي
            string statusArabic = IsActiveAssignment(assignment)
                ? "نشطة"
                : IsCancelledAssignment(assignment)
                    ? "ملغاة"
                    : assignment.Status;

            // تجهيز تاريخ النهاية
            string effectiveTo =
                string.IsNullOrWhiteSpace(assignment.EffectiveTo)
                    ? "مستمرة دون تاريخ انتهاء"
                    : assignment.EffectiveTo;

            // تجهيز تفاصيل الإسناد
            string details =
                $"رقم الإسناد: {assignment.EmployeeShiftId}{Environment.NewLine}" +
                $"الموظف: {assignment.EmployeeName ?? "غير محدد"}{Environment.NewLine}" +
                $"التخصص: {assignment.Specialization ?? "غير محدد"}{Environment.NewLine}" +
                $"الوردية: {assignment.ShiftName ?? "غير محددة"}{Environment.NewLine}" +
                $"نوع الوردية: {assignment.ShiftType ?? "غير محدد"}{Environment.NewLine}" +
                $"وقت العمل: {assignment.StartTime ?? "--:--"} - {assignment.EndTime ?? "--:--"}{Environment.NewLine}" +
                $"أيام العمل: {assignment.WorkDaysArabic}{Environment.NewLine}" +
                $"بداية السريان: {assignment.EffectiveFrom}{Environment.NewLine}" +
                $"نهاية السريان: {effectiveTo}{Environment.NewLine}" +
                $"حالة الإسناد: {statusArabic}{Environment.NewLine}" +
                $"ملاحظات: {assignment.Notes ?? "لا توجد ملاحظات"}";

            // عرض التفاصيل دون السماح بتعديلها
            MessageBox.Show(
                details,
                "تفاصيل إسناد المناوبة",
                MessageBoxButton.OK,
                MessageBoxImage.Information
            );
        }


        // =====================================================================
        // 18. إنهاء أو إلغاء إسناد المناوبة
        // =====================================================================

        /// <summary>
        /// إنهاء الإسناد النشط بعد تأكيد المستخدم.
        /// يتم تغيير الحالة إلى Cancelled من خلال خدمة EmployeeShiftService.
        /// </summary>
        private async Task ExecuteEndAssignmentAsync(object? parameter)
        {
            // إعادة فحص صلاحيات تعديل الحالة
            if (!CanEndAssignment)
            {
                ToastNotificationWindow.ShowToast(
                    "ليس لديك صلاحية إنهاء إسناد المناوبة.",
                    isError: true
                );

                return;
            }

            // التأكد من أن المعامل سجل إسناد
            if (parameter is not EmployeeShiftResponseModel assignment)
            {
                ToastNotificationWindow.ShowToast(
                    "يرجى تحديد الإسناد المطلوب إنهاؤه.",
                    isError: true
                );

                return;
            }

            // منع إنهاء سجل ملغى مسبقاً
            if (!IsActiveAssignment(assignment))
            {
                ToastNotificationWindow.ShowToast(
                    "لا يمكن إنهاء هذا الإسناد؛ لأنه غير نشط.",
                    isError: true
                );

                return;
            }

            // طلب تأكيد المستخدم قبل الإنهاء
            var confirmation = MessageBox.Show(
                $"هل أنت متأكد من إنهاء إسناد المناوبة للموظف:\n{assignment.EmployeeName}؟",
                "تأكيد إنهاء الإسناد",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning
            );

            // إيقاف العملية إذا اختار المستخدم عدم الإنهاء
            if (confirmation != MessageBoxResult.Yes)
                return;

            try
            {
                // إرسال طلب إنهاء الإسناد؛ الخدمة ترسل Status فقط
                var (success, data, errorMessage) =
                    await _employeeShiftService.CancelEmployeeShiftAsync(
                        assignment.EmployeeShiftId
                    );

                // معالجة فشل العملية
                if (!success || data == null)
                {
                    ToastNotificationWindow.ShowToast(
                        string.IsNullOrWhiteSpace(errorMessage)
                            ? "تعذر إنهاء إسناد المناوبة."
                            : errorMessage,
                        isError: true
                    );

                    return;
                }

                // إظهار إشعار نجاح العملية
                ToastNotificationWindow.ShowToast(
                    "تم إنهاء إسناد المناوبة بنجاح."
                );

                // إعادة تحميل البيانات لتحديث الجدول والإحصائيات والفلاتر
                if (CanViewAssignments)
                {
                    await LoadAssignmentsAsync();
                }
            }
            catch (Exception ex)
            {
                ToastNotificationWindow.ShowToast(
                    $"حدث خطأ أثناء إنهاء الإسناد: {ex.Message}",
                    isError: true
                );
            }
        }
    }
}
