using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.PatientAndAppointment.Patients
{
    public class PatientUpdateViewModel : ViewModelBase
    {
        private readonly PatientService _patientService = new PatientService();

        // البيانات التعريفية
        public long UserId { get; set; }

        private long _medicalFileId;
        public long MedicalFileId
        {
            get => _medicalFileId;
            set { _medicalFileId = value; OnPropertyChanged(); }
        }

        private string _recordNumber = string.Empty;
        public string RecordNumber
        {
            get => _recordNumber;
            set { _recordNumber = value; OnPropertyChanged(); }
        }

        // البيانات الأساسية
        private string _userFullName = string.Empty;
        public string UserFullName
        {
            get => _userFullName;
            set { _userFullName = value; OnPropertyChanged(); }
        }

        private string _username = string.Empty;
        public string Username
        {
            get => _username;
            set { _username = value; OnPropertyChanged(); }
        }

        private string _gender = "Male";
        public string Gender
        {
            get => _gender;
            set { _gender = value; OnPropertyChanged(); }
        }

        public List<string> GendersList { get; } =
            new List<string> { "Male", "Female" };

        private string? _unparsedBirthDate;
        private DateTime? _birthDate;
        public DateTime? BirthDate
        {
            get => _birthDate;
            set { _birthDate = value; OnPropertyChanged(); }
        }

        // العنوان ومعلومات التواصل
        private string _userPhone = string.Empty;
        public string UserPhone
        {
            get => _userPhone;
            set { _userPhone = value; OnPropertyChanged(); }
        }

        private string _userEmail = string.Empty;
        public string UserEmail
        {
            get => _userEmail;
            set { _userEmail = value; OnPropertyChanged(); }
        }

        private string? _userAddress;
        public string? UserAddress
        {
            get => _userAddress;
            set { _userAddress = value; OnPropertyChanged(); }
        }

        // بيانات الملف الطبي
        private string? _emergencyContactPhone;
        public string? EmergencyContactPhone
        {
            get => _emergencyContactPhone;
            set { _emergencyContactPhone = value; OnPropertyChanged(); }
        }

        private string _medicalFileStatus = "Active";
        public string MedicalFileStatus
        {
            get => _medicalFileStatus;
            set { _medicalFileStatus = value; OnPropertyChanged(); }
        }

        public List<string> StatusesList { get; } =
            new List<string> { "Active", "Inactive" };

        // الصلاحيات وحالة التحميل
        private int _selectedRoleId;
        public int SelectedRoleId
        {
            get => _selectedRoleId;
            set { _selectedRoleId = value; OnPropertyChanged(); }
        }

        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(); }
        }

        public RelayCommand SaveCommand { get; }
        public RelayCommand CancelCommand { get; }

        public PatientUpdateViewModel(PatientDetailModel patient)
        {
            if (patient != null)
            {
                UserId = patient.UserId;
                MedicalFileId = patient.MedicalFileId;
                RecordNumber = patient.RecordNumber;

                UserFullName = patient.UserFullName;
                Username = patient.UserName;
                Gender = string.IsNullOrWhiteSpace(patient.Gender)
                    ? "Male"
                    : patient.Gender;

                if (DateTime.TryParseExact(
                    patient.BirthDate,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var savedBirthDate))
                {
                    BirthDate = savedBirthDate;
                }
                else
                {
                    _unparsedBirthDate = patient.BirthDate;
                }

                UserPhone = patient.UserPhone;
                UserEmail = patient.UserEmail;
                UserAddress = patient.UserAdress;

                EmergencyContactPhone = patient.EmergencyContactPhone;
                MedicalFileStatus = patient.Status ?? "Active";
                SelectedRoleId = patient.RoleId;
            }

            SaveCommand = new RelayCommand(
                async param => await ExecuteUpdatePatientAsync(param)
            );

            CancelCommand = new RelayCommand(
                param => ExecuteCancel(param)
            );
        }

        private async Task ExecuteUpdatePatientAsync(object windowObj)
        {
            if (IsLoading)
                return;

            IsLoading = true;

            try
            {
                var updateRequest = new PatientUpdateModel
                {
                    User = new PatientUserUpdateModel
                    {
                        RoleId = this.SelectedRoleId,
                        UserFullName = this.UserFullName?.Trim() ?? string.Empty,
                        UserName = this.Username?.Trim() ?? string.Empty,
                        UserEmail = this.UserEmail?.Trim() ?? string.Empty,
                        UserPhone = this.UserPhone?.Trim() ?? string.Empty,
                        Gender = this.Gender,
                        BirthDate = this.BirthDate?.ToString(
                            "yyyy-MM-dd", CultureInfo.InvariantCulture)
                            ?? _unparsedBirthDate ?? string.Empty,
                        UserAdress = this.UserAddress?.Trim() ?? string.Empty
                    },

                    MedicalFile = new PatientMedicalFileUpdateModel
                    {
                        EmergencyContactPhone = this.EmergencyContactPhone,
                        Status = this.MedicalFileStatus
                    }
                };

                var (success, data, error) =
                    await _patientService.UpdatePatientAsync(
                        this.UserId,
                        updateRequest
                    );

                if (success && data != null)
                {
                    MessageBox.Show(
                        $"تم تحديث بيانات المريض ({data.UserFullName}) بنجاح!",
                        "نجاح العملية",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information
                    );

                    if (windowObj is Window win)
                    {
                        win.DialogResult = true;
                    }
                }
                else
                {
                    MessageBox.Show(
                        $"فشل تحديث بيانات المريض:\n{error}",
                        "خطأ",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error
                    );
                }
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void ExecuteCancel(object windowObj)
        {
            if (windowObj is Window win)
            {
                win.DialogResult = false;
            }
        }
    }
}