using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.PatientAndAppointment.MedicalRecords.Allergy
{
    public class PatientAllergyCreateViewModel : ViewModelBase
    {
        // الخدمة التي تجلب الخيارات وترسل طلب إضافة الحساسية.
        private readonly AllergyListService _allergyService;

        // بيانات الحساسية التي ستُحفظ في الملف الطبي للمريض المحدد.
        public PatientAllergyCreateModel NewAllergy { get; set; }

        // التاريخ الذي يختاره المستخدم من التقويم.
        public DateTime? DiagnosedDate { get; set; }

        // الخيارات المعروضة في قائمة مسببات الحساسية.
        public ObservableCollection<AllergyListModel> Allergies { get; set; }

        // الخيارات المعروضة في قائمة درجة الخطورة.
        // الدرجة التي يختارها المستخدم تُحفظ في NewAllergy.Severity.
        public ObservableCollection<string> SeverityOptions { get; } =
            new ObservableCollection<string>();

        // الأمر المرتبط بزر الحفظ في الواجهة.
        public RelayCommand SaveCommand { get; }

        public PatientAllergyCreateViewModel(long medicalFileId)
        {
            _allergyService = new AllergyListService();

            // ربط الحساسية الجديدة بالملف الطبي المفتوح.
            NewAllergy = new PatientAllergyCreateModel
            {
                MedicalFileId = medicalFileId
            };

            Allergies = new ObservableCollection<AllergyListModel>();

            SaveCommand = new RelayCommand(async _ => await SaveAllergyAsync());

            // عند فتح النافذة، نحمّل خيارات كل قائمة من السيرفر.
            _ = LoadAllergiesAsync();
            _ = LoadSeverityOptionsAsync();
        }

        // جلب مسببات الحساسية المسجلة في النظام وعرضها في الواجهة.
        private async Task LoadAllergiesAsync()
        {
            var (success, data, errorMessage) =
                await _allergyService.GetAllergiesAsync();

            if (success && data != null)
            {
                Allergies.Clear();

                foreach (var allergy in data)
                {
                    Allergies.Add(allergy);
                }
            }
            else
            {
                MessageBox.Show(errorMessage);
            }
        }

        // جلب درجات الخطورة التي يعرّفها FastAPI وتعبئة الكمبو بوكس بها.
        private async Task LoadSeverityOptionsAsync()
        {
            var (success, data, errorMessage) =
                await _allergyService.GetSeverityOptionsAsync();

            if (success && data != null)
            {
                SeverityOptions.Clear();

                foreach (var severity in data)
                {
                    SeverityOptions.Add(severity);
                }
            }
            else
            {
                MessageBox.Show(
                    string.IsNullOrWhiteSpace(errorMessage)
                        ? "تعذر تحميل درجات خطورة الحساسية."
                        : errorMessage);
            }
        }

        // تنفيذ أمر الحفظ للمريض الذي فُتحت النافذة من ملفه.
        private async Task SaveAllergyAsync()
        {
            // درجة الخطورة مطلوبة في طلب الإضافة.
            if (string.IsNullOrWhiteSpace(NewAllergy.Severity))
            {
                MessageBox.Show(
                    "اختر درجة الحساسية قبل الحفظ.",
                    "إضافة حساسية",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            // أخذ اليوم المختار من التقويم. إذا كان فارغًا تبقى القيمة null.
            NewAllergy.DiagnosedDate = DiagnosedDate?.Date;

            // إرسال بيانات الحساسية، بما فيها درجة الخطورة ورقم الملف الطبي.
            var (success, _, errorMessage) =
                await _allergyService.CreatePatientAllergyAsync(NewAllergy);

            if (success)
            {
                MessageBox.Show("تمت إضافة الحساسية بنجاح");
            }
            else
            {
                MessageBox.Show(errorMessage);
            }
        }
    }
}