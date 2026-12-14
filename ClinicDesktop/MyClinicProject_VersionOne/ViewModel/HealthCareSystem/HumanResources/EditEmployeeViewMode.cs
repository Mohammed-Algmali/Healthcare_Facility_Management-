using System;
using System.Collections.Generic;

using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;


namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.HumanResources
{

    public class EditEmployeeViewMode : ViewModelBase
    {
        private readonly EmployeeService _employeeService = new EmployeeService();

        // =====================================================================
        // 1. البيانات التعريفية (للقراءة فقط)
        // =====================================================================
        public int EmployeeId { get; set; }

        private DateTime? _employeeCreatedAt;
        public DateTime? EmployeeCreatedAt
        {
            get => _employeeCreatedAt;
            set { _employeeCreatedAt = value; OnPropertyChanged(); }
        }

        // =====================================================================
        // 2. البيانات الأساسية (Users)
        // =====================================================================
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
        public List<string> GendersList { get; } = new List<string> { "Male", "Female" };

        private string? _birthDate;
        public string? BirthDate
        {
            get => _birthDate;
            set { _birthDate = value; OnPropertyChanged(); }
        }

        // =====================================================================
        // 3. العنوان ومعلومات التواصل
        // =====================================================================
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

        // =====================================================================
        // 4. المؤهلات العلمية والتراخيص (tbEmployees)
        // =====================================================================
        private string? _qualification;
        public string? Qualification
        {
            get => _qualification;
            set { _qualification = value; OnPropertyChanged(); }
        }

        private string? _specialization;
        public string? Specialization
        {
            get => _specialization;
            set { _specialization = value; OnPropertyChanged(); }
        }

        private string? _medicalLicenseNumber;
        public string? MedicalLicenseNumber
        {
            get => _medicalLicenseNumber;
            set { _medicalLicenseNumber = value; OnPropertyChanged(); }
        }

        // =====================================================================
        // 5. الصلاحيات والحالات والملاحظات
        // =====================================================================
        private int _selectedRoleId;
        public int SelectedRoleId
        {
            get => _selectedRoleId;
            set { _selectedRoleId = value; OnPropertyChanged(); }
        }

        private string? _userStatus = "Active";
        public string? UserStatus
        {
            get => _userStatus;
            set { _userStatus = value; OnPropertyChanged(); }
        }

        private string? _employeeStatus = "Active";
        public string? EmployeeStatus
        {
            get => _employeeStatus;
            set { _employeeStatus = value; OnPropertyChanged(); }
        }

        public List<string> StatusesList { get; } = new List<string> { "Active", "Inactive" };

        private string? _emergencyContactPhone;
        public string? EmergencyContactPhone
        {
            get => _emergencyContactPhone;
            set { _emergencyContactPhone = value; OnPropertyChanged(); }
        }

        private string? _notes;
        public string? Notes
        {
            get => _notes;
            set { _notes = value; OnPropertyChanged(); }
        }

        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(); }
        }

        // =====================================================================
        // 6. الأوامر (Commands)
        // =====================================================================
        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }

        // =====================================================================
        // 7. الباني (Constructor) — تعبئة الحقول من البيانات المجلوبة
        // =====================================================================
        public EditEmployeeViewMode(EmployeeDetailResponseModel emp)
        {
            if (emp != null)
            {
                EmployeeId = emp.EmployeeId;
                EmployeeCreatedAt = emp.EmployeeCreatedAt;
                UserFullName = emp.UserFullName;
                Username = emp.UserName;
                Gender = string.IsNullOrWhiteSpace(emp.Gender) ? "Male" : emp.Gender;
                BirthDate = emp.BirthDate;

                UserPhone = emp.UserPhone;
                UserEmail = emp.UserEmail;
                UserAddress = emp.UserAdress;

                Qualification = emp.Qualification;
                Specialization = emp.Specialization;
                MedicalLicenseNumber = emp.MedicalLicenseNumber;

                SelectedRoleId = emp.RoleId;
                UserStatus = emp.UserStatus ?? "Active";
                EmployeeStatus = emp.EmployeeStatus ?? "Active";

                EmergencyContactPhone = emp.EmergencyContactPhone;
                Notes = emp.Notes;
            }

            SaveCommand = new RelayCommand(async param => await ExecuteUpdateEmployeeAsync(param));
            CancelCommand = new RelayCommand(param => ExecuteCancel(param));
        }

        // =====================================================================
        // 8. تنفيذ الحفظ وإغلاق النافذة
        // =====================================================================
        private async Task ExecuteUpdateEmployeeAsync(object windowObj)
        {
            IsLoading = true;

            var updateRequest = new EmployeeUpdateRequestModel
            {
                User = new EmployeeUserUpdateModel
                {
                    RoleId = this.SelectedRoleId,
                    UserFullName = this.UserFullName?.Trim() ?? string.Empty,
                    UserName = this.Username?.Trim() ?? string.Empty,
                    UserEmail = this.UserEmail?.Trim() ?? string.Empty,
                    UserPhone = this.UserPhone?.Trim() ?? string.Empty,
                    Gender = this.Gender,
                    BirthDate = this.BirthDate ?? string.Empty,
                    UserAdress = this.UserAddress?.Trim() ?? string.Empty,
                    UserStatus = this.UserStatus
                },
                Employee = new EmployeeDetailsUpdateModel
                {
                    MedicalLicenseNumber = this.MedicalLicenseNumber?.Trim(),
                    Specialization = this.Specialization?.Trim(),
                    Qualification = this.Qualification?.Trim(),
                    EmergencyContactPhone = this.EmergencyContactPhone?.Trim(),
                    Notes = this.Notes?.Trim(),
                    EmployeeStatus = this.EmployeeStatus
                }
            };

            var (success, data, error) = await _employeeService.UpdateEmployeeAsync(this.EmployeeId, updateRequest);

            IsLoading = false;

            if (success && data != null)
            {
                MessageBox.Show($"تم تحديث بيانات الموظف ({data.UserFullName}) بنجاح!",
                                "نجاح العملية", MessageBoxButton.OK, MessageBoxImage.Information);

                if (windowObj is Window win)
                {
                    win.DialogResult = true;
                    win.Close();
                }
            }
            else
            {
                MessageBox.Show($"فشل تحديث بيانات الموظف:\n{error}",
                                "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExecuteCancel(object windowObj)
        {
            if (windowObj is Window win)
            {
                win.DialogResult = false;
                win.Close();
            }
        }
    }

}