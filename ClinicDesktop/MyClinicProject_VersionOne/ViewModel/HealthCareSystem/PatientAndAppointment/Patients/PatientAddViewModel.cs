
using System;
using System.Threading.Tasks;
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.PatientAndAppointment.Patients
{
    // ============================================================
    // PatientAddViewModel
    //
    // الـ ViewModel الخاص بصفحة إضافة مريض جديد.
    //
    // مسؤول عن:
    // 1. الاحتفاظ ببيانات المريض الجديد.
    // 2. التحقق من صحة البيانات المدخلة.
    // 3. استقبال أمر الحفظ من زر الحفظ.
    // 4. إرسال بيانات المريض إلى FastAPI.
    // 5. عرض رسالة النجاح أو الخطأ.
    // ============================================================

    public class PatientAddViewModel : ViewModelBase
    {
        // خدمة المرضى المسؤولة عن التواصل مع FastAPI
        private readonly PatientService _patientService;

        private bool _isLoading = false;
        private string _statusMessage = string.Empty;
        private bool _isSuccess = false;

        // ============================================================
        // 1. بيانات المريض الجديد
        // ============================================================

        private string _patientFullName = string.Empty;
        private string _patientUsername = string.Empty;
        private string _patientPhone = string.Empty;
        private string _patientEmail = string.Empty;
        private string _patientPassword = string.Empty;
        private string _patientGender = "Male";
        private DateTime? _patientBirthDate = null;
        private string _patientAddress = string.Empty;
        // رقم هاتف الطوارئ
        private string? _emergencyContactPhone = null;

        // حالة الملف الطبي
        private string _medicalFileStatus = "Active";

        // رقم دور المريض
        // يجب أن يطابق دور Patient في FastAPI
        private int _selectedPatientRoleId = 0;

        public string PatientFullName
        {
            get => _patientFullName;
            set
            {
                _patientFullName = value ?? string.Empty;
                OnPropertyChanged();

                ValidateProperty(
                    nameof(PatientFullName),
                    Validations.ValidateFullName(_patientFullName));
            }
        }

        public string PatientUsername
        {
            get => _patientUsername;
            set
            {
                _patientUsername = value?.Trim().ToLower() ?? string.Empty;
                OnPropertyChanged();

                ValidateProperty(
                    nameof(PatientUsername),
                    Validations.ValidateUsername(_patientUsername));
            }
        }

        public string PatientPhone
        {
            get => _patientPhone;
            set
            {
                _patientPhone = value ?? string.Empty;
                OnPropertyChanged();

                ValidateProperty(
                    nameof(PatientPhone),
                    Validations.ValidatePhone(_patientPhone));
            }
        }

        public string PatientEmail
        {
            get => _patientEmail;
            set
            {
                _patientEmail = value ?? string.Empty;
                OnPropertyChanged();

                ValidateProperty(
                    nameof(PatientEmail),
                    Validations.ValidateEmail(_patientEmail));
            }
        }

        public string PatientPassword
        {
            get => _patientPassword;
            set
            {
                _patientPassword = value ?? string.Empty;
                OnPropertyChanged();

                ValidateProperty(
                    nameof(PatientPassword),
                    Validations.ValidatePassword(_patientPassword));
            }
        }

        public string PatientGender
        {
            get => _patientGender;
            set
            {
                _patientGender = value ?? string.Empty;
                OnPropertyChanged();
            }
        }

        public DateTime? PatientBirthDate
        {
            get => _patientBirthDate;
            set
            {
                _patientBirthDate = value;
                OnPropertyChanged();
            }
        }

        public string PatientAddress
        {
            get => _patientAddress;
            set
            {
                _patientAddress = value ?? string.Empty;
                OnPropertyChanged();
            }
        }

        public int SelectedPatientRoleId
        {
            get => _selectedPatientRoleId;
            set
            {
                _selectedPatientRoleId = value;
                OnPropertyChanged();
            }
        }

        // ============================================================
        // 2. حالة التحميل ورسائل النظام
        // ============================================================

        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                _isLoading = value;
                OnPropertyChanged();
            }
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set
            {
                _statusMessage = value;
                OnPropertyChanged();
            }
        }

        public bool IsSuccess
        {
            get => _isSuccess;
            set
            {
                _isSuccess = value;
                OnPropertyChanged();
            }
        }
        // رقم هاتف الطوارئ
        public string? EmergencyContactPhone
        {
            get => _emergencyContactPhone;
            set
            {
                _emergencyContactPhone = value;
                OnPropertyChanged();
            }
        }

        // حالة الملف الطبي
        public string MedicalFileStatus
        {
            get => _medicalFileStatus;
            set
            {
                _medicalFileStatus = value ?? "Active";
                OnPropertyChanged();
            }
        }

        // ============================================================
        // 3. أوامر الأزرار (Commands)
        // ============================================================

        public RelayCommand SavePatientCommand { get; }

        // ============================================================
        // 4. دالة البناء (Constructor)
        // ============================================================

        public PatientAddViewModel()
        {
            _patientService = new PatientService();

            SavePatientCommand = new RelayCommand(
                executeAsync: async (param) => await ExecuteSavePatientAsync(),
                canExecute: (param) => CanSavePatient()
            );
        }

        // ============================================================
        // 5. التحقق من إمكانية حفظ المريض
        // ============================================================

        private bool CanSavePatient()
        {
            return !HasErrors &&
                   !IsLoading &&
                   !string.IsNullOrWhiteSpace(PatientFullName);
        }

        // ============================================================
        // 6. تنفيذ عملية إضافة المريض
        // ============================================================

        private async Task ExecuteSavePatientAsync()
        {
            StatusMessage = string.Empty;
            IsLoading = true;

            // تجهيز كائن الطلب لإرساله إلى FastAPI
            var newPatient = new PatientCreateModel
            {
                UserFullName = this.PatientFullName.Trim(),
                UserName = this.PatientUsername.Trim(),
                UserPassword = this.PatientPassword,
                UserPhone = this.PatientPhone.Trim(),
                UserEmail = this.PatientEmail.Trim(),
                Gender = this.PatientGender,
                BirthDate = this.PatientBirthDate?.ToString("yyyy-MM-dd") ?? string.Empty,
                UserAdress = this.PatientAddress.Trim(),

                // بيانات الملف الطبي
                EmergencyContactPhone = this.EmergencyContactPhone,
                Status = this.MedicalFileStatus,

                // رقم الدور ثابت مؤقتًا أثناء الاختبار
                RoleId = 2
            };

            // إرسال الطلب عبر خدمة المرضى
            var (success, data, error) =
                await _patientService.CreatePatientAsync(newPatient);

            IsLoading = false;

            if (success && data != null)
            {
                IsSuccess = true;

                StatusMessage =
                    $"تم إنشاء المريض ({PatientFullName}) بنجاح في النظام برقم الملف الطبي #{data.RecordNum}!";

                MessageBox.Show(
                    $"تم حفظ المريض الجديد ({PatientFullName}) بنجاح!",
                    "نجاح العملية",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                // تفريغ الحقول بعد الحفظ الناجح
            }
            else
            {
                IsSuccess = false;
                StatusMessage = error;
            }
        }
    }
}
