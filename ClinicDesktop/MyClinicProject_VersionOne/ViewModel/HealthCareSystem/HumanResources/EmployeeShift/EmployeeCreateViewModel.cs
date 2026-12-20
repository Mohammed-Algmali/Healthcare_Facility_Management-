
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.HumanResources.EmployeeShift
{
    /// <summary>
    /// نموذج العرض المسؤول عن إنشاء إسناد مناوبة جديد لموظف.
    ///
    /// المسؤوليات:
    /// 1. جلب قائمة الموظفين والورديات.
    /// 2. البحث عن الموظفين واختيار عضويتهم داخل المنشأة.
    /// 3. تجهيز بيانات إسناد المناوبة.
    /// 4. إرسال طلب الإسناد إلى الباك إند.
    /// 5. الاحتفاظ بسجل الإسناد الذي أعاده الخادم.
    /// 6. إغلاق النافذة بعد نجاح الإسناد.
    /// </summary>
    public class EmployeeCreateViewModel : ViewModelBase
    {
        // =====================================================================
        // 1. الخدمات المستخدمة
        // =====================================================================

        // خدمة جلب قائمة الموظفين
        private readonly EmployeeService _employeeService =
            new EmployeeService();

        // خدمة جلب الورديات المتاحة
        private readonly ShiftService _shiftService =
            new ShiftService();

        // خدمة إسناد المناوبات إلى الموظفين
        private readonly EmployeeShiftService _employeeShiftService =
            new EmployeeShiftService();


        // القائمة الأصلية للموظفين قبل تطبيق البحث
        private List<EmployeeListModel> _allEmployees =
            new List<EmployeeListModel>();


        // =====================================================================
        // 2. نتيجة عملية الإسناد والإغلاق
        // =====================================================================

        /// <summary>
        /// دالة رد نداء لإغلاق نافذة الإسناد بعد نجاح العملية.
        /// يتم ربطها من الشاشة الأم.
        /// </summary>
        public Action? CloseWithSuccess { get; set; }


        /// <summary>
        /// سجل الإسناد الذي أعاده الخادم بعد نجاح الإنشاء.
        /// تستخدمه الشاشة الأم لتحديث القائمة محلياً.
        /// </summary>
        public EmployeeShiftResponseModel? CreatedAssignment { get; private set; }


        // =====================================================================
        // 3. القوائم المرتبطة بالواجهة
        // =====================================================================

        // الموظفون المطابقون لعبارة البحث
        public ObservableCollection<EmployeeListModel> FilteredEmployees { get; }
            = new ObservableCollection<EmployeeListModel>();

        // قائمة الورديات المتاحة
        public ObservableCollection<ShiftResponseModel> ShiftsList { get; }
            = new ObservableCollection<ShiftResponseModel>();


        // =====================================================================
        // 4. الموظف المحدد
        // =====================================================================

        // رقم عضوية الموظف في المنشأة
        // وهو المرجع المستخدم في إسناد المناوبة
        private int _selectedUserFacilityId;

        public int SelectedUserFacilityId
        {
            get => _selectedUserFacilityId;

            private set
            {
                if (_selectedUserFacilityId == value)
                    return;

                _selectedUserFacilityId = value;

                OnPropertyChanged();
            }
        }


        // حالة ظهور قائمة الموظفين المقترحة
        private bool _isEmployeeDropdownOpen;

        public bool IsEmployeeDropdownOpen
        {
            get => _isEmployeeDropdownOpen;

            set
            {
                if (_isEmployeeDropdownOpen == value)
                    return;

                _isEmployeeDropdownOpen = value;

                OnPropertyChanged();
            }
        }


        // نص البحث عن الموظف
        private string _employeeSearchText = string.Empty;

        public string EmployeeSearchText
        {
            get => _employeeSearchText;

            set
            {
                if (_employeeSearchText == value)
                    return;

                _employeeSearchText = value;

                OnPropertyChanged();

                // عند تغيير نص البحث يلغى اختيار الموظف السابق
                // حتى لا يتم الإسناد لموظف غير المحدد فعلياً
                if (_selectedEmployee != null &&
                    !string.Equals(
                        _selectedEmployee.UserFullName,
                        value,
                        StringComparison.OrdinalIgnoreCase))
                {
                    _selectedEmployee = null;

                    OnPropertyChanged(nameof(SelectedEmployee));

                    SelectedUserFacilityId = 0;
                }

                // تحديث نتائج البحث
                FilterEmployees(value);
            }
        }


        // الموظف الذي اختاره المستخدم من نتائج البحث
        private EmployeeListModel? _selectedEmployee;

        public EmployeeListModel? SelectedEmployee
        {
            get => _selectedEmployee;

            set
            {
                if (_selectedEmployee == value)
                    return;

                _selectedEmployee = value;

                OnPropertyChanged();

                if (value != null)
                {
                    // حفظ رقم عضوية الموظف وليس رقمه الوظيفي
                    SelectedUserFacilityId = value.UserFacilityId;

                    // إظهار اسم الموظف في مربع البحث
                    _employeeSearchText = value.UserFullName;

                    OnPropertyChanged(nameof(EmployeeSearchText));

                    // إغلاق قائمة النتائج بعد الاختيار
                    IsEmployeeDropdownOpen = false;
                }
                else
                {
                    SelectedUserFacilityId = 0;
                }
            }
        }


        // =====================================================================
        // 5. الوردية المحددة
        // =====================================================================

        private int _selectedShiftId;

        public int SelectedShiftId
        {
            get => _selectedShiftId;

            set
            {
                if (_selectedShiftId == value)
                    return;

                _selectedShiftId = value;

                OnPropertyChanged();
            }
        }


        // =====================================================================
        // 6. فترة سريان إسناد المناوبة
        // =====================================================================

        // تاريخ بداية سريان الإسناد
        private DateTime _effectiveFrom = DateTime.Today;

        public DateTime EffectiveFrom
        {
            get => _effectiveFrom;

            set
            {
                if (_effectiveFrom == value)
                    return;

                _effectiveFrom = value;

                OnPropertyChanged();
            }
        }


        // تاريخ نهاية سريان الإسناد، ويمكن تركه فارغاً
        private DateTime? _effectiveTo = DateTime.Today.AddMonths(1);

        public DateTime? EffectiveTo
        {
            get => _effectiveTo;

            set
            {
                if (_effectiveTo == value)
                    return;

                _effectiveTo = value;

                OnPropertyChanged();
            }
        }


        // =====================================================================
        // 7. الملاحظات
        // =====================================================================

        private string? _notes;

        public string? Notes
        {
            get => _notes;

            set
            {
                if (_notes == value)
                    return;

                _notes = value;

                OnPropertyChanged();
            }
        }


        // =====================================================================
        // 8. أيام العمل الأسبوعية
        // =====================================================================

        private bool _isSat;

        public bool IsSat
        {
            get => _isSat;

            set
            {
                if (_isSat == value)
                    return;

                _isSat = value;

                OnPropertyChanged();
            }
        }


        private bool _isSun;

        public bool IsSun
        {
            get => _isSun;

            set
            {
                if (_isSun == value)
                    return;

                _isSun = value;

                OnPropertyChanged();
            }
        }


        private bool _isMon;

        public bool IsMon
        {
            get => _isMon;

            set
            {
                if (_isMon == value)
                    return;

                _isMon = value;

                OnPropertyChanged();
            }
        }


        private bool _isTue;

        public bool IsTue
        {
            get => _isTue;

            set
            {
                if (_isTue == value)
                    return;

                _isTue = value;

                OnPropertyChanged();
            }
        }


        private bool _isWed;

        public bool IsWed
        {
            get => _isWed;

            set
            {
                if (_isWed == value)
                    return;

                _isWed = value;

                OnPropertyChanged();
            }
        }


        private bool _isThu;

        public bool IsThu
        {
            get => _isThu;

            set
            {
                if (_isThu == value)
                    return;

                _isThu = value;

                OnPropertyChanged();
            }
        }


        private bool _isFri;

        public bool IsFri
        {
            get => _isFri;

            set
            {
                if (_isFri == value)
                    return;

                _isFri = value;

                OnPropertyChanged();
            }
        }


        // =====================================================================
        // 9. حالة التحميل
        // =====================================================================

        private bool _isLoading;

        public bool IsLoading
        {
            get => _isLoading;

            set
            {
                if (_isLoading == value)
                    return;

                _isLoading = value;

                OnPropertyChanged();
            }
        }


        // =====================================================================
        // 10. أوامر الواجهة
        // =====================================================================

        // أمر تنفيذ إسناد المناوبة
        public RelayCommand AssignShiftCommand { get; }

        // أمر إغلاق نافذة إسناد المناوبة
        public RelayCommand CloseCommand { get; }


        // =====================================================================
        // 11. المنشئ
        // =====================================================================

        public EmployeeCreateViewModel()
        {
            // أمر تنفيذ إسناد المناوبة
            AssignShiftCommand = new RelayCommand(
                async _ => await ExecuteAssignShiftAsync()
            );


            // أمر إغلاق نافذة الإسناد دون حفظ
            CloseCommand = new RelayCommand(parameter =>
            {
                if (parameter is Window window)
                {
                    // إرجاع نتيجة الإلغاء
                    window.DialogResult = false;

                    // إغلاق النافذة
                    window.Close();
                }
            });


            // تحميل الموظفين والورديات عند فتح نافذة الإسناد
            _ = LoadInitialDataAsync();
        }


        // =====================================================================
        // 12. تحميل البيانات الأولية
        // =====================================================================

        /// <summary>
        /// جلب قائمة الموظفين والورديات عند فتح نافذة الإسناد.
        /// </summary>
        public async Task LoadInitialDataAsync()
        {
            if (IsLoading)
                return;

            IsLoading = true;

            try
            {
                // -------------------------------------------------------------
                // أولاً: جلب الموظفين
                // -------------------------------------------------------------

                var (empOk, empData, empError) =
                    await _employeeService.GetEmployeesAsync();

                if (empOk && empData != null)
                {
                    _allEmployees = empData;
                }
                else
                {
                    ToastNotificationWindow.ShowToast(
                        $"تعذر تحميل قائمة الموظفين: {empError}",
                        isError: true
                    );
                }


                // -------------------------------------------------------------
                // ثانياً: جلب الورديات
                // -------------------------------------------------------------

                var (shiftOk, shiftData, shiftError) =
                    await _shiftService.GetAllShiftsAsync();

                if (shiftOk && shiftData != null)
                {
                    ShiftsList.Clear();

                    foreach (var shift in shiftData)
                    {
                        ShiftsList.Add(shift);
                    }
                }
                else
                {
                    ToastNotificationWindow.ShowToast(
                        $"تعذر تحميل قائمة الورديات: {shiftError}",
                        isError: true
                    );
                }
            }
            catch (Exception ex)
            {
                ToastNotificationWindow.ShowToast(
                    $"حدث خطأ أثناء تحميل بيانات الإسناد: {ex.Message}",
                    isError: true
                );
            }
            finally
            {
                IsLoading = false;
            }
        }


        // =====================================================================
        // 13. البحث عن الموظفين
        // =====================================================================

        /// <summary>
        /// البحث عن الموظفين بالاسم أو التخصص أو رقم الهاتف.
        /// </summary>
        private void FilterEmployees(string query)
        {
            FilteredEmployees.Clear();

            // عدم عرض قائمة اقتراحات عند عدم كتابة نص
            if (string.IsNullOrWhiteSpace(query))
            {
                IsEmployeeDropdownOpen = false;

                return;
            }

            foreach (var employee in _allEmployees)
            {
                // البحث بالاسم
                bool matchesName =
                    employee.UserFullName?.Contains(
                        query,
                        StringComparison.OrdinalIgnoreCase
                    ) ?? false;


                // البحث بالتخصص
                bool matchesSpecialization =
                    employee.Specialization?.Contains(
                        query,
                        StringComparison.OrdinalIgnoreCase
                    ) ?? false;


                // البحث برقم الهاتف
                bool matchesPhone =
                    employee.UserPhone?.Contains(
                        query,
                        StringComparison.OrdinalIgnoreCase
                    ) ?? false;


                // إضافة الموظف إذا تطابق الاسم أو التخصص أو رقم الهاتف
                if (matchesName || matchesSpecialization || matchesPhone)
                {
                    FilteredEmployees.Add(employee);
                }
            }

            // إظهار قائمة النتائج عند وجود نتائج مطابقة
            IsEmployeeDropdownOpen = FilteredEmployees.Count > 0;
        }


        // =====================================================================
        // 14. تنفيذ إسناد المناوبة
        // =====================================================================

        /// <summary>
        /// التحقق من البيانات وإنشاء إسناد المناوبة وإرسال الطلب للخادم.
        /// عند نجاح العملية يتم حفظ السجل المستلم وإغلاق النافذة.
        /// </summary>
        private async Task ExecuteAssignShiftAsync()
        {
            // منع تنفيذ أكثر من عملية إسناد في الوقت نفسه
            if (IsLoading)
                return;


            // -------------------------------------------------------------
            // التحقق من اختيار الموظف وعضويته
            // -------------------------------------------------------------

            if (SelectedEmployee == null ||
                SelectedUserFacilityId <= 0)
            {
                ToastNotificationWindow.ShowToast(
                    "يرجى البحث عن الموظف واختياره من القائمة أولاً.",
                    isError: true
                );

                return;
            }


            // -------------------------------------------------------------
            // التحقق من اختيار الوردية
            // -------------------------------------------------------------

            if (SelectedShiftId <= 0)
            {
                ToastNotificationWindow.ShowToast(
                    "يرجى اختيار المناوبة أولاً.",
                    isError: true
                );

                return;
            }


            // -------------------------------------------------------------
            // تجهيز أيام العمل المحددة
            // -------------------------------------------------------------

            var selectedDays = new List<string>();

            if (IsSat) selectedDays.Add("Sat");
            if (IsSun) selectedDays.Add("Sun");
            if (IsMon) selectedDays.Add("Mon");
            if (IsTue) selectedDays.Add("Tue");
            if (IsWed) selectedDays.Add("Wed");
            if (IsThu) selectedDays.Add("Thu");
            if (IsFri) selectedDays.Add("Fri");


            // يجب اختيار يوم عمل واحد على الأقل
            if (selectedDays.Count == 0)
            {
                ToastNotificationWindow.ShowToast(
                    "يرجى تحديد يوم عمل واحد على الأقل.",
                    isError: true
                );

                return;
            }


            // -------------------------------------------------------------
            // التحقق من صحة فترة السريان
            // -------------------------------------------------------------

            if (EffectiveTo.HasValue &&
                EffectiveTo.Value.Date < EffectiveFrom.Date)
            {
                ToastNotificationWindow.ShowToast(
                    "تاريخ نهاية السريان يجب ألا يسبق تاريخ البداية.",
                    isError: true
                );

                return;
            }


            // -------------------------------------------------------------
            // إرسال طلب الإسناد
            // -------------------------------------------------------------

            IsLoading = true;

            try
            {
                // ---------------------------------------------------------
                // إنشاء نموذج طلب الإسناد
                // ---------------------------------------------------------

                var request = new EmployeeShiftCreateModel
                {
                    // رقم عضوية الموظف في المنشأة وليس EmployeeId
                    UserFacilityId = SelectedUserFacilityId,

                    // رقم الوردية المحددة
                    ShiftId = SelectedShiftId,

                    // أيام العمل الأسبوعية
                    WorkDays = selectedDays,

                    // تاريخ بداية السريان
                    EffectiveFrom = EffectiveFrom.ToString("yyyy-MM-dd"),

                    // تاريخ نهاية السريان ويمكن أن يكون فارغاً
                    EffectiveTo = EffectiveTo?.ToString("yyyy-MM-dd"),

                    // الملاحظات
                    Notes = string.IsNullOrWhiteSpace(Notes)
                        ? null
                        : Notes.Trim()
                };


                // ---------------------------------------------------------
                // إرسال الطلب إلى خدمة إسناد المناوبات
                // ---------------------------------------------------------

                var (success, data, error) =
                    await _employeeShiftService.AssignEmployeeShiftAsync(
                        request
                    );


                // ---------------------------------------------------------
                // معالجة نجاح الإسناد
                // ---------------------------------------------------------

                if (success && data != null)
                {
                    // حفظ سجل الإسناد الذي أعاده الخادم
                    CreatedAssignment = data;

                    // إظهار إشعار نجاح الإسناد
                    ToastNotificationWindow.ShowToast(
                        "تم إسناد المناوبة للموظف بنجاح."
                    );

                    // إغلاق النافذة وإرجاع نتيجة النجاح للشاشة الأم
                    CloseWithSuccess?.Invoke();
                }
                else
                {
                    // إبقاء النافذة مفتوحة عند فشل الإسناد
                    ToastNotificationWindow.ShowToast(
                        string.IsNullOrWhiteSpace(error)
                            ? "تعذر إسناد المناوبة للموظف."
                            : $"تعذر إسناد المناوبة: {error}",
                        isError: true
                    );
                }
            }
            catch (Exception ex)
            {
                // إبقاء النافذة مفتوحة عند حدوث خطأ
                ToastNotificationWindow.ShowToast(
                    $"حدث خطأ أثناء إسناد المناوبة: {ex.Message}",
                    isError: true
                );
            }
            finally
            {
                IsLoading = false;
            }
        }
    }
}
