using System;
using System.Collections.Generic;

using System.Threading.Tasks;
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.MedicalAdministration.PharmacyUnit.Medicen
{
    /// <summary>
    /// ViewModel نافذة إضافة دواء جديد؛ يدير التحقق من المدخلات، إرسالها لـ FastAPI، وإرجاع الدواء المضاف للجدول
    /// </summary>
    public class CreateMedicineViewMode : ViewModelBase
    {
        // خدمة الاتصال بمسارات الأدوية في خادم FastAPI
        private readonly MedicineService _medicineService = new MedicineService();

        /// <summary>
        /// دالة استدعاء لإغلاق نافذة الإضافة مع إرجاع true لـ ShowDialog() عند نجاح الحفظ
        /// </summary>
        public Action? CloseWithSuccess { get; set; }

        /// <summary>
        /// يحفظ الدواء الجديد العائد من السيرفر لإضافته للجدول محلياً بدون إعادة تحميل
        /// </summary>
        public MedicineResponseModel? CreatedMedicine { get; private set; }

        /// <summary>
        /// خيارات جاهزة للشكل الصيدلاني (لتعبئة ComboBox في الواجهة)
        /// </summary>
        public List<string> DosageFormsList { get; } = new()
        {
            "أقراص (Tablets)",
            "كبسولات (Capsules)",
            "شراب (Syrup)",
            "حقن (Injection)",
            "مرهم / كريم (Ointment)",
            "قطرة (Drops)"
        };

        // =====================================================================
        // خصائص الحقول المرتبطة بواجهة الإضافة
        // =====================================================================
        private string _name = string.Empty;
        /// <summary>
        /// اسم الدواء (حقل إلزامي)
        /// </summary>
        public string Name
        {
            get => _name;
            set { _name = value; OnPropertyChanged(); }
        }

        private string? _strangth;
        /// <summary>
        /// تركيز المادة الفعالة (مثل: 500mg أو 250mg/5ml)
        /// </summary>
        public string? Strangth
        {
            get => _strangth;
            set { _strangth = value; OnPropertyChanged(); }
        }

        private string? _dosageFrom;
        /// <summary>
        /// الشكل الصيدلاني المختار للدواء
        /// </summary>
        public string? DosageFrom
        {
            get => _dosageFrom;
            set { _dosageFrom = value; OnPropertyChanged(); }
        }

        private bool _isLoading;
        /// <summary>
        /// مؤشر حالة التحميل أثناء إرسال الطلب للخادم
        /// </summary>
        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(); }
        }

        // =====================================================================
        // الأوامر والمشيّد (Commands & Constructor)
        // =====================================================================
        /// <summary>أمر حفظ الدواء الجديد</summary>
        public RelayCommand SaveMedicineCommand { get; }

        /// <summary>أمر تفريغ الحقول وإلغاء الإدخال</summary>
        public RelayCommand ResetCommand { get; }

        public CreateMedicineViewMode()
        {
            // ربط زر الحفظ بدالة الإرسال غير المتزامنة
            SaveMedicineCommand = new RelayCommand(async _ => await ExecuteSaveAsync());

            // ربط زر الإلغاء/التفريغ بدالة مسح الحقول
            ResetCommand = new RelayCommand(_ => ExecuteReset());
        }

        // =====================================================================
        // دوال الحفظ والتفريغ
        // =====================================================================
        /// <summary>
        /// التحقق من إدخال اسم الدواء ثم إرسال الطلب إلى السيرفر
        /// </summary>
        private async Task ExecuteSaveAsync()
        {
            // التأكد من عدم ترك اسم الدواء فارغاً قبل الإرسال
            if (string.IsNullOrWhiteSpace(Name))
            {
                MessageBox.Show("يرجى إدخال اسم الدواء أولاً.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            IsLoading = true; // تفعيل مؤشر التحميل

            // تجهيز كائن الإرسال مع تنظيف المسافات الزائدة وتحويل الفارغ إلى null
            var model = new MedicineCreateModel
            {
                Name = Name.Trim(),
                Strangth = string.IsNullOrWhiteSpace(Strangth) ? null : Strangth.Trim(),
                DosageFrom = string.IsNullOrWhiteSpace(DosageFrom) ? null : DosageFrom.Trim()
            };

            // إرسال طلب POST إلى السيرفر واستلام النتيجة
            var (success, data, error) = await _medicineService.CreateMedicineAsync(model);
            IsLoading = false; // إيقاف مؤشر التحميل

            if (success && data != null)
            {
                CreatedMedicine = data; // حفظ الدواء العائد من السيرفر لإضافته للجدول محلياً
                MessageBox.Show("تمت إضافة الدواء بنجاح!", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);
                ExecuteReset();             // تفريغ الحقول
                CloseWithSuccess?.Invoke(); // إغلاق النافذة وإرجاع true
            }
            else
            {
                // إظهار رسالة الخطأ القادمة من السيرفر
                MessageBox.Show($"فشل إضافة الدواء:\n{error}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// تفريغ كافة حقول الإدخال وإعادتها فارغة
        /// </summary>
        private void ExecuteReset()
        {
            Name = string.Empty;
            Strangth = string.Empty;
            DosageFrom = string.Empty;
        }
    }
}
