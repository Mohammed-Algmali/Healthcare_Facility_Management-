using MyClinicProject_VersionOne.View.HealthCareSystem.MedicalAdministration.PharmacyUnit;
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
    /// ViewModel شاشة عرض وإدارة الوصفات الطبية؛ يدير جلب البيانات، البحث الفوري، وفتح نوافذ الإنشاء والتفاصيل
    /// </summary>
    public class PrescriptionListViewModel : ViewModelBase
    {
        // خدمة الاتصال بمسارات الوصفات الطبية في خادم FastAPI
        private readonly PrescriptionService _prescriptionService = new PrescriptionService();

        // نسخة كاملة بالذاكرة لتسريع البحث المحلي بدون طلب السيرفر في كل مرة
        private List<PrescriptionTableResponseModel> _allPrescriptions = new();

        /// <summary>
        /// قائمة الوصفات الطبية الظاهرة في جدول DataGrid
        /// </summary>
        public ObservableCollection<PrescriptionTableResponseModel> PrescriptionsList { get; } = new();

        private string _searchText = string.Empty;
        /// <summary>
        /// نص البحث برقم الوصفة أو اسم المريض أو الطبيب؛ كل تغيير فيه يفلتر الجدول فوراً
        /// </summary>
        public string SearchText
        {
            get => _searchText;
            set { _searchText = value; OnPropertyChanged(); ApplyFilter(); } // تحديث النص ثم تنفيذ الفلترة
        }

        private int _totalCount;
        /// <summary>
        /// إجمالي عدد الوصفات الطبية المسجلة (يُعرض في البطاقة الإحصائية)
        /// </summary>
        public int TotalCount
        {
            get => _totalCount;
            set { _totalCount = value; OnPropertyChanged(); }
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

        // =====================================================================
        // الأوامر والمشيّد (Commands & Constructor)
        // =====================================================================
        /// <summary>أمر فتح نافذة إنشاء وصفة طبية جديدة</summary>
        public RelayCommand OpenCreatePrescriptionCommand { get; }

        /// <summary>أمر فتح نافذة تفاصيل الأدوية للوصفة المحددة</summary>
        public RelayCommand ViewDetailsCommand { get; }

        /// <summary>أمر إعادة تحميل الوصفات من السيرفر</summary>
        public RelayCommand RefreshCommand { get; }

        public PrescriptionListViewModel()
        {
            // ربط زر إضافة وصفة جديدة بدالة فتح نافذة الإنشاء
            OpenCreatePrescriptionCommand = new RelayCommand(_ => ExecuteOpenCreatePrescription());

            // ربط زر "التفاصيل" في صف الجدول بدالة عرض تفاصيل الأدوية
            ViewDetailsCommand = new RelayCommand(p => ExecuteViewDetails(p));

            // ربط زر التحديث بدالة جلب البيانات غير المتزامنة
            RefreshCommand = new RelayCommand(async _ => await LoadPrescriptionsAsync());

            // تحميل جميع الوصفات تلقائياً بمجرد فتح الشاشة
            _ = LoadPrescriptionsAsync();
        }

        // =====================================================================
        // دوال جلب البيانات، الفلترة، وفتح النوافذ
        // =====================================================================
        /// <summary>
        /// جلب جميع الوصفات الطبية مع تفاصيلها من FastAPI وتحديث الجدول
        /// </summary>
        public async Task LoadPrescriptionsAsync()
        {
            IsLoading = true; // تفعيل مؤشر التحميل
            var (ok, data, _) = await _prescriptionService.GetPrescriptionsTableAsync();
            IsLoading = false; // إيقاف مؤشر التحميل

            if (ok && data != null)
            {
                _allPrescriptions = data;              // حفظ النسخة الكاملة في الذاكرة
                TotalCount = _allPrescriptions.Count;  // تحديث عداد إجمالي الوصفات
                ApplyFilter();                         // عرض البيانات في الجدول
            }
        }

        /// <summary>
        /// تصفية الوصفات محلياً حسب رقم الوصفة أو اسم المريض أو اسم الطبيب
        /// </summary>
        private void ApplyFilter()
        {
            // تفريغ الجدول الظاهر قبل إعادة تعبئته بالنتائج المطابقة
            PrescriptionsList.Clear();

            var filtered = string.IsNullOrWhiteSpace(SearchText)
                ? _allPrescriptions // إذا كان البحث فارغاً أظهر جميع الوصفات
                : _allPrescriptions.Where(p =>
                    p.PrescriptionId.ToString().Contains(SearchText) ||
                    (p.PatientName?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (p.DoctorName?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false));

            // إضافة النتائج المطابقة إلى ObservableCollection لتظهر في DataGrid فوراً
            foreach (var item in filtered)
            {
                PrescriptionsList.Add(item);
            }
        }

        /// <summary>
        /// فتح نافذة إنشاء وصفة طبية جديدة كـ Dialog فوق النافذة الرئيسية
        /// </summary>
        private void ExecuteOpenCreatePrescription()
        {
            var vm = new CreatePrescriptionViewModel(
            new MedicineService(),
            new PrescriptionService(),

            //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
            ///




            visitId: 1); 
            // مرّر هنا رقم الزيارة الفعلي (أو 2 للتجربة)

            var win = new CreatePrescription
            {
                Owner = Application.Current.MainWindow,
                DataContext = vm
            };

            if (win.ShowDialog() == true  )
            {
                // تحديث جدول الوصفات بالوصفة الجديدة
                _ = LoadPrescriptionsAsync();
            }
        
        
        
        }

        /// <summary>
        /// فتح نافذة تفاصيل الأدوية الخاصة بالوصفة المحددة (بدون طلب سيرفر إضافي لأن الأدوية محمّلة داخل row.Items)
        /// </summary>
        private void ExecuteViewDetails(object? parameter)
        {
            // التأكد أن العنصر الممرر من الصف هو من نوع PrescriptionTableResponseModel
            if (parameter is PrescriptionTableResponseModel row)
            {
                var detailsWin = new PrescriptionDetailsView
                {
                    DataContext = row,                                   // تمرير بيانات الوصفة وأدويتها للنافذة
                    Owner = Application.Current.MainWindow,              // ربطها بالنافذة الرئيسية
                    WindowStartupLocation = WindowStartupLocation.CenterOwner // توسيطها في الشاشة
                };
                detailsWin.ShowDialog();
            }
        }
    }
}