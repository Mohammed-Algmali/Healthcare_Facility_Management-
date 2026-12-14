using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.HumanResources.Shift
{
    /// <summary>
    /// نموذج العرض (ViewModel) الخاص بنافذة تعديل بيانات الوردية.
    /// يتولى إدارة ربط البيانات (Data Binding)، التحقق من صحة المدخلات،
    /// وإرسال التعديلات إلى الخادم عبر خدمة الورديات (ShiftService).
    /// </summary>
    public class EditShiftViewModel : ViewModelBase
    {
        /// <summary>
        /// خدمة الاتصال بواجهة برمجة التطبيقات (API) الخاصة بإدارة الورديات.
        /// </summary>
        private readonly ShiftService _shiftService = new ShiftService();

        // =====================================================================
        // 1. البيانات التعريفية والمحسوبة (للقراءة فقط)
        // =====================================================================

        /// <summary>
        /// المعرف الفريد للوردية المراد تعديلها (Primary Key).
        /// </summary>
        public int ShiftId { get; set; }

        private double _totalHours;
        /// <summary>
        /// إجمالي ساعات العمل المحسوبة للوردية (يُحدّث تلقائياً من الخادم بعد الحفظ).
        /// </summary>
        public double TotalHours
        {
            get => _totalHours;
            set { _totalHours = value; OnPropertyChanged(); }
        }

        private bool _isOvernight;
        /// <summary>
        /// مؤشر يوضح ما إذا كانت الوردية تمتد لليوم التالي (وردية مبيت/ليلية).
        /// </summary>
        public bool IsOvernight
        {
            get => _isOvernight;
            set { _isOvernight = value; OnPropertyChanged(); }
        }

        // =====================================================================
        // 2. البيانات الأساسية للوردية (Shifts)
        // =====================================================================

        private string _shiftName = string.Empty;
        /// <summary>
        /// اسم الوردية (مثال: الوردية الصباحية، الوردية المسائية).
        /// </summary>
        public string ShiftName
        {
            get => _shiftName;
            set { _shiftName = value; OnPropertyChanged(); }
        }

        private string _startTime = "08:00:00";
        /// <summary>
        /// وقت بداية الوردية بصيغة نصية (HH:mm أو HH:mm:ss).
        /// </summary>
        public string StartTime
        {
            get => _startTime;
            set { _startTime = value; OnPropertyChanged();
                CalculateTotalHours();
            }
        }

        private string _endTime = "16:00:00";
        /// <summary>
        /// وقت نهاية الوردية بصيغة نصية (HH:mm أو HH:mm:ss).
        /// </summary>
        public string EndTime
        {
            get => _endTime;
            set {
                _endTime = value; OnPropertyChanged();
                CalculateTotalHours();
            }
        }

        private int _gracePeriodMinutes = 15;
        /// <summary>
        /// فترة السماح بالدقائق المسموح بها لتأخر الموظف قبل احتساب التأخير.
        /// </summary>
        public int GracePeriodMinutes
        {
            get => _gracePeriodMinutes;
            set { _gracePeriodMinutes = value; OnPropertyChanged(); }
        }

        // =====================================================================
        // 3. التصنيف والحالة ومؤشر التحميل
        // =====================================================================

        private string _shiftType = "صباحية";
        /// <summary>
        /// تصنيف نوع الوردية (صباحية، مسائية، ليلية، مرنة).
        /// </summary>
        public string ShiftType
        {
            get => _shiftType;
            set { _shiftType = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// القائمة المنسدلة لأنواع الورديات المتاحة في النظام.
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
        /// حالة تفعيل الوردية في النظام (Active أو Inactive).
        /// </summary>
        public string? ShiftStatus
        {
            get => _shiftStatus;
            set { _shiftStatus = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// القائمة المنسدلة لحالات الوردية المتاحة.
        /// </summary>
        public List<string> StatusesList { get; } = new List<string> { "Active", "Inactive" };

        private bool _isLoading;
        /// <summary>
        /// مؤشر حالة التحميل لإظهار شريط التقدم وتعطيل الأزرار أثناء الاتصال بالخادم.
        /// </summary>
        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(); }
        }

        // =====================================================================
        // 4. الأوامر (Commands)
        // =====================================================================

        /// <summary>
        /// أمر حفظ التعديلات وإرسالها إلى الخادم.
        /// </summary>
        public RelayCommand SaveCommand { get; }

        /// <summary>
        /// أمر إلغاء العملية وإغلاق نافذة التعديل دون حفظ.
        /// </summary>
        public RelayCommand CancelCommand { get; }

        // =====================================================================
        // 5. الباني (Constructor) — تعبئة الحقول من البيانات المجلوبة
        // =====================================================================

        /// <summary>
        /// تهيئة نموذج العرض وتعبئة جميع الحقول ببيانات الوردية القادمة من الخادم.
        /// </summary>
        /// <param name="shift">كائن استجابة تفاصيل الوردية المجلوب عبر GetShiftByIdAsync.</param>
        public EditShiftViewModel(ShiftResponseModel shift)
        {
            if (shift != null)
            {
                ShiftId = shift.ShiftId;
                ShiftName = shift.ShiftName;
                StartTime = shift.StartTime;
                EndTime = shift.EndTime;
                GracePeriodMinutes = shift.GracePeriodMinutes;
                ShiftType = string.IsNullOrWhiteSpace(shift.ShiftType) ? "صباحية" : shift.ShiftType;
                ShiftStatus = shift.ShiftStatus ?? "Active";
                TotalHours = shift.TotalHours;
               
            }

            // ربط الأوامر بالدوال التنفيذية مع تمرير كائن النافذة الحالية
            SaveCommand = new RelayCommand(async param => await ExecuteUpdateShiftAsync(param));
            CancelCommand = new RelayCommand(param => ExecuteCancel(param));
        }

        // =====================================================================
        // 6. الدوال التنفيذية (التحقق، الحفظ، والإلغاء)
        // =====================================================================

        /// <summary>
        /// التحقق من صحة المدخلات، بناء نموذج التحديث، وإرسال الطلب إلى FastAPI.
        /// </summary>
        /// <param name="windowObj">مرجع نافذة التعديل الحالية لإغلاقها عند نجاح العملية.</param>
        private async Task ExecuteUpdateShiftAsync(object windowObj)
        {
            // 1. التحقق من عدم ترك اسم الوردية فارغاً
            if (string.IsNullOrWhiteSpace(ShiftName))
            {
                MessageBox.Show("يرجى إدخال اسم الوردية.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 2. التحقق من صحة صيغة وقت البداية والنهاية وتحويلهما إلى TimeSpan
            if (!TimeSpan.TryParse(StartTime, out var parsedStart) ||
                !TimeSpan.TryParse(EndTime, out var parsedEnd))
            {
                MessageBox.Show("يرجى إدخال وقت البداية والنهاية بصيغة صحيحة (مثال: 08:00 أو 08:00:00).",
                                "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            IsLoading = true;

            // 3. تجهيز كائن طلب التعديل (ShiftUpdateRequestModel) بالبيانات النظيفة
            var updateRequest = new ShiftUpdateRequestModel
            {
                ShiftName = this.ShiftName?.Trim(),
                StartTime = parsedStart.ToString(@"hh\:mm\:ss"),
                EndTime = parsedEnd.ToString(@"hh\:mm\:ss"),
                GracePeriodMinutes = this.GracePeriodMinutes,
                ShiftType = this.ShiftType?.Trim(),
                ShiftStatus = this.ShiftStatus,
                TotalHours = this.TotalHours // <-- إرسال القيمة المحسوبة بدلاً من الصفر الافتراضي
            };

            // 4. إرسال طلب التحديث إلى الخادم وانتظار النتيجة
            var (success, data, error) = await _shiftService.UpdateShiftAsync(this.ShiftId, updateRequest);

            IsLoading = false;

            // 5. معالجة الاستجابة: إظهار رسالة النجاح وإغلاق النافذة أو عرض الخطأ
            if (success && data != null)
            {
                MessageBox.Show($"تم تحديث بيانات الوردية ({data.ShiftName}) بنجاح!",
                                "نجاح العملية", MessageBoxButton.OK, MessageBoxImage.Information);

                if (windowObj is Window win)
                {
                    win.DialogResult = true;
                    win.Close();
                }
            }
            else
            {
                MessageBox.Show($"فشل تحديث بيانات الوردية:\n{error}",
                                "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// إلغاء عملية التعديل وإغلاق النافذة مع إرجاع النتيجة false.
        /// </summary>
        /// <param name="windowObj">مرجع نافذة التعديل الحالية.</param>
        /// 

        /// <summary>
        /// احتساب إجمالي ساعات العمل وتحديد ما إذا كانت الوردية تمتد لليوم التالي (ليلية).
        /// </summary>
        private void CalculateTotalHours()
        {
            if (TimeSpan.TryParse(StartTime, out var start) &&
                TimeSpan.TryParse(EndTime, out var end))
            {
                var duration = end - start;

                // إذا كان وقت النهاية أصغر أو يساوي وقت البداية (مثل 22:00 إلى 06:00)
                // فهذا يعني أن الوردية تمتد لليوم التالي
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
        private void ExecuteCancel(object windowObj)
        {
            if (windowObj is Window win)
            {
                win.DialogResult = false;
                win.Close();
            }
        }
    }
}