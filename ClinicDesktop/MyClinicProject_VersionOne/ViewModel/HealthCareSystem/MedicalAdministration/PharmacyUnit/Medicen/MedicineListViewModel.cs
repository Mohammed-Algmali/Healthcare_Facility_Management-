using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.MedicalAdministration.PharmacyUnit.Medicen
{
    public class MedicineListViewModel : ViewModelBase
    {
        private readonly MedicineService _medicineService = new MedicineService();

        // نسخة كاملة في الذاكرة لتسريع البحث المحلي بدون طلبات متكررة للسيرفر
        private List<MedicineResponseModel> _allMedicines = new();

        /// <summary>
        /// قائمة الأدوية المعروضة في جدول DataGrid
        /// </summary>
        public ObservableCollection<MedicineResponseModel> MedicinesList { get; } = new();


        // قائمة الفلترة المرتبطة بالـ ComboBox
        public ObservableCollection<string> DosageFormFilters { get; } = new() { "الكل" };

        private string _selectedDosageFilter = "الكل";
        public string SelectedDosageFilter
        {
            get => _selectedDosageFilter;
            set { _selectedDosageFilter = value; OnPropertyChanged(); ApplyFilter(); }
        }

        private string _searchText = string.Empty;
        /// <summary>
        /// نص البحث؛ كل تغيير فيه يفلتر الجدول فوراً
        /// </summary>
        public string SearchText
        {
            get => _searchText;
            set
            {
                _searchText = value;
                OnPropertyChanged();
                ApplyFilter(); // تنفيذ التصفية بمجرد الكتابة
            }
        }

        private bool _isLoading;
        /// <summary>
        /// مؤشر حالة التحميل أثناء جلب البيانات من السيرفر
        /// </summary>
        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(); }
        }

        // أمر تحديث القائمة يدوياً
        public RelayCommand RefreshCommand { get; }


        public RelayCommand EditMedicineCommand { get; }
        public RelayCommand OpenAddMedicineCommand { get; }

        public MedicineListViewModel()
        {
            RefreshCommand = new RelayCommand(async _ => await LoadMedicinesAsync());


            // أمر فتح نافذة إضافة دواء جديد وإضافته للجدول محلياً عند نجاح الحفظ
            OpenAddMedicineCommand = new RelayCommand(_ =>
            {
                // 1. إنشاء ViewModel الإضافة ونافذة الإضافة
                var vm = new CreateMedicineViewMode();
                var win = new CreateMedicineView();

                // 2. ربط دالة الإغلاق بإرجاع true لـ ShowDialog() عند نجاح الحفظ، وإسناد الـ DataContext
                vm.CloseWithSuccess = () => win.DialogResult = true;
                win.DataContext = vm;

                // 3. فتح النافذة وانتظار إغلاقها؛ إذا تم الحفظ بنجاح أضف الدواء الجديد محلياً
                if (win.ShowDialog() == true && vm.CreatedMedicine != null)
                {
                    // إدراج الدواء الجديد في أول القائمة المحفوظة بالذاكرة بدون طلب السيرفر
                    _allMedicines.Insert(0, vm.CreatedMedicine);

                    // إعادة حساب عدادات بطاقات الإحصائيات الأربع
                 

                    // إضافة الشكل الصيدلاني إلى قائمة الفلتر إذا كان جديداً
                    if (!string.IsNullOrWhiteSpace(vm.CreatedMedicine.DosageFrom) &&
                        !DosageFormFilters.Contains(vm.CreatedMedicine.DosageFrom))
                    {
                        DosageFormFilters.Add(vm.CreatedMedicine.DosageFrom);
                    }

                    // تحديث الجدول الظاهر في الشاشة فوراً
                    ApplyFilter();
                }
            });



            // أمر فتح نافذة تعديل الدواء عند النقر على زر "تعديل" في صف الجدول
            EditMedicineCommand = new RelayCommand(p =>
            {
                // التأكد أن العنصر الممرر من الصف هو من نوع MedicineResponseModel
                if (p is MedicineResponseModel row)
                {
                    // 1. إنشاء ViewModel التعديل وتعبئته ببيانات الدواء المختار
                    var editVm = new EditMedicineViewModel();
                    editVm.LoadMedicineData(row);

                    // 2. إنشاء نافذة التعديل وربطها بدالة الإغلاق والـ DataContext
                    var editWin = new EditMedicineView();
                    editVm.CloseWithSuccess = () => editWin.DialogResult = true; // يُرجع true عند نجاح الحفظ
                    editVm.CloseCancel = () => editWin.DialogResult = false;
                    editWin.DataContext = editVm;

                    // 3. فتح النافذة وانتظار إغلاقها؛ إذا نجح التعديل حدّث الجدول محلياً بدون طلب السيرفر
                    if (editWin.ShowDialog() == true && editVm.UpdatedMedicine != null)
                    {
                        // البحث عن موقع الدواء القديم في القائمة واستبداله بالبيانات المحدثة
                        int index = _allMedicines.FindIndex(m => m.MedicenId == editVm.UpdatedMedicine.MedicenId);
                        if (index >= 0) _allMedicines[index] = editVm.UpdatedMedicine;

                        // إعادة حساب عدادات البطاقات وتحديث الجدول الظاهر في الشاشة
                    
                        ApplyFilter();
                    }
                }
            });

            // تحميل جميع الأدوية تلقائياً بمجرد فتح الشاشة
            _ = LoadMedicinesAsync();
        }

        /// <summary>
        /// جلب جميع الأدوية من FastAPI وتحديث الجدول
        /// </summary>
        public async Task LoadMedicinesAsync()
        {
            IsLoading = true;
            var (ok, data, _) = await _medicineService.GetAllMedicinesAsync();
            if (ok && data != null)
            {
                _allMedicines = data;
                // تفريغ قائمة فلتر الأشكال الصيدلانية القديمة قبل إعادة تعبئتها
                DosageFormFilters.Clear();

                // إضافة خيار "الكل" كأول عنصر افتراضي في القائمة المنسدلة
                DosageFormFilters.Add("الكل");

                // استخراج الأشكال الصيدلانية غير الفارغة بدون تكرار وإضافتها للفلتر
                foreach (var form in data.Select(m => m.DosageFrom).Where(f => !string.IsNullOrWhiteSpace(f)).Distinct())
                {
                    DosageFormFilters.Add(form!);
                }

                // تحديد خيار "الكل" تلقائياً عند فتح الشاشة
                SelectedDosageFilter = "الكل";

                // عرض جميع الأدوية في الجدول وتطبيق الفلترة
                ApplyFilter();
            };
        }

        /// <summary>
        /// تصفية الأدوية محلياً حسب الاسم أو الشكل الصيدلاني
        /// </summary>
        private void ApplyFilter()
        {
            MedicinesList.Clear();

            // تصفية قائمة الأدوية في الذاكرة بناءً على شرطين معاً (البحث النصي + الشكل الصيدلاني)
            var filtered = _allMedicines.Where(m =>
                // الشرط الأول: إذا كان مربع البحث فارغاً أظهر الكل، وإلا ابحث عن النص داخل اسم الدواء (بدون حساسية لحالة الأحرف)
                (string.IsNullOrWhiteSpace(SearchText) ||
                 (m.Name?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false)) &&
                // الشرط الثاني: إذا كان الفلتر فارغاً أو "الكل" أظهر الكل، وإلا طابق الشكل الصيدلاني المختار
                (string.IsNullOrEmpty(SelectedDosageFilter) || SelectedDosageFilter == "الكل" ||
                 m.DosageFrom == SelectedDosageFilter));

            foreach (var item in filtered)
            {
                MedicinesList.Add(item);
            }
        }
    }
}
