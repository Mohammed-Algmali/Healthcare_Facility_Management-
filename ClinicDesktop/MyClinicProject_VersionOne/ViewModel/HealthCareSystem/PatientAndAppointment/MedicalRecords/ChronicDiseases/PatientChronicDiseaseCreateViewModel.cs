using System;

using System.Collections.ObjectModel;
using System.Globalization;

using System.Threading.Tasks;
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.PatientAndAppointment.MedicalRecords.ChronicDiseases
{

    public class PatientChronicDiseaseCreateViewModel : ViewModelBase
    {
        // السيرفس المسؤول عن جلب الأمراض والحالات وإرسال طلب الحفظ.
        private readonly ChronicDiseaseListService _chronicDiseaseService;

        // بيانات المرض الذي سيُضاف إلى الملف الطبي للمريض المحدد.
        public PatientChronicDiseaseCreateModel NewDisease { get; set; }

        // التاريخ الذي يختاره المستخدم من التقويم.
        public DateTime? DiagnosedDate { get; set; }

        // قائمة الأمراض التي يختار منها المستخدم اسم المرض المزمن.
        public ObservableCollection<ChronicDiseaseListModel> ChronicDiseases { get; set; }

        // قائمة الحالات القادمة من FastAPI. الاختيار منها يُحفظ في NewDisease.Status.
        public ObservableCollection<string> StatusOptions { get; } =
            new ObservableCollection<string>();

        // الأمر الذي ينفذه زر الحفظ في الواجهة.
        public RelayCommand SaveCommand { get; }

        // تستقبل الواجهة هذا الحدث لإغلاق النافذة بعد نجاح الحفظ.
        public event Action? RequestClose;

        public PatientChronicDiseaseCreateViewModel(long medicalFileId)
        {
            _chronicDiseaseService = new ChronicDiseaseListService();

            // نحتفظ برقم الملف المفتوح حتى يُسجَّل المرض للمريض الصحيح.
            NewDisease = new PatientChronicDiseaseCreateModel
            {
                MedicalFileId = medicalFileId
            };

            // تجهيز قائمة الأمراض قبل تحميل بياناتها.
            ChronicDiseases = new ObservableCollection<ChronicDiseaseListModel>();

            // ربط زر الحفظ بدالة تسجيل المرض.
            SaveCommand = new RelayCommand(
                executeAsync: async _ => await SaveDiseaseAsync()
            );

            // عند فتح النافذة نحمّل أسماء الأمراض وخيارات الحالة.
            _ = LoadChronicDiseasesAsync();
            _ = LoadStatusOptionsAsync();
        }

        // جلب الأمراض المزمنة المسجلة في النظام وتعبئة قائمة اختيار المرض.
        private async Task LoadChronicDiseasesAsync()
        {
            var (success, data, errorMessage) =
                await _chronicDiseaseService.GetChronicDiseasesAsync();

            if (success && data != null)
            {
                // تفريغ القائمة يمنع تكرار العناصر عند إعادة التحميل.
                ChronicDiseases.Clear();

                foreach (var disease in data)
                {
                    ChronicDiseases.Add(disease);
                }
            }
            else
            {
                MessageBox.Show(
                    string.IsNullOrWhiteSpace(errorMessage)
                        ? "تعذر تحميل قائمة الأمراض المزمنة."
                        : errorMessage
                );
            }
        }

        // جلب حالات المرض المزمن وتعبئة الكمبو بوكس المرتبط بـ StatusOptions.
        private async Task LoadStatusOptionsAsync()
        {
            var (success, data, errorMessage) =
                await _chronicDiseaseService.GetStatusOptionsAsync();

            if (success && data != null)
            {
                StatusOptions.Clear();

                foreach (var status in data)
                {
                    // ObservableCollection تُحدّث القائمة في الواجهة عند كل إضافة.
                    StatusOptions.Add(status);
                }
            }
            else
            {
                MessageBox.Show(
                    string.IsNullOrWhiteSpace(errorMessage)
                        ? "تعذر تحميل حالات المرض المزمن."
                        : errorMessage
                );
            }
        }

        // التحقق من المدخلات ثم إرسال المرض إلى الملف الطبي المحدد.
        private async Task SaveDiseaseAsync()
        {
            // نتحقق من اختيار المرض قبل إرسال الطلب إلى السيرفر.
            if (NewDisease.DiseaseCatalogId <= 0)
            {
                MessageBox.Show("يرجى اختيار مرض مزمن من القائمة.");
                return;
            }

            // حالة المرض مطلوبة حتى يقبلها FastAPI.
            if (string.IsNullOrWhiteSpace(NewDisease.Status))
            {
                MessageBox.Show("يرجى اختيار حالة المرض المزمن.");
                return;
            }

            // إرسال التاريخ بصيغة ثابتة. إذا تُرك التقويم فارغًا تبقى القيمة null.
            NewDisease.DiagnosedDate = DiagnosedDate?.ToString(
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture
            );

            // إرسال بيانات المرض، بما فيها رقم الملف والحالة المختارة.
            var (success, _, errorMessage) =
                await _chronicDiseaseService.CreatePatientChronicDiseaseAsync(NewDisease);

            if (success)
            {
                MessageBox.Show("تم تسجيل المرض المزمن بنجاح");
                RequestClose?.Invoke();
            }
            else
            {
                // تبقى النافذة مفتوحة ليتمكن المستخدم من تصحيح البيانات.
                MessageBox.Show(
                    string.IsNullOrWhiteSpace(errorMessage)
                        ? "تعذر تسجيل المرض المزمن."
                        : errorMessage
                );
            }
        }
    }
}