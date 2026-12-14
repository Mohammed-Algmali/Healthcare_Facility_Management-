using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.MedicalAdministration.PharmacyUnit.Medicen
{
    public class EditMedicineViewModel : ViewModelBase
    {
        // خدمة الاتصال بالخادم لتنفيذ طلب التعديل
        private readonly MedicineService _medicineService = new MedicineService();

        /// <summary>
        /// دالة استدعاء لإغلاق نافذة التعديل مع إرجاع true عند نجاح الحفظ
        /// </summary>
        public Action? CloseWithSuccess { get; set; }

        /// <summary>
        /// يحفظ كائن الدواء المحدث بعد نجاح التعديل لتحديث الصف في الجدول محلياً
        /// </summary>
        public MedicineResponseModel? UpdatedMedicine { get; private set; }

        /// <summary>
        /// الرقم التعريفي للدواء المراد تعديله (يُرسل في رابط الـ PUT)
        /// </summary>
        public int MedicenId { get; private set; }

        /// <summary>
        /// خيارات جاهزة للشكل الصيدلاني (لتعبئة ComboBox)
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
        // خصائص الحقول المرتبطة بواجهة التعديل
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
        /// تركيز المادة الفعالة (مثل: 500mg)
        /// </summary>
        public string? Strangth
        {
            get => _strangth;
            set { _strangth = value; OnPropertyChanged(); }
        }

        private string? _dosageFrom;
        /// <summary>
        /// الشكل الصيدلاني للدواء
        /// </summary>
        public string? DosageFrom
        {
            get => _dosageFrom;
            set { _dosageFrom = value; OnPropertyChanged(); }
        }

        private bool _isLoading;
        /// <summary>
        /// مؤشر حالة التحميل أثناء إرسال طلب التعديل للخادم
        /// </summary>
        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(); }
        }

        // أمر حفظ التعديلات
        public RelayCommand SaveMedicineCommand { get; }

        public Action? CloseCancel { get; set; }
        public RelayCommand CancelCommand { get; }

        public EditMedicineViewModel()
        {
            // ربط زر الحفظ بدالة تنفيذ التعديل
            SaveMedicineCommand = new RelayCommand(async _ => await ExecuteUpdateAsync());


            CancelCommand = new RelayCommand(_ => CloseCancel?.Invoke());
        }


        /// <summary>
        /// تعبئة حقول نافذة التعديل ببيانات الدواء المختار من الجدول
        /// </summary>
        public void LoadMedicineData(MedicineResponseModel medicine)
        {
            MedicenId = medicine.MedicenId;
            Name = medicine.Name;
            Strangth = medicine.Strangth;
            DosageFrom = medicine.DosageFrom;
        }

        /// <summary>
        /// التحقق من المدخلات وإرسال طلب PUT لتحديث بيانات الدواء في السيرفر
        /// </summary>
        private async Task ExecuteUpdateAsync()
        {
            // التأكد من عدم ترك اسم الدواء فارغاً
            if (string.IsNullOrWhiteSpace(Name))
            {
                MessageBox.Show("يرجى إدخال اسم الدواء أولاً.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            IsLoading = true;

            // تجهيز كائن التعديل بالحقول المطلوبة فقط
            var model = new MedicineUpdateModel
            {
                Name = Name.Trim(),
                Strangth = string.IsNullOrWhiteSpace(Strangth) ? null : Strangth.Trim(),
                DosageFrom = string.IsNullOrWhiteSpace(DosageFrom) ? null : DosageFrom.Trim()
            };

            // إرسال التعديل للسيرفر مع تمرير رقم الدواء في الرابط
            var (success, data, error) = await _medicineService.UpdateMedicineAsync(MedicenId, model);
            IsLoading = false;

            if (success && data != null)
            {
                UpdatedMedicine = data; // حفظ النتيجة المحدثة لتحديث الجدول محلياً
                MessageBox.Show("تم تعديل بيانات الدواء بنجاح!", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);
                CloseWithSuccess?.Invoke(); // إغلاق النافذة وإرجاع true
            }
            else
            {
                MessageBox.Show($"فشل تعديل الدواء:\n{error}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}