using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.PatientAndAppointment.MedicalRecords
{
    public class MedicalHistoryViewModel : ViewModelBase
    {
        private readonly PatientService _patientService = new PatientService();
        private readonly long _medicalFileId;

        // خيارات القوائم المنسدلة القادمة من FastAPI
        public List<string> BloodGroups { get; private set; } = new List<string>();
        public List<string> SmokingStatuses { get; private set; } = new List<string>();
        public List<string> MedicalFileStatuses { get; private set; } = new List<string>();

        // فصيلة الدم المختارة
        private string? _bloodGroup;
        public string? BloodGroup
        {
            get => _bloodGroup;
            set
            {
                _bloodGroup = value;
                OnPropertyChanged();
                SaveCommand.RaiseCanExecuteChanged();
            }
        }

        // حالة التدخين المختارة
        private string? _smokingStatus;
        public string? SmokingStatus
        {
            get => _smokingStatus;
            set
            {
                _smokingStatus = value;
                OnPropertyChanged();
                SaveCommand.RaiseCanExecuteChanged();
            }
        }

        // حالة الملف الطبي المختارة
        private string? _status;
        public string? Status
        {
            get => _status;
            set
            {
                _status = value;
                OnPropertyChanged();
                SaveCommand.RaiseCanExecuteChanged();
            }
        }

        // الملاحظات الطبية
        private string _notes = string.Empty;
        public string Notes
        {
            get => _notes;
            set
            {
                _notes = value ?? string.Empty;
                OnPropertyChanged();
                SaveCommand.RaiseCanExecuteChanged();
            }
        }

        // منع تكرار الحفظ أثناء تحميل البيانات أو إرسال الطلب
        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            private set
            {
                _isLoading = value;
                OnPropertyChanged();
                SaveCommand.RaiseCanExecuteChanged();
            }
        }

        public RelayCommand SaveCommand { get; }

        public MedicalHistoryViewModel(long medicalFileId)
        {
            _medicalFileId = medicalFileId;

            SaveCommand = new RelayCommand(
                executeAsync: async _ => await SaveMedicalHistoryAsync(),
                canExecute: _ => CanSaveMedicalHistory()
            );

            // تحميل خيارات القوائم وبيانات المريض عند فتح التبويب
            _ = LoadMedicalHistoryAsync();
        }

        private async Task LoadMedicalHistoryAsync()
        {
            if (_medicalFileId <= 0)
            {
                MessageBox.Show(
                    "رقم الملف الطبي غير صالح.",
                    "التاريخ المرضي",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            IsLoading = true;

            try
            {
                // الوصول إلى رقم المستخدم من خلال رقم الملف المفتوح
                var (listSuccess, patients, listError) =
                    await _patientService.GetPatientsAsync();

                if (!listSuccess || patients is null)
                {
                    MessageBox.Show(
                        string.IsNullOrWhiteSpace(listError)
                            ? "تعذر جلب قائمة المرضى."
                            : listError,
                        "التاريخ المرضي",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                var patient = patients.FirstOrDefault(
                    item => item.MedicalFileId == _medicalFileId
                );

                if (patient is null)
                {
                    MessageBox.Show(
                        "تعذر العثور على المريض صاحب هذا الملف الطبي.",
                        "التاريخ المرضي",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                // دالة جلب التفاصيل تستقبل رقم المستخدم
                var (success, details, errorMessage) =
                    await _patientService.GetPatientByIdAsync(patient.PatientId);

                if (!success || details is null)
                {
                    MessageBox.Show(
                        string.IsNullOrWhiteSpace(errorMessage)
                            ? "تعذر جلب بيانات التاريخ المرضي."
                            : errorMessage,
                        "التاريخ المرضي",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                // تعبئة الخيارات ثم إشعار الواجهة بوصول القوائم
                BloodGroups = details.BloodGroups;
                SmokingStatuses = details.SmokingStatuses;
                MedicalFileStatuses = details.MedicalFileStatuses;

                OnPropertyChanged(nameof(BloodGroups));
                OnPropertyChanged(nameof(SmokingStatuses));
                OnPropertyChanged(nameof(MedicalFileStatuses));

                // اختيار القيم المحفوظة بعد تعبئة القوائم
                BloodGroup = details.BloodGroup;
                SmokingStatus = details.SmokingStatus;
                Status = details.Status;
            }
            finally
            {
                IsLoading = false;
            }
        }

        // تفعيل الحفظ عند وجود ملف صالح وقيمة واحدة على الأقل
        private bool CanSaveMedicalHistory()
        {
            return _medicalFileId > 0 &&
                   !IsLoading &&
                   !HasErrors &&
                   (!string.IsNullOrWhiteSpace(BloodGroup) ||
                    !string.IsNullOrWhiteSpace(SmokingStatus) ||
                    !string.IsNullOrWhiteSpace(Status) ||
                    !string.IsNullOrWhiteSpace(Notes));
        }

        // حفظ التعديلات في الملف الطبي المفتوح
        private async Task SaveMedicalHistoryAsync()
        {
            if (!CanSaveMedicalHistory())
                return;

            string notes = Notes.Trim();

            if (notes.Length > 255)
            {
                MessageBox.Show(
                    "الملاحظات يجب ألا تتجاوز 255 حرفًا.",
                    "التاريخ المرضي",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            var updateRequest = new MedicalHistoryUpdateModel
            {
                BloodGroup = BloodGroup,
                SmokingStatus = SmokingStatus,
                Status = Status,
                Notes = notes.Length == 0 ? null : notes
            };

            IsLoading = true;

            try
            {
                var (success, _, errorMessage) =
                    await _patientService.SaveMedicalHistoryAsync(
                        _medicalFileId,
                        updateRequest
                    );

                if (success)
                {
                    MessageBox.Show(
                        "تم حفظ بيانات التاريخ المرضي.",
                        "نجاح العملية",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show(
                        string.IsNullOrWhiteSpace(errorMessage)
                            ? "تعذر حفظ بيانات التاريخ المرضي."
                            : errorMessage,
                        "التاريخ المرضي",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }
            }
            finally
            {
                IsLoading = false;
            }
        }
    }
}