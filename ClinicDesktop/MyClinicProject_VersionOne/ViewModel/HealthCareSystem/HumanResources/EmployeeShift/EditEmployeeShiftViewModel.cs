using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.HumanResources.EmployeeShift
{
    /// <summary>
    /// نموذج العرض (ViewModel) الخاص بنافذة تعديل مناوبة موظف موجودة مسبقاً.
    /// يدير ربط البيانات مع الواجهة (Data Binding)، التحقق من المدخلات، وتنفيذ أوامر الحفظ والإلغاء.
    /// </summary>
    public class EditEmployeeShiftViewModel : ViewModelBase
    {
        // خدمة الاتصال بالـ API أو قاعدة البيانات لإدارة المناوبات
        private readonly ShiftService _shiftService = new ShiftService();

        // المعرّف الفريد لسجل مناوبة الموظف الجاري تعديله
        private readonly int _employeeShiftId;

        #region البيانات التعريفية الثابتة (للقراءة فقط في الواجهة)

        /// <summary>
        /// اسم الموظف صاحب المناوبة
        /// </summary>
        public string EmployeeName { get; }

        /// <summary>
        /// التخصص أو المسمى الوظيفي للموظف
        /// </summary>
        public string Specialization { get; }

        #endregion

        #region الخصائص القابلة للتعديل (Bound Properties)

        private string _status = "Active";
        /// <summary>
        /// حالة المناوبة الحالية (نشطة أو ملغاة)
        /// </summary>
        public string Status
        {
            get => _status;
            set { _status = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// قائمة الحالات المتاحة للاختيار في القائمة المنسدلة (ComboBox)
        /// </summary>
        public ObservableCollection<string> StatusesList { get; } = new() { "Active", "Cancelled" };

        /// <summary>
        /// قائمة بجميع المناوبات المتوفرة في النظام للاختيار من بينها
        /// </summary>
        public ObservableCollection<ShiftResponseModel> ShiftsList { get; } = new();

        private int _selectedShiftId;
        /// <summary>
        /// معرّف المناوبة المختارة من القائمة
        /// </summary>
        public int SelectedShiftId
        {
            get => _selectedShiftId;
            set { _selectedShiftId = value; OnPropertyChanged(); }
        }

        private DateTime _effectiveFrom = DateTime.Today;
        /// <summary>
        /// تاريخ بداية سريان المناوبة
        /// </summary>
        public DateTime EffectiveFrom
        {
            get => _effectiveFrom;
            set { _effectiveFrom = value; OnPropertyChanged(); }
        }

        private DateTime? _effectiveTo;
        /// <summary>
        /// تاريخ نهاية سريان المناوبة (اختياري - يمكن أن يكون مفتوحاً)
        /// </summary>
        public DateTime? EffectiveTo
        {
            get => _effectiveTo;
            set { _effectiveTo = value; OnPropertyChanged(); }
        }

        private string? _notes;
        /// <summary>
        /// ملاحظات إضافية حول مناوبة الموظف
        /// </summary>
        public string? Notes
        {
            get => _notes;
            set { _notes = value; OnPropertyChanged(); }
        }

        #endregion

        #region أيام الأسبوع (CheckBoxes)

        private bool _isSat;
        /// <summary> يوم السبت </summary>
        public bool IsSat { get => _isSat; set { _isSat = value; OnPropertyChanged(); } }

        private bool _isSun;
        /// <summary> يوم الأحد </summary>
        public bool IsSun { get => _isSun; set { _isSun = value; OnPropertyChanged(); } }

        private bool _isMon;
        /// <summary> يوم الاثنين </summary>
        public bool IsMon { get => _isMon; set { _isMon = value; OnPropertyChanged(); } }

        private bool _isTue;
        /// <summary> يوم الثلاثاء </summary>
        public bool IsTue { get => _isTue; set { _isTue = value; OnPropertyChanged(); } }

        private bool _isWed;
        /// <summary> يوم الأربعاء </summary>
        public bool IsWed { get => _isWed; set { _isWed = value; OnPropertyChanged(); } }

        private bool _isThu;
        /// <summary> يوم الخميس </summary>
        public bool IsThu { get => _isThu; set { _isThu = value; OnPropertyChanged(); } }

        private bool _isFri;
        /// <summary> يوم الجمعة </summary>
        public bool IsFri { get => _isFri; set { _isFri = value; OnPropertyChanged(); } }

        #endregion

        #region الأوامر (Commands)

        /// <summary>
        /// أمر حفظ التعديلات وإرسالها للخادم
        /// </summary>
        public RelayCommand SaveCommand { get; }

        /// <summary>
        /// أمر إلغاء العملية وإغلاق النافذة
        /// </summary>
        public RelayCommand CancelCommand { get; }

        #endregion

        /// <summary>
        /// المُنشئ (Constructor): يستقبل بيانات المناوبة الحالية ويقوم بتهيئة الحقول والأوامر.
        /// </summary>
        /// <param name="shift">نموذج البيانات القادم من الشاشة السابقة</param>
        public EditEmployeeShiftViewModel(EmployeeShiftResponseModel shift)
        {
            // تعبئة البيانات الأساسية والتعريفية
            _employeeShiftId = shift.EmployeeShiftId;
            EmployeeName = shift.EmployeeName ?? "غير محدد";
            Specialization = shift.Specialization ?? "عام";
            SelectedShiftId = shift.ShiftId;
            Status = shift.Status ?? "Active";
            Notes = shift.Notes;

            // تحويل التواريخ النصية القادمة من النموذج إلى كائنات DateTime
            if (DateTime.TryParse(shift.EffectiveFrom, out var fromDate))
                EffectiveFrom = fromDate;

            if (DateTime.TryParse(shift.EffectiveTo, out var toDate))
                EffectiveTo = toDate;

            // تفعيل مربعات الاختيار (CheckBoxes) لأيام العمل المسجلة مسبقاً للموظف
            if (shift.WorkDays != null)
            {
                IsSat = shift.WorkDays.Contains("Sat");
                IsSun = shift.WorkDays.Contains("Sun");
                IsMon = shift.WorkDays.Contains("Mon");
                IsTue = shift.WorkDays.Contains("Tue");
                IsWed = shift.WorkDays.Contains("Wed");
                IsThu = shift.WorkDays.Contains("Thu");
                IsFri = shift.WorkDays.Contains("Fri");
            }

            // ربط الأوامر بالدوال التنفيذية وتمرير كائن النافذة (Window) كمعامل
            SaveCommand = new RelayCommand(async (win) => await ExecuteSaveAsync(win));
            CancelCommand = new RelayCommand((win) => ExecuteCancel(win));

            // تحميل قائمة المناوبات المتاحة بشكل غير متزامن دون حجب واجهة المستخدم
            _ = LoadShiftsAsync();
        }

        /// <summary>
        /// جلب جميع المناوبات المتاحة من الخدمة وتعبئة القائمة المنسدلة.
        /// </summary>
        private async Task LoadShiftsAsync()
        {
            var (ok, data, _) = await _shiftService.GetAllShiftsAsync();
            if (ok && data != null)
            {
                ShiftsList.Clear();
                foreach (var s in data)
                {
                    ShiftsList.Add(s);
                }
            }
        }

        /// <summary>
        /// التحقق من صحة المدخلات، تجميع البيانات، وإرسال طلب التحديث.
        /// </summary>
        /// <param name="windowObj">مرجع للنافذة الحالية لإغلاقها عند نجاح العملية</param>
        private async Task ExecuteSaveAsync(object? windowObj)
        {
            // 1. تجميع أيام العمل التي تم تحديدها في قائمة نصية
            var days = new List<string>();
            if (IsSat) days.Add("Sat");
            if (IsSun) days.Add("Sun");
            if (IsMon) days.Add("Mon");
            if (IsTue) days.Add("Tue");
            if (IsWed) days.Add("Wed");
            if (IsThu) days.Add("Thu");
            if (IsFri) days.Add("Fri");

            // 2. التحقق من اختيار يوم عمل واحد على الأقل
            if (days.Count == 0)
            {
                MessageBox.Show("يرجى اختيار يوم عمل واحد على الأقل للموظف.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 3. تجهيز نموذج الطلب (Request Model) بصيغة متوافقة مع الـ API
            var request = new EmployeeShiftUpdateRequestModel
            {
                ShiftId = SelectedShiftId,
                WorkDays = days,
                EffectiveFrom = EffectiveFrom.ToString("yyyy-MM-dd"),
                EffectiveTo = EffectiveTo?.ToString("yyyy-MM-dd"),
                Status = Status,
                Notes = Notes
            };

            // 4. إرسال طلب التحديث وانتظار النتيجة
            var (ok, data, error) = await _shiftService.UpdateEmployeeShiftAsync(_employeeShiftId, request);

            // 5. معالجة الاستجابة وإبلاغ المستخدم
            if (ok)
            {
                MessageBox.Show("تم تحديث بيانات المناوبة بنجاح!", "نجاح العملية", MessageBoxButton.OK, MessageBoxImage.Information);

                // إغلاق النافذة وإرجاع نتيجة إيجابية (true) لتحديث الشاشة الرئيسية
                if (windowObj is Window win)
                {
                    win.DialogResult = true;
                    win.Close();
                }
            }
            else
            {
                MessageBox.Show($"فشل التحديث:\n{error}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// إلغاء التعديلات وإغلاق النافذة مع إرجاع قيمة (false).
        /// </summary>
        /// <param name="windowObj">مرجع للنافذة الحالية</param>
        private void ExecuteCancel(object? windowObj)
        {
            if (windowObj is Window win)
            {
                win.DialogResult = false;
                win.Close();
            }
        }
    }
}