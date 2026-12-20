using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;



namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.HumanResources.EmployeeShift
{
    /// <summary>
    /// نموذج العرض المسؤول عن تعديل إسناد مناوبة موظف.
    ///
    /// المسؤوليات:
    /// 1. استقبال بيانات الإسناد الحالية.
    /// 2. حفظ نسخة من القيم الأصلية.
    /// 3. جلب قوالب الورديات المتاحة.
    /// 4. مقارنة القيم الأصلية بالقيم الحالية.
    /// 5. التحقق من صلاحية كل حقل تم تغييره.
    /// 6. تجهيز طلب تعديل جزئي وإرسال الحقول المتغيرة فقط.
    /// 7. إغلاق نافذة التعديل بعد نجاح الحفظ.
    /// </summary>
    public class EditEmployeeShiftViewModel : ViewModelBase
    {
        // =====================================================================
        // 1. الخدمات
        // =====================================================================

        // خدمة جلب قوالب الورديات
        private readonly ShiftService _shiftService;

        // خدمة إدارة إسنادات المناوبات
        private readonly EmployeeShiftService _employeeShiftService;


        // =====================================================================
        // 2. بيانات الإسناد الأساسية
        // =====================================================================

        // رقم سجل إسناد المناوبة الجاري تعديله
        private readonly int _employeeShiftId;

        // اسم الموظف صاحب الإسناد
        public string EmployeeName { get; }

        // التخصص الوظيفي للموظف
        public string Specialization { get; }

        // رقم الإسناد حسب اسم الربط الموجود في XAML
        public int AssignmentId => _employeeShiftId;

        // اسم الموظف حسب اسم الربط الموجود في XAML
        public string EmployeeDisplayName => EmployeeName;


        // =====================================================================
        // 3. القيم الأصلية قبل التعديل
        // =====================================================================

        // معرف الوردية الأصلي
        private readonly int _originalShiftId;

        // أيام العمل الأصلية
        private readonly HashSet<string> _originalWorkDays;

        // تاريخ بداية السريان الأصلي
        private readonly DateTime _originalEffectiveFrom;

        // تاريخ نهاية السريان الأصلي
        private readonly DateTime? _originalEffectiveTo;

        // حالة الإسناد الأصلية
        private readonly string _originalStatus;

        // الملاحظات الأصلية
        private readonly string _originalNotes;


        // =====================================================================
        // 4. صلاحيات المستخدم
        // =====================================================================

        /// <summary>
        /// صلاحية المستخدم العامة لتعديل إسناد المناوبات.
        /// </summary>
        public bool CanUpdateEmployeeShift =>
            UserSession.HasPermission(
                PermissionCodes.EmployeeShifts.Update
            );


        /// <summary>
        /// صلاحية تعديل الوردية المرتبطة بالإسناد.
        /// </summary>
        public bool CanEditShift =>
            CanUpdateEmployeeShift &&
            UserSession.HasPermission(
                PermissionCodes.EmployeeShifts.UpdateShiftId
            );


        /// <summary>
        /// صلاحية تعديل أيام العمل.
        /// </summary>
        public bool CanEditWorkDays =>
            CanUpdateEmployeeShift &&
            UserSession.HasPermission(
                PermissionCodes.EmployeeShifts.UpdateWorkDays
            );


        /// <summary>
        /// صلاحية تعديل تاريخ بداية السريان.
        /// </summary>
        public bool CanEditEffectiveFrom =>
            CanUpdateEmployeeShift &&
            UserSession.HasPermission(
                PermissionCodes.EmployeeShifts.UpdateEffectiveFrom
            );


        /// <summary>
        /// صلاحية تعديل تاريخ نهاية السريان.
        /// </summary>
        public bool CanEditEffectiveTo =>
            CanUpdateEmployeeShift &&
            UserSession.HasPermission(
                PermissionCodes.EmployeeShifts.UpdateEffectiveTo
            );


        /// <summary>
        /// صلاحية تعديل حالة الإسناد.
        /// </summary>
        public bool CanEditStatus =>
            CanUpdateEmployeeShift &&
            UserSession.HasPermission(
                PermissionCodes.EmployeeShifts.UpdateStatus
            );


        /// <summary>
        /// صلاحية تعديل الملاحظات.
        /// </summary>
        public bool CanEditNotes =>
            CanUpdateEmployeeShift &&
            UserSession.HasPermission(
                PermissionCodes.EmployeeShifts.UpdateNotes
            );


        /// <summary>
        /// إظهار زر الحفظ عند امتلاك المستخدم صلاحية عامة
        /// وصلاحية تعديل حقل واحد على الأقل.
        /// </summary>
        public bool CanUpdateAssignment =>
            CanUpdateEmployeeShift &&
            (
                CanEditShift ||
                CanEditWorkDays ||
                CanEditEffectiveFrom ||
                CanEditEffectiveTo ||
                CanEditStatus ||
                CanEditNotes
            );


        // =====================================================================
        // 5. حالة الإسناد
        // =====================================================================

        private string _status = "Active";

        /// <summary>
        /// حالة الإسناد الحالية.
        /// القيم المعتمدة: Active و Cancelled.
        /// </summary>
        public string Status
        {
            get => _status;

            set
            {
                if (_status == value)
                    return;

                _status = value;

                OnPropertyChanged();
            }
        }


        // الحالات المتاحة في القائمة المنسدلة
        public ObservableCollection<string> StatusesList { get; }
            = new()
            {
                "Active",
                "Cancelled"
            };


        // =====================================================================
        // 6. قائمة الورديات والوردية المختارة
        // =====================================================================

        // قائمة قوالب الورديات المتاحة في المنشأة
        public ObservableCollection<ShiftResponseModel> ShiftsList { get; }
            = new();

        private int _selectedShiftId;

        /// <summary>
        /// معرف الوردية المختارة.
        /// </summary>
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
        // 7. فترة السريان
        // =====================================================================

        private DateTime _effectiveFrom = DateTime.Today;

        /// <summary>
        /// تاريخ بداية سريان الإسناد.
        /// </summary>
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


        private DateTime? _effectiveTo;

        /// <summary>
        /// تاريخ نهاية سريان الإسناد.
        /// يقبل null عند حذف تاريخ الانتهاء.
        /// </summary>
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
        // 8. الملاحظات
        // =====================================================================

        private string? _notes;

        /// <summary>
        /// الملاحظات الإدارية المرتبطة بالإسناد.
        /// </summary>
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
        // 9. أيام الأسبوع
        // =====================================================================

        private bool _isSat;

        /// <summary>
        /// يوم السبت.
        /// </summary>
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

        /// <summary>
        /// يوم الأحد.
        /// </summary>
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

        /// <summary>
        /// يوم الاثنين.
        /// </summary>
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

        /// <summary>
        /// يوم الثلاثاء.
        /// </summary>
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

        /// <summary>
        /// يوم الأربعاء.
        /// </summary>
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

        /// <summary>
        /// يوم الخميس.
        /// </summary>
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

        /// <summary>
        /// يوم الجمعة.
        /// </summary>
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
        // 10. مؤشر التحميل
        // =====================================================================

        private bool _isLoading;

        /// <summary>
        /// تحديد ما إذا كانت عملية التحميل أو الحفظ جارية.
        /// </summary>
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
        // 11. الأوامر
        // =====================================================================

        // أمر حفظ تعديلات الإسناد
        public RelayCommand SaveCommand { get; }

        // أمر إلغاء التعديل
        public RelayCommand CancelCommand { get; }

        // أمر مسح تاريخ نهاية السريان
        public RelayCommand ClearEffectiveToCommand { get; }


        // =====================================================================
        // 12. المُنشئ
        // =====================================================================

        /// <summary>
        /// استقبال بيانات الإسناد الحالية وتهيئة الخصائص والأوامر.
        /// </summary>
        /// <param name="shift">بيانات الإسناد المطلوب تعديله.</param>
        public EditEmployeeShiftViewModel(EmployeeShiftResponseModel shift)
        {
            // التحقق من وجود بيانات الإسناد
            if (shift == null)
                throw new ArgumentNullException(nameof(shift));


            // -------------------------------------------------------------
            // إنشاء الخدمات
            // -------------------------------------------------------------

            _shiftService = new ShiftService();

            _employeeShiftService = new EmployeeShiftService();


            // -------------------------------------------------------------
            // بيانات الموظف والإسناد
            // -------------------------------------------------------------

            _employeeShiftId = shift.EmployeeShiftId;

            EmployeeName = shift.EmployeeName ?? "غير محدد";

            Specialization = shift.Specialization ?? "غير محدد";


            // -------------------------------------------------------------
            // تعبئة القيم الحالية
            // -------------------------------------------------------------

            SelectedShiftId = shift.ShiftId;

            Status = shift.Status ?? "Active";

            Notes = shift.Notes;


            // -------------------------------------------------------------
            // تحويل تاريخ بداية السريان
            // -------------------------------------------------------------

            if (TryParseDate(shift.EffectiveFrom, out DateTime fromDate))
            {
                EffectiveFrom = fromDate.Date;
            }
            else
            {
                EffectiveFrom = DateTime.Today;
            }


            // -------------------------------------------------------------
            // تحويل تاريخ نهاية السريان
            // -------------------------------------------------------------

            if (TryParseDate(shift.EffectiveTo, out DateTime toDate))
            {
                EffectiveTo = toDate.Date;
            }
            else
            {
                EffectiveTo = null;
            }


            // -------------------------------------------------------------
            // تعبئة أيام العمل الحالية
            // -------------------------------------------------------------

            IsSat = ContainsWorkDay(shift.WorkDays, "Sat");

            IsSun = ContainsWorkDay(shift.WorkDays, "Sun");

            IsMon = ContainsWorkDay(shift.WorkDays, "Mon");

            IsTue = ContainsWorkDay(shift.WorkDays, "Tue");

            IsWed = ContainsWorkDay(shift.WorkDays, "Wed");

            IsThu = ContainsWorkDay(shift.WorkDays, "Thu");

            IsFri = ContainsWorkDay(shift.WorkDays, "Fri");


            // -------------------------------------------------------------
            // حفظ القيم الأصلية بعد تعبئة القيم الحالية
            // -------------------------------------------------------------

            _originalShiftId = SelectedShiftId;

            _originalWorkDays = new HashSet<string>(
                GetSelectedWorkDays(),
                StringComparer.OrdinalIgnoreCase
            );

            _originalEffectiveFrom = EffectiveFrom.Date;

            _originalEffectiveTo = EffectiveTo?.Date;

            _originalStatus = Status;

            _originalNotes = NormalizeNotes(Notes);


            // -------------------------------------------------------------
            // ربط الأوامر
            // -------------------------------------------------------------

            SaveCommand = new RelayCommand(
                async window => await ExecuteSaveAsync(window)
            );

            CancelCommand = new RelayCommand(
                window => ExecuteCancel(window)
            );

            ClearEffectiveToCommand = new RelayCommand(
                _ => EffectiveTo = null
            );


            // -------------------------------------------------------------
            // جلب قوالب الورديات المتاحة
            // -------------------------------------------------------------

            _ = LoadShiftsAsync();
        }


        // =====================================================================
        // 13. تحويل التاريخ
        // =====================================================================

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
        // 14. التحقق من وجود يوم العمل
        // =====================================================================

        /// <summary>
        /// التحقق من وجود رمز يوم العمل دون التأثر بحالة الأحرف.
        /// </summary>
        private static bool ContainsWorkDay(
            List<string>? workDays,
            string day)
        {
            return workDays?.Any(
                item => string.Equals(
                    item,
                    day,
                    StringComparison.OrdinalIgnoreCase
                )
            ) == true;
        }


        // =====================================================================
        // 15. توحيد الملاحظات للمقارنة
        // =====================================================================

        /// <summary>
        /// توحيد الملاحظات قبل مقارنة القيمة الأصلية بالقيمة الحالية.
        /// النص الفارغ والمسافات فقط يعاملان كقيمة فارغة.
        /// </summary>
        private static string NormalizeNotes(string? value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? string.Empty
                : value.Trim();
        }


        // =====================================================================
        // 16. جلب قوالب الورديات
        // =====================================================================

        /// <summary>
        /// جلب قوالب الورديات المتاحة وتعبئة القائمة المنسدلة.
        /// </summary>
        private async Task LoadShiftsAsync()
        {
            try
            {
                IsLoading = true;

                // طلب قائمة الورديات من خدمة الورديات
                var (success, data, errorMessage) =
                    await _shiftService.GetAllShiftsAsync();

                if (!success || data == null)
                {
                    ToastNotificationWindow.ShowToast(
                        string.IsNullOrWhiteSpace(errorMessage)
                            ? "تعذر تحميل قائمة الورديات."
                            : errorMessage,
                        isError: true
                    );

                    return;
                }


                // تفريغ القائمة قبل إعادة تعبئتها
                ShiftsList.Clear();

                foreach (var shift in data)
                {
                    ShiftsList.Add(shift);
                }


                // التأكد من وجود الوردية الحالية ضمن القائمة
                if (!ShiftsList.Any(item => item.ShiftId == SelectedShiftId))
                {
                    ToastNotificationWindow.ShowToast(
                        "الوردية المرتبطة بهذا الإسناد غير موجودة ضمن الورديات المتاحة.",
                        isError: true
                    );
                }
            }
            catch (Exception ex)
            {
                ToastNotificationWindow.ShowToast(
                    $"حدث خطأ أثناء تحميل الورديات: {ex.Message}",
                    isError: true
                );
            }
            finally
            {
                IsLoading = false;
            }
        }


        // =====================================================================
        // 17. تجميع أيام العمل
        // =====================================================================

        /// <summary>
        /// جمع أيام الأسبوع المحددة وتحويلها إلى اختصارات API.
        /// </summary>
        private List<string> GetSelectedWorkDays()
        {
            var days = new List<string>();

            if (IsSat) days.Add("Sat");
            if (IsSun) days.Add("Sun");
            if (IsMon) days.Add("Mon");
            if (IsTue) days.Add("Tue");
            if (IsWed) days.Add("Wed");
            if (IsThu) days.Add("Thu");
            if (IsFri) days.Add("Fri");

            return days;
        }


        // =====================================================================
        // 18. مقارنة القيم الحالية بالقيم الأصلية
        // =====================================================================

        /// <summary>
        /// مقارنة الحقول الحالية بالقيم الأصلية المحفوظة عند فتح النافذة.
        /// </summary>
        private bool HasChanges(
            List<string> currentWorkDays,
            out bool shiftChanged,
            out bool workDaysChanged,
            out bool effectiveFromChanged,
            out bool effectiveToChanged,
            out bool statusChanged,
            out bool notesChanged)
        {
            // مقارنة معرف الوردية
            shiftChanged =
                SelectedShiftId != _originalShiftId;


            // مقارنة أيام العمل دون التأثر بترتيب العناصر
            var currentWorkDaysSet = new HashSet<string>(
                currentWorkDays,
                StringComparer.OrdinalIgnoreCase
            );

            workDaysChanged =
                !_originalWorkDays.SetEquals(currentWorkDaysSet);


            // مقارنة تاريخ بداية السريان
            effectiveFromChanged =
                EffectiveFrom.Date != _originalEffectiveFrom.Date;


            // مقارنة تاريخ نهاية السريان
            // يشمل ذلك تحويل التاريخ إلى null
            effectiveToChanged =
                EffectiveTo?.Date != _originalEffectiveTo?.Date;


            // مقارنة حالة الإسناد
            statusChanged =
                !string.Equals(
                    Status,
                    _originalStatus,
                    StringComparison.Ordinal
                );


            // مقارنة الملاحظات بعد توحيد النص
            notesChanged =
                !string.Equals(
                    NormalizeNotes(Notes),
                    _originalNotes,
                    StringComparison.Ordinal
                );


            // تحديد وجود تغيير واحد على الأقل
            return
                shiftChanged ||
                workDaysChanged ||
                effectiveFromChanged ||
                effectiveToChanged ||
                statusChanged ||
                notesChanged;
        }


        // =====================================================================
        // 19. التحقق من صلاحيات الحقول المتغيرة
        // =====================================================================

        /// <summary>
        /// التحقق من امتلاك المستخدم صلاحية جميع الحقول التي تغيرت.
        /// يتم رفض العملية كاملة عند عدم امتلاك صلاحية أي حقل متغير.
        /// </summary>
        private List<string> GetUnauthorizedChangedFields(
            bool shiftChanged,
            bool workDaysChanged,
            bool effectiveFromChanged,
            bool effectiveToChanged,
            bool statusChanged,
            bool notesChanged)
        {
            var unauthorizedFields = new List<string>();


            // التحقق من صلاحية تعديل الوردية
            if (shiftChanged && !CanEditShift)
            {
                unauthorizedFields.Add("الوردية");
            }


            // التحقق من صلاحية تعديل أيام العمل
            if (workDaysChanged && !CanEditWorkDays)
            {
                unauthorizedFields.Add("أيام العمل");
            }


            // التحقق من صلاحية تعديل تاريخ البداية
            if (effectiveFromChanged && !CanEditEffectiveFrom)
            {
                unauthorizedFields.Add("تاريخ بداية السريان");
            }


            // التحقق من صلاحية تعديل تاريخ النهاية
            if (effectiveToChanged && !CanEditEffectiveTo)
            {
                unauthorizedFields.Add("تاريخ نهاية السريان");
            }


            // التحقق من صلاحية تعديل الحالة
            if (statusChanged && !CanEditStatus)
            {
                unauthorizedFields.Add("حالة الإسناد");
            }


            // التحقق من صلاحية تعديل الملاحظات
            if (notesChanged && !CanEditNotes)
            {
                unauthorizedFields.Add("الملاحظات");
            }


            return unauthorizedFields;
        }


        // =====================================================================
        // 20. تجهيز طلب التعديل الجزئي
        // =====================================================================

        /// <summary>
        /// تجهيز طلب التعديل بحيث يحتوي على الحقول المتغيرة فقط.
        /// </summary>
        private EmployeeShiftUpdateRequestModel BuildUpdateRequest(
            List<string> currentWorkDays,
            bool shiftChanged,
            bool workDaysChanged,
            bool effectiveFromChanged,
            bool effectiveToChanged,
            bool statusChanged,
            bool notesChanged)
        {
            // إنشاء نموذج طلب فارغ
            var request = new EmployeeShiftUpdateRequestModel();


            // -------------------------------------------------------------
            // تعديل الوردية عند تغيرها
            // -------------------------------------------------------------

            if (shiftChanged)
            {
                request.ShiftId = SelectedShiftId;
            }


            // -------------------------------------------------------------
            // تعديل أيام العمل عند تغيرها
            // -------------------------------------------------------------

            if (workDaysChanged)
            {
                request.WorkDays = currentWorkDays;
            }


            // -------------------------------------------------------------
            // تعديل تاريخ بداية السريان عند تغيره
            // -------------------------------------------------------------

            if (effectiveFromChanged)
            {
                request.EffectiveFrom = EffectiveFrom.Date.ToString(
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture
                );
            }


            // -------------------------------------------------------------
            // تعديل تاريخ نهاية السريان عند تغيره
            // -------------------------------------------------------------

            if (effectiveToChanged)
            {
                if (EffectiveTo.HasValue)
                {
                    // إرسال تاريخ انتهاء جديد
                    request.EffectiveTo =
                        JsonSerializer.SerializeToElement(
                            EffectiveTo.Value.Date.ToString(
                                "yyyy-MM-dd",
                                CultureInfo.InvariantCulture
                            )
                        );
                }
                else
                {
                    // إرسال JSON Null لإزالة تاريخ الانتهاء
                    request.EffectiveTo =
                        JsonSerializer.SerializeToElement<string?>(null);
                }
            }


            // -------------------------------------------------------------
            // تعديل حالة الإسناد عند تغيرها
            // -------------------------------------------------------------

            if (statusChanged)
            {
                request.Status = Status;
            }


            // -------------------------------------------------------------
            // تعديل الملاحظات عند تغيرها
            // -------------------------------------------------------------

            if (notesChanged)
            {
                // إرسال نص فارغ عند مسح الملاحظات
                // حتى لا يتم تجاهل الحقل أثناء تحويل JSON.
                request.Notes = NormalizeNotes(Notes);
            }


            return request;
        }


        // =====================================================================
        // 21. التحقق من البيانات
        // =====================================================================

        /// <summary>
        /// التحقق من صحة الحقول التي تغيرت قبل إرسال طلب التعديل.
        /// </summary>
        private bool ValidateChangedFields(
            List<string> currentWorkDays,
            bool shiftChanged,
            bool workDaysChanged,
            bool effectiveFromChanged,
            bool effectiveToChanged,
            bool statusChanged)
        {
            // التحقق من الوردية عند تغييرها
            if (shiftChanged && SelectedShiftId <= 0)
            {
                ToastNotificationWindow.ShowToast(
                    "يرجى اختيار الوردية.",
                    isError: true
                );

                return false;
            }


            // التحقق من أيام العمل عند تغييرها
            if (workDaysChanged && currentWorkDays.Count == 0)
            {
                ToastNotificationWindow.ShowToast(
                    "يرجى اختيار يوم عمل واحد على الأقل.",
                    isError: true
                );

                return false;
            }


            // التحقق من فترة السريان عند تغيير أحد التاريخين
            if ((effectiveFromChanged || effectiveToChanged) &&
                EffectiveTo.HasValue &&
                EffectiveTo.Value.Date < EffectiveFrom.Date)
            {
                ToastNotificationWindow.ShowToast(
                    "تاريخ نهاية السريان لا يمكن أن يكون قبل تاريخ البداية.",
                    isError: true
                );

                return false;
            }


            // التحقق من الحالة عند تغييرها
            if (statusChanged &&
                Status != "Active" &&
                Status != "Cancelled")
            {
                ToastNotificationWindow.ShowToast(
                    "حالة الإسناد المختارة غير صحيحة.",
                    isError: true
                );

                return false;
            }


            return true;
        }


        // =====================================================================
        // 22. حفظ تعديلات الإسناد
        // =====================================================================

        /// <summary>
        /// مقارنة التغييرات والتحقق من الصلاحيات ثم إرسال الحقول المتغيرة فقط.
        /// </summary>
        private async Task ExecuteSaveAsync(object? windowObj)
        {
            // منع تنفيذ الحفظ أثناء عملية أخرى
            if (IsLoading)
                return;


            // -------------------------------------------------------------
            // التحقق من الصلاحية العامة
            // -------------------------------------------------------------

            if (!CanUpdateEmployeeShift)
            {
                ToastNotificationWindow.ShowToast(
                    "ليس لديك صلاحية تعديل إسناد المناوبات.",
                    isError: true
                );

                return;
            }


            // -------------------------------------------------------------
            // التحقق من رقم الإسناد
            // -------------------------------------------------------------

            if (_employeeShiftId <= 0)
            {
                ToastNotificationWindow.ShowToast(
                    "رقم إسناد المناوبة غير صحيح.",
                    isError: true
                );

                return;
            }


            // -------------------------------------------------------------
            // تجميع أيام العمل الحالية
            // -------------------------------------------------------------

            List<string> days = GetSelectedWorkDays();


            // -------------------------------------------------------------
            // مقارنة القيم الحالية بالقيم الأصلية
            // -------------------------------------------------------------

            bool hasChanges = HasChanges(
                days,
                out bool shiftChanged,
                out bool workDaysChanged,
                out bool effectiveFromChanged,
                out bool effectiveToChanged,
                out bool statusChanged,
                out bool notesChanged
            );


            // -------------------------------------------------------------
            // التحقق من وجود تغييرات
            // -------------------------------------------------------------

            if (!hasChanges)
            {
                ToastNotificationWindow.ShowToast(
                    "لم يتم إجراء أي تغييرات على إسناد المناوبة."
                );

                return;
            }


            // -------------------------------------------------------------
            // التحقق من صلاحية جميع الحقول التي تغيرت
            // -------------------------------------------------------------

            List<string> unauthorizedFields = GetUnauthorizedChangedFields(
                shiftChanged,
                workDaysChanged,
                effectiveFromChanged,
                effectiveToChanged,
                statusChanged,
                notesChanged
            );


            // رفض العملية كاملة إذا تغير حقل دون امتلاك صلاحيته
            if (unauthorizedFields.Count > 0)
            {
                ToastNotificationWindow.ShowToast(
                    "ليس لديك صلاحية تعديل الحقول التالية: " +
                    string.Join("، ", unauthorizedFields),
                    isError: true
                );

                return;
            }


            // -------------------------------------------------------------
            // التحقق من صحة الحقول المتغيرة
            // -------------------------------------------------------------

            if (!ValidateChangedFields(
                days,
                shiftChanged,
                workDaysChanged,
                effectiveFromChanged,
                effectiveToChanged,
                statusChanged))
            {
                return;
            }


            // -------------------------------------------------------------
            // تجهيز طلب التعديل الجزئي
            // -------------------------------------------------------------

            EmployeeShiftUpdateRequestModel request = BuildUpdateRequest(
                days,
                shiftChanged,
                workDaysChanged,
                effectiveFromChanged,
                effectiveToChanged,
                statusChanged,
                notesChanged
            );


            // -------------------------------------------------------------
            // إرسال طلب التعديل
            // -------------------------------------------------------------

            try
            {
                IsLoading = true;

                var (success, data, errorMessage) =
                    await _employeeShiftService.UpdateEmployeeShiftAsync(
                        _employeeShiftId,
                        request
                    );


                // التحقق من نجاح الحفظ
                if (!success || data == null)
                {
                    ToastNotificationWindow.ShowToast(
                        string.IsNullOrWhiteSpace(errorMessage)
                            ? "تعذر حفظ تعديلات إسناد المناوبة."
                            : errorMessage,
                        isError: true
                    );

                    return;
                }


                // إشعار المستخدم بنجاح الحفظ
                ToastNotificationWindow.ShowToast(
                    "تم تحديث إسناد المناوبة بنجاح."
                );


                // إغلاق نافذة التعديل وإرجاع نتيجة نجاح
                if (windowObj is Window window)
                {
                    window.DialogResult = true;
                }
            }
            catch (Exception ex)
            {
                ToastNotificationWindow.ShowToast(
                    $"حدث خطأ أثناء تحديث الإسناد: {ex.Message}",
                    isError: true
                );
            }
            finally
            {
                IsLoading = false;
            }
        }


        // =====================================================================
        // 23. إلغاء التعديل
        // =====================================================================

        /// <summary>
        /// إغلاق نافذة التعديل دون حفظ التغييرات.
        /// </summary>
        private void ExecuteCancel(object? windowObj)
        {
            // التأكد من أن المعامل نافذة فعلية
            if (windowObj is Window window)
            {
                window.DialogResult = false;
            }
        }
    }
}