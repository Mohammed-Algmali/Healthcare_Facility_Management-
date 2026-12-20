
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.HumanResources
{
    public class EditEmployeeViewMode : ViewModelBase
    {
        // =====================================================================
        // 1. الخدمات والبيانات المرجعية
        // =====================================================================

        // خدمة الاتصال بواجهات الموظفين في Backend
        private readonly EmployeeService _employeeService = new EmployeeService();

        // الاحتفاظ بآخر نسخة أصلية من بيانات الموظف للمقارنة قبل الحفظ
        private EmployeeDetailResponseModel? _originalEmployee;


        // =====================================================================
        // 2. الصلاحيات العامة وصلاحيات الحقول
        // =====================================================================

        // صلاحية تعديل بيانات الموظف العامة
        public bool CanUpdateEmployee =>
            UserSession.HasPermission(PermissionCodes.Employees.Update);

        // -------------------------------------------------------------
        // بيانات حساب المستخدم (Users)
        // -------------------------------------------------------------

        // صلاحية تعديل الاسم الكامل
        public bool CanEditUserFullName =>
            UserSession.HasPermission(PermissionCodes.Employees.UpdateUserFullName);

        public bool IsUserFullNameReadOnly => !CanEditUserFullName;

        // صلاحية تعديل اسم المستخدم
        public bool CanEditUsername =>
            UserSession.HasPermission(PermissionCodes.Employees.UpdateUsername);

        public bool IsUsernameReadOnly => !CanEditUsername;

        // صلاحية تعديل الجنس
        public bool CanEditGender =>
            UserSession.HasPermission(PermissionCodes.Employees.UpdateGender);

        public bool IsGenderEnabled => CanEditGender;

        // صلاحية تعديل تاريخ الميلاد
        public bool CanEditBirthDate =>
            UserSession.HasPermission(PermissionCodes.Employees.UpdateBirthDate);

        public bool IsBirthDateReadOnly => !CanEditBirthDate;

        // صلاحية تعديل رقم الهاتف
        public bool CanEditPhone =>
            UserSession.HasPermission(PermissionCodes.Employees.UpdatePhone);

        public bool IsPhoneReadOnly => !CanEditPhone;

        // صلاحية تعديل البريد الإلكتروني
        public bool CanEditEmail =>
            UserSession.HasPermission(PermissionCodes.Employees.UpdateEmail);

        public bool IsEmailReadOnly => !CanEditEmail;

        // صلاحية تعديل العنوان
        public bool CanEditAddress =>
            UserSession.HasPermission(PermissionCodes.Employees.UpdateAddress);

        public bool IsAddressReadOnly => !CanEditAddress;

        // صلاحية تعديل حالة حساب المستخدم
        public bool CanEditUserStatus =>
            UserSession.HasPermission(PermissionCodes.Employees.UpdateUserStatus);

        public bool IsUserStatusEnabled => CanEditUserStatus;

        // -------------------------------------------------------------
        // الدور الوظيفي
        // -------------------------------------------------------------

        // صلاحية تغيير الدور الوظيفي
        public bool CanEditRoleId =>
            UserSession.HasPermission(PermissionCodes.Employees.UpdateRoleId);

        public bool IsRoleSelectionEnabled => CanEditRoleId;

        // -------------------------------------------------------------
        // البيانات المهنية والطبية (tbEmployees)
        // -------------------------------------------------------------

        // صلاحية تعديل رقم الترخيص المهني
        public bool CanEditMedicalLicense =>
            UserSession.HasPermission(PermissionCodes.Employees.UpdateMedicalLicense);

        public bool IsMedicalLicenseReadOnly => !CanEditMedicalLicense;

        // صلاحية تعديل التخصص
        public bool CanEditSpecialization =>
            UserSession.HasPermission(PermissionCodes.Employees.UpdateSpecialization);

        public bool IsSpecializationReadOnly => !CanEditSpecialization;

        // صلاحية تعديل المؤهل العلمي
        public bool CanEditQualification =>
            UserSession.HasPermission(PermissionCodes.Employees.UpdateQualification);

        public bool IsQualificationReadOnly => !CanEditQualification;

        // صلاحية تعديل هاتف الطوارئ
        public bool CanEditEmergencyPhone =>
            UserSession.HasPermission(PermissionCodes.Employees.UpdateEmergencyPhone);

        public bool IsEmergencyPhoneReadOnly => !CanEditEmergencyPhone;

        // صلاحية تعديل الملاحظات
        public bool CanEditNotes =>
            UserSession.HasPermission(PermissionCodes.Employees.UpdateNotes);

        // صلاحية تعديل الحالة الوظيفية
        public bool CanEditEmployeeStatus =>
            UserSession.HasPermission(PermissionCodes.Employees.UpdateEmployeeStatus);

        public bool IsEmployeeStatusEnabled => CanEditEmployeeStatus;


        // =====================================================================
        // 3. البيانات التعريفية (للقراءة فقط)
        // =====================================================================

        public int EmployeeId { get; private set; }

        private DateTime? _employeeCreatedAt;

        public DateTime? EmployeeCreatedAt
        {
            get => _employeeCreatedAt;
            set
            {
                _employeeCreatedAt = value;
                OnPropertyChanged();
            }
        }


        // =====================================================================
        // 4. البيانات الأساسية (Users)
        // =====================================================================

        private string _userFullName = string.Empty;

        public string UserFullName
        {
            get => _userFullName;
            set
            {
                _userFullName = value;
                OnPropertyChanged();
            }
        }

        private string _username = string.Empty;

        public string Username
        {
            get => _username;
            set
            {
                _username = value;
                OnPropertyChanged();
            }
        }

        private string _gender = "Male";

        public string Gender
        {
            get => _gender;
            set
            {
                _gender = value;
                OnPropertyChanged();
            }
        }

        public List<string> GendersList { get; } =
            new List<string> { "Male", "Female" };

        private string? _birthDate;

        public string? BirthDate
        {
            get => _birthDate;
            set
            {
                _birthDate = value;
                OnPropertyChanged();
            }
        }


        // =====================================================================
        // 5. العنوان ومعلومات التواصل
        // =====================================================================

        private string _userPhone = string.Empty;

        public string UserPhone
        {
            get => _userPhone;
            set
            {
                _userPhone = value;
                OnPropertyChanged();
            }
        }

        private string _userEmail = string.Empty;

        public string UserEmail
        {
            get => _userEmail;
            set
            {
                _userEmail = value;
                OnPropertyChanged();
            }
        }

        private string? _userAddress;

        public string? UserAddress
        {
            get => _userAddress;
            set
            {
                _userAddress = value;
                OnPropertyChanged();
            }
        }


        // =====================================================================
        // 6. المؤهلات العلمية والتراخيص (tbEmployees)
        // =====================================================================

        private string? _qualification;

        public string? Qualification
        {
            get => _qualification;
            set
            {
                _qualification = value;
                OnPropertyChanged();
            }
        }

        private string? _specialization;

        public string? Specialization
        {
            get => _specialization;
            set
            {
                _specialization = value;
                OnPropertyChanged();
            }
        }

        private string? _medicalLicenseNumber;

        public string? MedicalLicenseNumber
        {
            get => _medicalLicenseNumber;
            set
            {
                _medicalLicenseNumber = value;
                OnPropertyChanged();
            }
        }


        // =====================================================================
        // 7. الدور والحالات والبيانات الإضافية
        // =====================================================================

        private int _selectedRoleId;

        public int SelectedRoleId
        {
            get => _selectedRoleId;
            set
            {
                _selectedRoleId = value;
                OnPropertyChanged();
            }
        }

        private string? _userStatus;

        public string? UserStatus
        {
            get => _userStatus;
            set
            {
                _userStatus = value;
                OnPropertyChanged();
            }
        }

        private string? _employeeStatus;

        public string? EmployeeStatus
        {
            get => _employeeStatus;
            set
            {
                _employeeStatus = value;
                OnPropertyChanged();
            }
        }

        public List<string> StatusesList { get; } =
            new List<string> { "Active", "Inactive" };

        private string? _emergencyContactPhone;

        public string? EmergencyContactPhone
        {
            get => _emergencyContactPhone;
            set
            {
                _emergencyContactPhone = value;
                OnPropertyChanged();
            }
        }

        // قفل حقل الملاحظات عند عدم امتلاك صلاحية تعديله
        public bool IsNotesReadOnly => !CanEditNotes;

        private string? _notes;
        public string? Notes
        {
            get => _notes;
            set
            {
                _notes = value;
                OnPropertyChanged();
            }
        }


        // =====================================================================
        // 8. حالة التحميل والأوامر
        // =====================================================================

        private bool _isLoading;

        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                _isLoading = value;
                OnPropertyChanged();
            }
        }

        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }


        // =====================================================================
        // 9. الباني وتعبئة بيانات الموظف
        // =====================================================================

        public EditEmployeeViewMode(EmployeeDetailResponseModel emp)
        {
            // الاحتفاظ بالبيانات الأصلية للمقارنة عند الحفظ
            if (emp != null)
            {
                _originalEmployee = emp;

                // البيانات التعريفية
                EmployeeId = emp.EmployeeId;
                EmployeeCreatedAt = emp.EmployeeCreatedAt;

                // بيانات الحساب
                UserFullName = emp.UserFullName;
                Username = emp.UserName;
                Gender = emp.Gender;
                BirthDate = emp.BirthDate;

                // بيانات التواصل
                UserPhone = emp.UserPhone;
                UserEmail = emp.UserEmail;
                UserAddress = emp.UserAdress;

                // البيانات المهنية
                Qualification = emp.Qualification;
                Specialization = emp.Specialization;
                MedicalLicenseNumber = emp.MedicalLicenseNumber;

                // الدور والحالات
                SelectedRoleId = emp.RoleId;
                UserStatus = emp.UserStatus;
                EmployeeStatus = emp.EmployeeStatus;

                // البيانات الإضافية
                EmergencyContactPhone = emp.EmergencyContactPhone;
                Notes = emp.Notes;
            }

            // تهيئة أوامر النافذة
            SaveCommand = new RelayCommand(
                async param => await ExecuteUpdateEmployeeAsync(param)
            );

            CancelCommand = new RelayCommand(
                param => ExecuteCancel(param)
            );
        }


        // =====================================================================
        // 10. مقارنة القيم الحالية بالقيم الأصلية
        // =====================================================================

        /// <summary>
        /// مقارنة النصوص بعد إزالة المسافات الخارجية.
        /// </summary>
        private static string Clean(string? value)
        {
            return value?.Trim() ?? string.Empty;
        }

        /// <summary>
        /// التحقق من وجود تغييرات فعلية في الحقول التي يملك المستخدم صلاحية تعديلها.
        /// </summary>
        private bool HasAllowedChanges()
        {
            if (_originalEmployee == null)
                return false;

            // التحقق من بيانات الحساب
            if (CanEditUserFullName &&
                Clean(UserFullName) != Clean(_originalEmployee.UserFullName))
                return true;

            if (CanEditUsername &&
                Clean(Username) != Clean(_originalEmployee.UserName))
                return true;

            if (CanEditGender &&
                Clean(Gender) != Clean(_originalEmployee.Gender))
                return true;

            if (CanEditBirthDate &&
                Clean(BirthDate) != Clean(_originalEmployee.BirthDate))
                return true;

            if (CanEditPhone &&
                Clean(UserPhone) != Clean(_originalEmployee.UserPhone))
                return true;

            if (CanEditEmail &&
                Clean(UserEmail) != Clean(_originalEmployee.UserEmail))
                return true;

            if (CanEditAddress &&
                Clean(UserAddress) != Clean(_originalEmployee.UserAdress))
                return true;

            if (CanEditUserStatus &&
                Clean(UserStatus) != Clean(_originalEmployee.UserStatus))
                return true;

            // التحقق من الدور الوظيفي
            if (CanEditRoleId &&
                SelectedRoleId != _originalEmployee.RoleId)
                return true;

            // التحقق من البيانات المهنية
            if (CanEditMedicalLicense &&
                Clean(MedicalLicenseNumber) != Clean(_originalEmployee.MedicalLicenseNumber))
                return true;

            if (CanEditSpecialization &&
                Clean(Specialization) != Clean(_originalEmployee.Specialization))
                return true;

            if (CanEditQualification &&
                Clean(Qualification) != Clean(_originalEmployee.Qualification))
                return true;

            if (CanEditEmergencyPhone &&
                Clean(EmergencyContactPhone) != Clean(_originalEmployee.EmergencyContactPhone))
                return true;

            if (CanEditNotes &&
                Clean(Notes) != Clean(_originalEmployee.Notes))
                return true;

            if (CanEditEmployeeStatus &&
                Clean(EmployeeStatus) != Clean(_originalEmployee.EmployeeStatus))
                return true;

            return false;
        }


        // =====================================================================
        // 11. تجهيز طلب التعديل مع احترام صلاحيات الحقول
        // =====================================================================

        /// <summary>
        /// إنشاء طلب التعديل مع الاحتفاظ بالقيم الأصلية للحقول المقفلة.
        /// لا يتم إرسال أي تغيير غير مصرح به من الواجهة.
        /// </summary>
        private EmployeeUpdateRequestModel BuildUpdateRequest()
        {
            var original = _originalEmployee!;

            return new EmployeeUpdateRequestModel
            {
                // بيانات حساب المستخدم (Users)
                User = new EmployeeUserUpdateModel
                {
                    // لا نرسل قيمة مختلفة عن الأصل إذا كان الحقل مقفلاً
                    UserFullName = Clean(
                        CanEditUserFullName ? UserFullName : original.UserFullName
                    ),

                    UserName = Clean(
                        CanEditUsername ? Username : original.UserName
                    ),

                    Gender = CanEditGender
                        ? Gender
                        : original.Gender,

                    BirthDate = CanEditBirthDate
                        ? BirthDate ?? string.Empty
                        : original.BirthDate,

                    UserPhone = Clean(
                        CanEditPhone ? UserPhone : original.UserPhone
                    ),

                    UserEmail = Clean(
                        CanEditEmail ? UserEmail : original.UserEmail
                    ),

                    UserAdress = CanEditAddress
                        ? UserAddress ?? string.Empty
                        : original.UserAdress,

                    UserStatus = CanEditUserStatus
                        ? UserStatus
                        : original.UserStatus,

                    RoleId = CanEditRoleId
                        ? SelectedRoleId
                        : original.RoleId
                },

                // البيانات المهنية والطبية (tbEmployees)
                Employee = new EmployeeDetailsUpdateModel
                {
                    MedicalLicenseNumber = Clean(
                        CanEditMedicalLicense
                            ? MedicalLicenseNumber
                            : original.MedicalLicenseNumber
                    ),

                    Specialization = Clean(
                        CanEditSpecialization
                            ? Specialization
                            : original.Specialization
                    ),

                    Qualification = Clean(
                        CanEditQualification
                            ? Qualification
                            : original.Qualification
                    ),

                    EmergencyContactPhone = Clean(
                        CanEditEmergencyPhone
                            ? EmergencyContactPhone
                            : original.EmergencyContactPhone
                    ),

                    Notes = CanEditNotes
                        ? Notes
                        : original.Notes,

                    EmployeeStatus = CanEditEmployeeStatus
                        ? EmployeeStatus
                        : original.EmployeeStatus
                }
            };
        }


        // =====================================================================
        // 12. تنفيذ الحفظ وإظهار الإشعارات
        // =====================================================================

        private async Task ExecuteUpdateEmployeeAsync(object windowObj)
        {
            // منع الحفظ إذا لم يمتلك المستخدم صلاحية التعديل العامة
            if (!CanUpdateEmployee)
            {
                ToastNotificationWindow.ShowToast(
                    "ليس لديك صلاحية تعديل بيانات الموظف.",
                    isError: true
                );

                return;
            }

            // التأكد من وجود البيانات الأصلية
            if (_originalEmployee == null)
            {
                ToastNotificationWindow.ShowToast(
                    "لا توجد بيانات أصلية للموظف.",
                    isError: true
                );

                return;
            }

            // منع إرسال طلب دون تغييرات فعلية ومسموح بها
            if (!HasAllowedChanges())
            {
                ToastNotificationWindow.ShowToast(
                    "لم تقم بأي تعديل مسموح للحفظ."
                );

                return;
            }

            try
            {
                IsLoading = true;

                // تجهيز الطلب مع احترام صلاحيات كل حقل
                var updateRequest = BuildUpdateRequest();

                // إرسال طلب التعديل إلى Backend
                var (success, data, error) =
                    await _employeeService.UpdateEmployeeAsync(
                        EmployeeId,
                        updateRequest
                    );

                if (success && data != null)
                {
                    // تحديث النسخة الأصلية بعد نجاح الحفظ
                    _originalEmployee = data;

                    // تحديث الحقول بالقيم التي أعادها الخادم
                    UserFullName = data.UserFullName;
                    Username = data.UserName;
                    Gender = data.Gender;
                    BirthDate = data.BirthDate;

                    UserPhone = data.UserPhone;
                    UserEmail = data.UserEmail;
                    UserAddress = data.UserAdress;

                    Qualification = data.Qualification;
                    Specialization = data.Specialization;
                    MedicalLicenseNumber = data.MedicalLicenseNumber;

                    SelectedRoleId = data.RoleId;
                    UserStatus = data.UserStatus;
                    EmployeeStatus = data.EmployeeStatus;

                    EmergencyContactPhone = data.EmergencyContactPhone;
                    Notes = data.Notes;

                    EmployeeCreatedAt = data.EmployeeCreatedAt;

                    // إظهار إشعار نجاح العملية
                    ToastNotificationWindow.ShowToast(
                        $"تم تحديث بيانات الموظف ({data.UserFullName}) بنجاح."
                    );

                    // إغلاق نافذة التعديل بعد نجاح الحفظ
                    if (windowObj is Window win)
                    {
                        win.DialogResult = true;
                        win.Close();
                    }
                }
                else
                {
                    // عرض رسالة الخطأ باستخدام نظام الإشعارات الجديد
                    ToastNotificationWindow.ShowToast(
                        error,
                        isError: true
                    );
                }
            }
            catch (Exception ex)
            {
                // معالجة الأخطاء غير المتوقعة دون إيقاف التطبيق
                ToastNotificationWindow.ShowToast(
                    $"تعذّر تحديث بيانات الموظف: {ex.Message}",
                    isError: true
                );
            }
            finally
            {
                // إعادة حالة التحميل إلى الوضع الطبيعي
                IsLoading = false;
            }
        }


        // =====================================================================
        // 13. إلغاء التعديل وإغلاق النافذة
        // =====================================================================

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
