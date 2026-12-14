using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.MedicalAdministration.PharmacyUnit.Prescription
{
    /// <summary>
    /// نموذج العرض (ViewModel) الخاص بنافذة إنشاء وصفة طبية جديدة.
    /// يعمل بنمط MVVM نقي بدون أي كود في الخلفية (Code-Behind)،
    /// ويرتبط مباشرة برقم الزيارة الممرَّر من شاشة الملف الطبي.
    /// </summary>
    /// <summary>
    /// نموذج العرض (ViewModel) الخاص بنافذة إنشاء وصفة طبية جديدة.
    /// يتيح البحث الفوري عن الأدوية، وإدراجها في جدول الوصفة، ثم إرسالها مع رقم الزيارة إلى خادم FastAPI
    /// بنمط MVVM نقي دون الحاجة لأي كود في الخلفية (Code-Behind).
    /// </summary>
    public class CreatePrescriptionViewModel : ViewModelBase
    {
        #region الخدمات والحقول الخاصة

        /// <summary>
        /// خدمة جلب بيانات الأدوية من الخادم.
        /// </summary>
        private readonly MedicineService _medicineService;

        /// <summary>
        /// خدمة إرسال وحفظ الوصفات الطبية في الخادم.
        /// </summary>
        private readonly PrescriptionService _prescriptionService;

        /// <summary>
        /// علم مؤقت لمنع إعادة فتح قائمة البحث عند تعيين اسم الدواء برمجياً بعد الاختيار.
        /// </summary>
        private bool _isSelectingMedicine;

        /// <summary>
        /// رقم الزيارة الطبية المرتبطة بهذه الوصفة (Visit_is).
        /// </summary>
        public int VisitId { get; }

        #endregion

        #region القوائم المنسدلة والبيانات الأساسية

        /// <summary>
        /// قائمة جميع الأدوية المتوفرة المجلوبة من الخادم (المصدر الأساسي للبحث).
        /// </summary>
        public ObservableCollection<MedicineResponseModel> MedicinesList { get; set; } = new();

        /// <summary>
        /// قائمة الأدوية المطابقة لنص البحث لعرضها في القائمة المنبثقة.
        /// </summary>
        public ObservableCollection<MedicineResponseModel> FilteredMedicines { get; set; } = new();

        /// <summary>
        /// قائمة خيارات التكرار اليومي الجاهزة.
        /// </summary>
        public ObservableCollection<string> FrequenciesList { get; } = new()
        {
            "مرة واحدة يومياً",
            "مرتين يومياً",
            "كل 8 ساعات",
            "كل 12 ساعة",
            "عند اللزوم"
        };

        /// <summary>
        /// قائمة تعليمات الاستخدام الجاهزة.
        /// </summary>
        public ObservableCollection<string> InstructionsList { get; } = new()
        {
            "بعد الأكل",
            "قبل الأكل",
            "مع الأكل",
            "قبل النوم"
        };

        /// <summary>
        /// قائمة الأدوية المدرجة حالياً في جدول الوصفة قبل الحفظ.
        /// </summary>
        public ObservableCollection<PrescriptionItemCreateModel> PrescriptionItems { get; set; } = new();

        #endregion

        #region الخصائص المرتبطة بالواجهة (Bindings)

        private string _medicineSearchText = string.Empty;
        /// <summary>
        /// نص البحث الذي يكتبه الطبيب للبحث عن الدواء بالاسم أو التركيز.
        /// </summary>
        public string MedicineSearchText
        {
            get => _medicineSearchText;
            set
            {
                _medicineSearchText = value;
                OnPropertyChanged();

                // تصفية النتائج فقط عندما يكتب المستخدم بنفسه
                if (!_isSelectingMedicine)
                {
                    FilterMedicines();
                }
            }
        }

        private bool _isMedicineDropdownOpen;
        /// <summary>
        /// يتحكم في إظهار أو إخفاء قائمة نتائج البحث المنبثقة.
        /// </summary>
        public bool IsMedicineDropdownOpen
        {
            get => _isMedicineDropdownOpen;
            set { _isMedicineDropdownOpen = value; OnPropertyChanged(); }
        }

        private MedicineResponseModel? _selectedMedicine;
        /// <summary>
        /// الدواء المختار حالياً من نتائج البحث (نأخذ منه Medicen_id عند الإدراج).
        /// </summary>
        public MedicineResponseModel? SelectedMedicine
        {
            get => _selectedMedicine;
            set
            {
                _selectedMedicine = value;
                OnPropertyChanged();

                if (value != null)
                {
                    // تحديث مربع البحث باسم الدواء المختار دون إعادة فتح القائمة المنبثقة
                    _isSelectingMedicine = true;
                    MedicineSearchText = value.Name;
                    _isSelectingMedicine = false;

                    IsMedicineDropdownOpen = false;

                    // تعبئة التركيز تلقائياً إذا كان مسجلاً في بيانات الدواء
                    if (!string.IsNullOrWhiteSpace(value.Strangth))
                    {
                        DosageValue = value.Strangth;
                    }
                }
            }
        }

        private string _dosageValue = "500";
        /// <summary>
        /// قيمة التركيز أو الجرعة المدخلة.
        /// </summary>
        public string DosageValue
        {
            get => _dosageValue;
            set { _dosageValue = value; OnPropertyChanged(); }
        }

        private string _dosageUnit = "mg";
        /// <summary>
        /// وحدة القياس للجرعة (مثل mg أو ml).
        /// </summary>
        public string DosageUnit
        {
            get => _dosageUnit;
            set { _dosageUnit = value; OnPropertyChanged(); }
        }

        private string _selectedFrequency = "مرة واحدة يومياً";
        /// <summary>
        /// التكرار المختار لتناول الدواء.
        /// </summary>
        public string SelectedFrequency
        {
            get => _selectedFrequency;
            set { _selectedFrequency = value; OnPropertyChanged(); }
        }

        private string _durationValue = "7";
        /// <summary>
        /// مدة العلاج الرقمية.
        /// </summary>
        public string DurationValue
        {
            get => _durationValue;
            set { _durationValue = value; OnPropertyChanged(); }
        }

        private string _durationUnit = "أيام";
        /// <summary>
        /// وحدة مدة العلاج (أيام / أسابيع).
        /// </summary>
        public string DurationUnit
        {
            get => _durationUnit;
            set { _durationUnit = value; OnPropertyChanged(); }
        }

        private string _selectedInstruction = "بعد الأكل";
        /// <summary>
        /// إرشادات الاستخدام المختارة.
        /// </summary>
        public string SelectedInstruction
        {
            get => _selectedInstruction;
            set { _selectedInstruction = value; OnPropertyChanged(); }
        }

        private string _prescriptionNote = string.Empty;
        /// <summary>
        /// الملاحظات والتوصيات العامة للصيدلي أو المريض.
        /// </summary>
        public string PrescriptionNote
        {
            get => _prescriptionNote;
            set { _prescriptionNote = value; OnPropertyChanged(); }
        }

        private bool _isLoading;
        /// <summary>
        /// مؤشر حالة التحميل أو الإرسال للخادم (يعطل زر الحفظ أثناء التنفيذ).
        /// </summary>
        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(); }
        }

        #endregion

        #region الأوامر (Commands)

        /// <summary>
        /// أمر إضافة الدواء المحدد إلى جدول الوصفة.
        /// </summary>
        public RelayCommand AddItemCommand { get; }

        /// <summary>
        /// أمر حذف دواء محدد من جدول الوصفة.
        /// </summary>
        public RelayCommand RemoveItemCommand { get; }

        /// <summary>
        /// أمر حفظ الوصفة الطبية وإرسالها للخادم ثم إغلاق النافذة.
        /// </summary>
        public RelayCommand SaveCommand { get; }

        /// <summary>
        /// أمر إلغاء العملية وإغلاق النافذة بدون كود في الخلفية.
        /// </summary>
        public RelayCommand CancelCommand { get; }

        #endregion

        #region المُنشئ والدوال

        /// <summary>
        /// المُنشئ الأساسي: يستقبل الخدمات ورقم الزيارة مباشرة من شاشة الملف الطبي ويحمّل قائمة الأدوية.
        /// </summary>
        public CreatePrescriptionViewModel(
            MedicineService medicineService,
            PrescriptionService prescriptionService,
            int visitId)
        {
            _medicineService = medicineService;
            _prescriptionService = prescriptionService;
            VisitId = visitId;

            // تهيئة الأوامر المرتبطة بأزرار الواجهة
            AddItemCommand = new RelayCommand(_ => ExecuteAddItem());
            RemoveItemCommand = new RelayCommand(param => ExecuteRemoveItem(param));
            SaveCommand = new RelayCommand(async param => await ExecuteSaveAsync(param), _ => !IsLoading);
            CancelCommand = new RelayCommand(param => CloseWindow(param, false));

            // جلب قائمة الأدوية تلقائياً بمجرد تهيئة النافذة
            _ = LoadMedicinesAsync();
        }

        /// <summary>
        /// جلب قائمة الأدوية المتوفرة من الخادم وتخزينها في MedicinesList للبحث السريع.
        /// </summary>
        public async Task LoadMedicinesAsync()
        {
            IsLoading = true;
            try
            {
                var (success, data, error) = await _medicineService.GetAllMedicinesAsync();
                if (success && data != null)
                {
                    MedicinesList.Clear();
                    foreach (var med in data)
                    {
                        MedicinesList.Add(med);
                    }
                }
                else if (!string.IsNullOrWhiteSpace(error))
                {
                    MessageBox.Show(error, "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// تصفية الأدوية تلقائياً أثناء كتابة الطبيب في مربع البحث بالاسم أو التركيز.
        /// </summary>
        private void FilterMedicines()
        {
            FilteredMedicines.Clear();

            // إغلاق القائمة إذا كان مربع البحث فارغاً
            if (string.IsNullOrWhiteSpace(MedicineSearchText))
            {
                IsMedicineDropdownOpen = false;
                return;
            }

            var query = MedicineSearchText.Trim();
            foreach (var med in MedicinesList)
            {
                if ((!string.IsNullOrEmpty(med.Name) && med.Name.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(med.Strangth) && med.Strangth.Contains(query, StringComparison.OrdinalIgnoreCase)))
                {
                    FilteredMedicines.Add(med);
                }
            }

            // إظهار القائمة فقط إذا وُجدت نتائج مطابقة
            IsMedicineDropdownOpen = FilteredMedicines.Count > 0;
        }

        /// <summary>
        /// التحقق من المدخلات وإدراج الدواء المختار داخل جدول الوصفة.
        /// </summary>
        private void ExecuteAddItem()
        {
            if (SelectedMedicine == null)
            {
                MessageBox.Show("يرجى اختيار الدواء من نتائج البحث أولاً.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(DosageValue) || string.IsNullOrWhiteSpace(DurationValue))
            {
                MessageBox.Show("يرجى إدخال الجرعة ومدة العلاج.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // إضافة الدواء إلى قائمة العناصر المعروضة في الجدول
            PrescriptionItems.Add(new PrescriptionItemCreateModel
            {
                MedicenId = SelectedMedicine.MedicenId, // يرسل كـ int مطابق للـ Schema
                MedicineName = SelectedMedicine.Name,   // للعرض في الجدول فقط ([JsonIgnore])
                Dosage = $"{DosageValue} {DosageUnit}".Trim(),
                Frequncy = SelectedFrequency,
                Duration = $"{DurationValue} {DurationUnit}".Trim(),
                Instruction = SelectedInstruction
            });

            // تفريغ الاختيار ومربع البحث لتسهيل إضافة دواء آخر
            SelectedMedicine = null;
            _isSelectingMedicine = true;
            MedicineSearchText = string.Empty;
            _isSelectingMedicine = false;
            IsMedicineDropdownOpen = false;
        }

        /// <summary>
        /// حذف عنصر دواء محدد من جدول الوصفة.
        /// </summary>
        private void ExecuteRemoveItem(object? parameter)
        {
            if (parameter is PrescriptionItemCreateModel item)
            {
                PrescriptionItems.Remove(item);
            }
        }

        /// <summary>
        /// إرسال الوصفة الطبية مع جميع أدويتها إلى خادم FastAPI وإغلاق النافذة عند النجاح.
        /// </summary>
        private async Task ExecuteSaveAsync(object? parameter)
        {
            if (VisitId <= 0)
            {
                MessageBox.Show("رقم الزيارة غير محدد. يرجى اختيار زيارة صالحة من الملف الطبي.", "خطأ", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!PrescriptionItems.Any())
            {
                MessageBox.Show("يرجى إدراج دواء واحد على الأقل في الوصفة.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            IsLoading = true;
            try
            {
                // تجهيز نموذج الإرسال المتوافق مع FastAPI
                var model = new PrescriptionCreateModel
                {
                    VisitIs = VisitId,
                    PrescriptionNote = string.IsNullOrWhiteSpace(PrescriptionNote)
                        ? "لا توجد ملاحظات"
                        : PrescriptionNote.Trim(),
                    Items = PrescriptionItems.ToList()
                };

                var (success, _, error) = await _prescriptionService.CreatePrescriptionAsync(model);
                if (success)
                {
                    MessageBox.Show("تم حفظ الوصفة الطبية بنجاح.", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);
                    CloseWindow(parameter, true);
                }
                else
                {
                    MessageBox.Show(error ?? "تعذر حفظ الوصفة الطبية.", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// دالة مساعدة لإغلاق النافذة عبر CommandParameter بدون كتابة أي كود في ملف .xaml.cs.
        /// </summary>
        private static void CloseWindow(object? parameter, bool dialogResult)
        {
            if (parameter is Window window)
            {
                window.DialogResult = dialogResult;
                window.Close();
            }
        }

        #endregion
    }
}