
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.HumanResources.Shift
{
    /// <summary>
    /// نموذج العرض الخاص بتعديل بيانات الوردية.
    /// يدير صلاحيات الحقول، ومقارنة القيم الأصلية والجديدة،
    /// وإرسال الحقول التي تغيرت فقط إلى الباك إند.
    /// </summary>
    public class EditShiftViewModel : ViewModelBase
    {
        // خدمة الاتصال بالباك إند
        private readonly ShiftService _shiftService = new ShiftService();

        // =====================================================================
        // 1. حفظ القيم الأصلية للوردية قبل التعديل
        // =====================================================================

        // الاحتفاظ بالقيم الأصلية لاكتشاف الحقول التي تغيرت
        private readonly string _originalShiftName;
        private readonly string _originalStartTime;
        private readonly string _originalEndTime;
        private readonly int _originalGracePeriodMinutes;
        private readonly double _originalTotalHours;
        private readonly string _originalShiftType;
        private readonly string _originalShiftStatus;

        // =====================================================================
        // 2. الصلاحيات المرتبطة بحقول الوردية
        // =====================================================================

        /// <summary>
        /// صلاحية تنفيذ عملية تعديل الوردية.
        /// </summary>
        public bool CanUpdateShift =>
            UserSession.HasPermission(PermissionCodes.Shifts.Update);

        /// <summary>
        /// صلاحية تعديل اسم الوردية.
        /// </summary>
        public bool CanEditShiftName =>
            UserSession.HasPermission(PermissionCodes.Shifts.UpdateName);

        /// <summary>
        /// صلاحية تعديل وقت البداية.
        /// </summary>
        public bool CanEditStartTime =>
            UserSession.HasPermission(PermissionCodes.Shifts.UpdateStartTime);

        /// <summary>
        /// صلاحية تعديل وقت النهاية.
        /// </summary>
        public bool CanEditEndTime =>
            UserSession.HasPermission(PermissionCodes.Shifts.UpdateEndTime);

        /// <summary>
        /// صلاحية تعديل فترة السماح.
        /// </summary>
        public bool CanEditGracePeriod =>
            UserSession.HasPermission(PermissionCodes.Shifts.UpdateGracePeriod);

        /// <summary>
        /// صلاحية تعديل إجمالي ساعات العمل.
        /// </summary>
        public bool CanEditTotalHours =>
            UserSession.HasPermission(PermissionCodes.Shifts.UpdateTotalHours);

        /// <summary>
        /// صلاحية تعديل نوع الوردية.
        /// </summary>
        public bool CanEditShiftType =>
            UserSession.HasPermission(PermissionCodes.Shifts.UpdateType);

        /// <summary>
        /// صلاحية تعديل حالة الوردية.
        /// </summary>
        public bool CanEditShiftStatus =>
            UserSession.HasPermission(PermissionCodes.Shifts.UpdateStatus);

        // =====================================================================
        // 3. البيانات التعريفية والمحسوبة
        // =====================================================================

        /// <summary>
        /// المعرف الفريد للوردية.
        /// </summary>
        public int ShiftId { get; set; }

        private double _totalHours;

        /// <summary>
        /// إجمالي ساعات العمل المحسوبة للوردية.
        /// </summary>
        public double TotalHours
        {
            get => _totalHours;
            set
            {
                _totalHours = value;
                OnPropertyChanged();
            }
        }

        private bool _isOvernight;

        /// <summary>
        /// تحديد ما إذا كانت الوردية تمتد إلى اليوم التالي.
        /// </summary>
        public bool IsOvernight
        {
            get => _isOvernight;
            set
            {
                _isOvernight = value;
                OnPropertyChanged();
            }
        }

        // =====================================================================
        // 4. البيانات الأساسية للوردية
        // =====================================================================

        private string _shiftName = string.Empty;

        /// <summary>
        /// اسم الوردية.
        /// </summary>
        public string ShiftName
        {
            get => _shiftName;
            set
            {
                _shiftName = value;
                OnPropertyChanged();
            }
        }

        private string _startTime = "08:00:00";

        /// <summary>
        /// وقت بداية الوردية.
        /// </summary>
        public string StartTime
        {
            get => _startTime;
            set
            {
                _startTime = value;
                OnPropertyChanged();

                // إعادة حساب ساعات العمل عند تغيير وقت البداية
                CalculateTotalHours();
            }
        }

        private string _endTime = "16:00:00";

        /// <summary>
        /// وقت نهاية الوردية.
        /// </summary>
        public string EndTime
        {
            get => _endTime;
            set
            {
                _endTime = value;
                OnPropertyChanged();

                // إعادة حساب ساعات العمل عند تغيير وقت النهاية
                CalculateTotalHours();
            }
        }

        private int _gracePeriodMinutes = 15;

        /// <summary>
        /// فترة السماح بالتأخير بالدقائق.
        /// </summary>
        public int GracePeriodMinutes
        {
            get => _gracePeriodMinutes;
            set
            {
                _gracePeriodMinutes = value;
                OnPropertyChanged();
            }
        }

        // =====================================================================
        // 5. نوع الوردية وحالتها
        // =====================================================================

        private string _shiftType = "صباحية";

        /// <summary>
        /// نوع الوردية.
        /// </summary>
        public string ShiftType
        {
            get => _shiftType;
            set
            {
                _shiftType = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// أنواع الورديات المتاحة.
        /// </summary>
        public List<string> ShiftTypesList { get; } = new List<string>
        {
            "صباحية",
            "مسائية",
            "ليلية",
            "مرنة"
        };

        private string? _shiftStatus = "Active";

        /// <summary>
        /// حالة تفعيل الوردية.
        /// </summary>
        public string? ShiftStatus
        {
            get => _shiftStatus;
            set
            {
                _shiftStatus = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// الحالات المتاحة للوردية.
        /// </summary>
        public List<string> StatusesList { get; } = new List<string>
        {
            "Active",
            "Inactive"
        };

        // =====================================================================
        // 6. مؤشر التحميل ورسائل الحالة
        // =====================================================================

        private bool _isLoading;

        /// <summary>
        /// مؤشر تنفيذ عملية التعديل.
        /// </summary>
        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                _isLoading = value;
                OnPropertyChanged();

                // إعادة تقييم حالة زر الحفظ
                SaveCommand?.RaiseCanExecuteChanged();
            }
        }

        // =====================================================================
        // 7. الأوامر
        // =====================================================================

        /// <summary>
        /// أمر حفظ التعديلات.
        /// </summary>
        public RelayCommand SaveCommand { get; }

        /// <summary>
        /// أمر إلغاء التعديل.
        /// </summary>
        public RelayCommand CancelCommand { get; }

        // =====================================================================
        // 8. المُنشئ وتهيئة البيانات
        // =====================================================================

        /// <summary>
        /// تهيئة بيانات الوردية وحفظ نسخة من القيم الأصلية للمقارنة.
        /// </summary>
        public EditShiftViewModel(ShiftResponseModel shift)
        {
            if (shift == null)
                throw new ArgumentNullException(nameof(shift));

            // تعبئة بيانات الوردية الحالية
            ShiftId = shift.ShiftId;
            ShiftName = shift.ShiftName ?? string.Empty;
            StartTime = shift.StartTime ?? "08:00:00";
            EndTime = shift.EndTime ?? "16:00:00";
            GracePeriodMinutes = shift.GracePeriodMinutes;

            ShiftType = string.IsNullOrWhiteSpace(shift.ShiftType)
                ? "صباحية"
                : shift.ShiftType;

            ShiftStatus = shift.ShiftStatus ?? "Active";

            // الاحتفاظ بالقيمة الأصلية لساعات العمل بعد حساب الأوقات
            TotalHours = shift.TotalHours;

            // حفظ القيم الأصلية قبل أن يبدأ المستخدم بالتعديل
            _originalShiftName = ShiftName;
            _originalStartTime = StartTime;
            _originalEndTime = EndTime;
            _originalGracePeriodMinutes = GracePeriodMinutes;
            _originalTotalHours = TotalHours;
            _originalShiftType = ShiftType;
            _originalShiftStatus = ShiftStatus;

            // ربط أمر الحفظ مع التحقق من الصلاحية وحالة التحميل
            SaveCommand = new RelayCommand(
                executeAsync: async parameter =>
                    await ExecuteUpdateShiftAsync(parameter),
                canExecute: parameter =>
                    CanUpdateShift && !IsLoading
            );

            // ربط أمر الإلغاء
            CancelCommand = new RelayCommand(
                parameter => ExecuteCancel(parameter)
            );
        }

        // =====================================================================
        // 9. التحقق من صيغة الوقت
        // =====================================================================

        /// <summary>
        /// التأكد من صحة الوقت وأنه يقع ضمن ساعات اليوم.
        /// </summary>
        private static bool TryParseShiftTime(
            string? value,
            out TimeSpan parsedTime)
        {
            if (!TimeSpan.TryParse(value, out parsedTime))
                return false;

            return parsedTime >= TimeSpan.Zero &&
                   parsedTime < TimeSpan.FromDays(1);
        }

        // =====================================================================
        // 10. تنفيذ التعديل الجزئي
        // =====================================================================

        /// <summary>
        /// مقارنة القيم الحالية بالأصلية،
        /// والتحقق من صلاحية كل حقل،
        /// ثم إرسال الحقول المتغيرة فقط.
        /// </summary>
        private async Task ExecuteUpdateShiftAsync(object? windowObj)
        {
            // -------------------------------------------------------------
            // أولاً: التحقق من صلاحية العملية الأساسية
            // -------------------------------------------------------------

            if (!CanUpdateShift)
            {
                ToastNotificationWindow.ShowToast(
                    "ليس لديك صلاحية تعديل الورديات.",
                    isError: true
                );

                return;
            }

            // -------------------------------------------------------------
            // ثانياً: التحقق من صحة المدخلات
            // -------------------------------------------------------------

            if (string.IsNullOrWhiteSpace(ShiftName))
            {
                ToastNotificationWindow.ShowToast(
                    "يرجى إدخال اسم الوردية.",
                    isError: true
                );

                return;
            }

            if (!TryParseShiftTime(StartTime, out var parsedStart) ||
                !TryParseShiftTime(EndTime, out var parsedEnd))
            {
                ToastNotificationWindow.ShowToast(
                    "يرجى إدخال وقت البداية والنهاية بصيغة صحيحة (08:00 أو 08:00:00).",
                    isError: true
                );

                return;
            }

            if (string.IsNullOrWhiteSpace(ShiftType) ||
                string.IsNullOrWhiteSpace(ShiftStatus))
            {
                ToastNotificationWindow.ShowToast(
                    "يرجى تحديد نوع الوردية وحالتها.",
                    isError: true
                );

                return;
            }

            if (GracePeriodMinutes < 0)
            {
                ToastNotificationWindow.ShowToast(
                    "لا يمكن أن تكون فترة السماح قيمة سالبة.",
                    isError: true
                );

                return;
            }

            // -------------------------------------------------------------
            // ثالثاً: إنشاء نموذج التعديل الجزئي
            // -------------------------------------------------------------

            // النموذج يبدأ فارغاً؛ ولن نضيف إليه إلا الحقول المتغيرة
            var updateRequest = new ShiftUpdateRequestModel();

            // قائمة الحقول التي تغيرت ولا يمتلك المستخدم صلاحية تعديلها
            var unauthorizedFields = new List<string>();

            // -------------------------------------------------------------
            // 1. مقارنة اسم الوردية
            // -------------------------------------------------------------

            if (!string.Equals(
                ShiftName.Trim(),
                _originalShiftName.Trim(),
                StringComparison.Ordinal))
            {
                if (CanEditShiftName)
                {
                    updateRequest.ShiftName = ShiftName.Trim();
                }
                else
                {
                    unauthorizedFields.Add("اسم الوردية");
                }
            }

            // -------------------------------------------------------------
            // 2. مقارنة وقت البداية
            // -------------------------------------------------------------

            TimeSpan.TryParse(_originalStartTime, out var originalStart);

            if (parsedStart != originalStart)
            {
                if (CanEditStartTime)
                {
                    updateRequest.StartTime =
                        parsedStart.ToString(@"hh\:mm\:ss");
                }
                else
                {
                    unauthorizedFields.Add("وقت البداية");
                }
            }

            // -------------------------------------------------------------
            // 3. مقارنة وقت النهاية
            // -------------------------------------------------------------

            TimeSpan.TryParse(_originalEndTime, out var originalEnd);

            if (parsedEnd != originalEnd)
            {
                if (CanEditEndTime)
                {
                    updateRequest.EndTime =
                        parsedEnd.ToString(@"hh\:mm\:ss");
                }
                else
                {
                    unauthorizedFields.Add("وقت النهاية");
                }
            }

            // -------------------------------------------------------------
            // 4. مقارنة فترة السماح
            // -------------------------------------------------------------

            if (GracePeriodMinutes != _originalGracePeriodMinutes)
            {
                if (CanEditGracePeriod)
                {
                    updateRequest.GracePeriodMinutes =
                        GracePeriodMinutes;
                }
                else
                {
                    unauthorizedFields.Add("دقائق السماح بالتأخير");
                }
            }

            // -------------------------------------------------------------
            // 5. مقارنة نوع الوردية
            // -------------------------------------------------------------

            if (!string.Equals(
                ShiftType.Trim(),
                _originalShiftType.Trim(),
                StringComparison.Ordinal))
            {
                if (CanEditShiftType)
                {
                    updateRequest.ShiftType = ShiftType.Trim();
                }
                else
                {
                    unauthorizedFields.Add("نوع الوردية");
                }
            }

            // -------------------------------------------------------------
            // 6. مقارنة حالة الوردية
            // -------------------------------------------------------------

            if (!string.Equals(
                ShiftStatus,
                _originalShiftStatus,
                StringComparison.Ordinal))
            {
                if (CanEditShiftStatus)
                {
                    updateRequest.ShiftStatus = ShiftStatus;
                }
                else
                {
                    unauthorizedFields.Add("حالة الوردية");
                }
            }

            // -------------------------------------------------------------
            // 7. مقارنة إجمالي ساعات العمل
            // -------------------------------------------------------------

            // إجمالي الساعات قيمة محسوبة من أوقات البداية والنهاية.
            // لا نرسلها إلا إذا تغيرت وكانت صلاحية تعديلها ممنوحة.
            if (Math.Abs(TotalHours - _originalTotalHours) > 0.0001 &&
                CanEditTotalHours)
            {
                updateRequest.TotalHours = TotalHours;
            }

            // -------------------------------------------------------------
            // رابعاً: منع التعديل إذا كانت هناك حقول متغيرة غير مسموحة
            // -------------------------------------------------------------

            if (unauthorizedFields.Count > 0)
            {
                ToastNotificationWindow.ShowToast(
                    "غير مسموح لك بتعديل الحقول التالية: " +
                    string.Join("، ", unauthorizedFields),
                    isError: true
                );

                return;
            }

            // -------------------------------------------------------------
            // خامساً: منع إرسال طلب فارغ
            // -------------------------------------------------------------

            bool hasChanges =
                updateRequest.ShiftName != null ||
                updateRequest.StartTime != null ||
                updateRequest.EndTime != null ||
                updateRequest.GracePeriodMinutes.HasValue ||
                updateRequest.TotalHours.HasValue ||
                updateRequest.ShiftType != null ||
                updateRequest.ShiftStatus != null;

            if (!hasChanges)
            {
                ToastNotificationWindow.ShowToast(
                    "لم يتم إجراء أي تغييرات على بيانات الوردية.",
                    isError: false
                );

                return;
            }

            // -------------------------------------------------------------
            // سادساً: إرسال التعديلات إلى الباك إند
            // -------------------------------------------------------------

            IsLoading = true;

            try
            {
                var (success, data, error) =
                    await _shiftService.UpdateShiftAsync(
                        ShiftId,
                        updateRequest
                    );

                if (success && data != null)
                {
                    // عرض إشعار النجاح الموحد
                    ToastNotificationWindow.ShowToast(
                        $"تم تحديث بيانات الوردية ({data.ShiftName}) بنجاح.",
                        isError: false
                    );

                    // إغلاق النافذة بنتيجة نجاح لتحديث القائمة الرئيسية
                    if (windowObj is Window window)
                    {
                        window.DialogResult = true;
                    }
                }
                else
                {
                    // عرض رسالة الخطأ القادمة من الخدمة
                    ToastNotificationWindow.ShowToast(
                        string.IsNullOrWhiteSpace(error)
                            ? "تعذر تحديث بيانات الوردية."
                            : $"تعذر تحديث بيانات الوردية: {error}",
                        isError: true
                    );
                }
            }
            catch
            {
                ToastNotificationWindow.ShowToast(
                    "حدث خطأ غير متوقع أثناء تحديث بيانات الوردية.",
                    isError: true
                );
            }
            finally
            {
                // إعادة تفعيل النافذة والأمر بعد انتهاء العملية
                IsLoading = false;
            }
        }

        // =====================================================================
        // 11. حساب إجمالي ساعات العمل
        // =====================================================================

        /// <summary>
        /// حساب مدة الوردية وتحديد امتدادها إلى اليوم التالي.
        /// </summary>
        private void CalculateTotalHours()
        {
            if (TimeSpan.TryParse(StartTime, out var start) &&
                TimeSpan.TryParse(EndTime, out var end))
            {
                var duration = end - start;

                // إذا كانت النهاية قبل البداية أو مساوية لها،
                // فإن الوردية تمتد إلى اليوم التالي.
                if (duration <= TimeSpan.Zero)
                {
                    duration += TimeSpan.FromDays(1);
                    IsOvernight = true;
                }
                else
                {
                    IsOvernight = false;
                }

                TotalHours = Math.Round(duration.TotalHours, 2);
            }
            else
            {
                TotalHours = 0;
                IsOvernight = false;
            }
        }

        // =====================================================================
        // 12. إلغاء عملية التعديل
        // =====================================================================

        /// <summary>
        /// إغلاق نافذة التعديل دون حفظ.
        /// </summary>
        private void ExecuteCancel(object? windowObj)
        {
            // منع إغلاق النافذة أثناء إرسال التعديلات
            if (IsLoading)
                return;

            if (windowObj is Window window)
            {
                window.DialogResult = false;
            }
        }
    }
}
