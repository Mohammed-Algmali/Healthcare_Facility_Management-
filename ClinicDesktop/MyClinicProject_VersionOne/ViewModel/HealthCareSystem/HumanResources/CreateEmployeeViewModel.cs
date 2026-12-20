
// ==============================================================================
// نموذج العرض الخاص بنافذة إنشاء موظف أو طبيب جديد (CreateEmployeeViewModel)
//
// المسؤوليات الرئيسية:
// 1. التحقق من امتلاك المستخدم صلاحية الإضافة (employees.create).
// 2. جلب الأدوار النشطة التابعة للمنشأة الحالية عن طريق RoleService.
// 3. تجهيز بيانات الحساب الأساسية والبيانات المهنية وإرسالها عبر EmployeeService.
// 4. عرض إشعارات النجاح والخطأ الموحدة عبر ToastNotificationWindow.
// 5. تجهيز كائن الموظف الجديد (CreatedEmployee) لإدراجه في الجدول محلياً.
// ==============================================================================

using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

using MyClinicProject_VersionOne.Model.BaseModel;
using MyClinicProject_VersionOne.Model.HealthCareSystem.HumanResources;
using MyClinicProject_VersionOne.Services;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.HumanResources
{
    public class CreateEmployeeViewModel : ViewModelBase
    {
        // =========================================================================
        // 1. الخدمات المسؤولة عن الاتصال بالخادم
        // =========================================================================

        // خدمة تسجيل الموظفين
        private readonly EmployeeService _employeeService;

        // خدمة إدارة وجلب الأدوار
        private readonly RoleService _roleService;

        // =========================================================================
        // 2. خصائص الصلاحيات والإغلاق ونتيجة الإنشاء
        // =========================================================================

        /// <summary>
        /// تحديد ما إذا كان المستخدم يمتلك صلاحية إضافة موظف جديد.
        /// </summary>
        public bool CanCreateEmployee =>
            UserSession.HasPermission(PermissionCodes.Employees.Create);

        /// <summary>
        /// دالة استدعاء لإغلاق نافذة إضافة الموظف عند نجاح الحفظ.
        /// </summary>
        public Action? CloseWithSuccess { get; set; }

        /// <summary>
        /// حفظ بيانات الموظف الجديد العائدة من السيرفر.
        /// </summary>
        public EmployeeListModel? CreatedEmployee { get; private set; }

        // =========================================================================
        // 3. متغيرات الحالة العامة (Status & Loading)
        // =========================================================================

        private bool _isLoading = false;
        private string _statusMessage = string.Empty;
        private bool _isSuccess = false;

        // =========================================================================
        // 4. الحقول الأساسية للمستخدم (UserBase Fields)
        // =========================================================================

        private string _userFullName = string.Empty;
        private string _userName = string.Empty;
        private string _userPhone = string.Empty;
        private string _userEmail = string.Empty;
        private string _userPassword = string.Empty;
        private int _selectedRoleId = 0;
        private string _gender = "ذكر";
        private DateTime? _birthDate = new DateTime(1995, 1, 1);
        private string _userAddress = string.Empty;

        // =========================================================================
        // 5. الحقول المهنية والطبية (Employee Fields)
        // =========================================================================

        private string _medicalLicenseNumber = string.Empty;
        private string _qualification = string.Empty;
        private string _specialization = string.Empty;
        private string _emergencyContactPhone = string.Empty;
        private string _notes = string.Empty;

        // =========================================================================
        // 6. الخصائص العامة المربوطة بالواجهة (Properties)
        // =========================================================================

        public string UserFullName
        {
            get => _userFullName;
            set
            {
                _userFullName = value ?? string.Empty;
                OnPropertyChanged();
                SaveEmployeeCommand?.RaiseCanExecuteChanged();
            }
        }

        public string UserName
        {
            get => _userName;
            set
            {
                _userName = value?.Trim().ToLower() ?? string.Empty;
                OnPropertyChanged();
                SaveEmployeeCommand?.RaiseCanExecuteChanged();
            }
        }

        public string UserPhone
        {
            get => _userPhone;
            set
            {
                _userPhone = value ?? string.Empty;
                OnPropertyChanged();
                SaveEmployeeCommand?.RaiseCanExecuteChanged();
            }
        }

        public string UserEmail
        {
            get => _userEmail;
            set
            {
                _userEmail = value ?? string.Empty;
                OnPropertyChanged();
                SaveEmployeeCommand?.RaiseCanExecuteChanged();
            }
        }

        public string UserPassword
        {
            get => _userPassword;
            set
            {
                _userPassword = value ?? string.Empty;
                OnPropertyChanged();
                SaveEmployeeCommand?.RaiseCanExecuteChanged();
            }
        }

        /// <summary>
        /// رقم الدور الذي اختاره المستخدم من قائمة الأدوار النشطة.
        /// القيمة صفر تعني أنه لم يتم اختيار دور.
        /// </summary>
        public int SelectedRoleId
        {
            get => _selectedRoleId;
            set
            {
                _selectedRoleId = value;
                OnPropertyChanged();
                SaveEmployeeCommand?.RaiseCanExecuteChanged();
            }
        }

        public ObservableCollection<string> GendersList { get; } =
            new() { "ذكر", "أنثى" };

        public string Gender
        {
            get => _gender;
            set
            {
                if (_gender != value)
                {
                    _gender = value;
                    OnPropertyChanged();
                }
            }
        }

        public DateTime? BirthDate
        {
            get => _birthDate;
            set
            {
                _birthDate = value;
                OnPropertyChanged();
                SaveEmployeeCommand?.RaiseCanExecuteChanged();
            }
        }

        public string UserAddress
        {
            get => _userAddress;
            set
            {
                _userAddress = value ?? string.Empty;
                OnPropertyChanged();
                SaveEmployeeCommand?.RaiseCanExecuteChanged();
            }
        }

        public string MedicalLicenseNumber
        {
            get => _medicalLicenseNumber;
            set
            {
                _medicalLicenseNumber = value ?? string.Empty;
                OnPropertyChanged();
                SaveEmployeeCommand?.RaiseCanExecuteChanged();
            }
        }

        public string Qualification
        {
            get => _qualification;
            set
            {
                _qualification = value ?? string.Empty;
                OnPropertyChanged();
            }
        }

        public string Specialization
        {
            get => _specialization;
            set
            {
                _specialization = value ?? string.Empty;
                OnPropertyChanged();
            }
        }

        public string EmergencyContactPhone
        {
            get => _emergencyContactPhone;
            set
            {
                _emergencyContactPhone = value ?? string.Empty;
                OnPropertyChanged();
            }
        }

        public string Notes
        {
            get => _notes;
            set
            {
                _notes = value ?? string.Empty;
                OnPropertyChanged();
            }
        }

        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                if (_isLoading != value)
                {
                    _isLoading = value;
                    OnPropertyChanged();
                    SaveEmployeeCommand?.RaiseCanExecuteChanged();
                }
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

        // =========================================================================
        // 7. القوائم المنسدلة والأوامر (Commands & Collections)
        // =========================================================================

        /// <summary>
        /// قائمة الأدوار النشطة التي يسمح بإسنادها للموظف.
        /// يتم تحميلها من RoleService.
        /// </summary>
        public ObservableCollection<RoleResponseModel> RolesList { get; } = new();

        public RelayCommand SaveEmployeeCommand { get; }
        public RelayCommand CancelCommand { get; }
        public RelayCommand ResetFormCommand { get; }

        // =========================================================================
        // 8. دالة البناء (Constructor)
        // =========================================================================

        public CreateEmployeeViewModel()
        {
            // تهيئة خدمة الموظفين
            _employeeService = new EmployeeService();

            // تهيئة خدمة الأدوار
            _roleService = new RoleService();

            // أمر حفظ الموظف
            SaveEmployeeCommand = new RelayCommand(
                executeAsync: async _ => await ExecuteSaveEmployeeAsync(),
                canExecute: _ => CanSaveEmployee()
            );

            // أمر إعادة ضبط النموذج
            ResetFormCommand = new RelayCommand(
                _ => ResetForm()
            );

            // أمر إلغاء وإغلاق النافذة
            CancelCommand = new RelayCommand(param =>
            {
                ResetForm();

                if (param is Window window)
                {
                    window.Close();
                }
            });

            // تحميل الأدوار النشطة التابعة للمنشأة الحالية
            _ = LoadFacilityRolesAsync();
        }

        // =========================================================================
        // 9. تحميل الأدوار النشطة التابعة للمنشأة الحالية
        // =========================================================================

        /// <summary>
        /// جلب الأدوار النشطة من RoleService لتعبئة ComboBox.
        /// يعتمد الخادم على عضوية المستخدم الحالية لتحديد المنشأة.
        /// </summary>
        private async Task LoadFacilityRolesAsync()
        {
            // التأكد من امتلاك صلاحية إضافة الموظف
            if (!CanCreateEmployee)
            {
                RolesList.Clear();
                return;
            }

            IsLoading = true;

            try
            {
                // طلب الأدوار النشطة من RoleService
                var (success, data, errorMessage) =
                    await _roleService.GetActiveRolesForEmployeeAsync();

                // تفريغ القائمة القديمة
                RolesList.Clear();

                if (!success || data == null)
                {
                    ToastNotificationWindow.ShowToast(
                        $"تعذر تحميل الأدوار: {errorMessage}",
                        isError: true
                    );

                    return;
                }

                // إضافة الأدوار المستلمة من السيرفر إلى القائمة
                // السيرفر مسؤول عن إرجاع الأدوار النشطة فقط.
                foreach (var role in data)
                {
                    RolesList.Add(role);
                }

                // التأكد من توفر أدوار للاختيار
                if (RolesList.Count == 0)
                {
                    ToastNotificationWindow.ShowToast(
                        "لا توجد أدوار نشطة في المنشأة الحالية.",
                        isError: true
                    );
                }

                // عدم اختيار أي دور تلقائياً
                SelectedRoleId = 0;
            }
            catch (Exception ex)
            {
                ToastNotificationWindow.ShowToast(
                    $"حدث خطأ أثناء تحميل الأدوار: {ex.Message}",
                    isError: true
                );
            }
            finally
            {
                // إعادة حالة التحميل إلى وضعها الطبيعي
                IsLoading = false;
            }
        }

        // =========================================================================
        // 10. التحقق من صلاحية الحفظ واكتمال الحقول الأساسية
        // =========================================================================

        /// <summary>
        /// لا يسمح بالحفظ إلا عند امتلاك الصلاحية واكتمال البيانات الأساسية
        /// واختيار دور موجود في قائمة الأدوار المحملة.
        /// </summary>
        private bool CanSaveEmployee()
        {
            return CanCreateEmployee &&
                   !HasErrors &&
                   !IsLoading &&
                   SelectedRoleId > 0 &&
                   RolesList.Any(role => role.RoleId == SelectedRoleId) &&
                   !string.IsNullOrWhiteSpace(UserFullName) &&
                   !string.IsNullOrWhiteSpace(UserName) &&
                   !string.IsNullOrWhiteSpace(UserPhone) &&
                   !string.IsNullOrWhiteSpace(UserEmail) &&
                   !string.IsNullOrWhiteSpace(UserPassword);
        }

        // =========================================================================
        // 11. تنفيذ تسجيل الموظف وإرسال الطلب إلى Backend
        // =========================================================================

        /// <summary>
        /// إرسال بيانات الموظف إلى FastAPI ومعالجة الاستجابة.
        /// </summary>
        private async Task ExecuteSaveEmployeeAsync()
        {
            // التحقق من صلاحية الإضافة قبل تنفيذ العملية
            if (!CanCreateEmployee)
            {
                ToastNotificationWindow.ShowToast(
                    "ليس لديك صلاحية إضافة موظف جديد.",
                    isError: true
                );

                return;
            }

            // التأكد من أن الدور المختار موجود ضمن القائمة المحملة
            if (!RolesList.Any(role => role.RoleId == SelectedRoleId))
            {
                ToastNotificationWindow.ShowToast(
                    "يرجى اختيار دور وظيفي نشط من القائمة.",
                    isError: true
                );

                return;
            }

            StatusMessage = string.Empty;
            IsLoading = true;

            try
            {
                // تحويل قيمة الجنس من العربية إلى القيم المعتمدة في FastAPI
                string apiGender = this.Gender == "أنثى"
                    ? "Female"
                    : "Male";

                // تجهيز كائن الطلب الموحد
                // FacilityId لا يُرسل من WPF؛ الخادم يستخرجه من عضوية المستخدم.
                var registrationRequest = new EmployeeRegistrationRequestModel
                {
                    User = new UserBaseModel
                    {
                        UserFullName = this.UserFullName.Trim(),
                        UserName = this.UserName.Trim(),
                        UserPhone = this.UserPhone.Trim(),
                        UserEmail = this.UserEmail.Trim(),
                        UserPassword = this.UserPassword,
                        RoleId = this.SelectedRoleId,
                        Gender = apiGender,
                        BirthDate = this.BirthDate?.ToString(
                            "yyyy-MM-dd",
                            CultureInfo.InvariantCulture
                        ),
                        UserAdress = string.IsNullOrWhiteSpace(this.UserAddress)
                            ? null
                            : this.UserAddress.Trim()
                    },

                    Employee = new CreateEmployeeModel
                    {
                        MedicalLicenseNumber =
                            string.IsNullOrWhiteSpace(this.MedicalLicenseNumber)
                                ? null
                                : this.MedicalLicenseNumber.Trim(),

                        Qualification =
                            string.IsNullOrWhiteSpace(this.Qualification)
                                ? null
                                : this.Qualification.Trim(),

                        Specialization =
                            string.IsNullOrWhiteSpace(this.Specialization)
                                ? null
                                : this.Specialization.Trim(),

                        EmergencyContactPhone =
                            string.IsNullOrWhiteSpace(this.EmergencyContactPhone)
                                ? null
                                : this.EmergencyContactPhone.Trim(),

                        Notes =
                            string.IsNullOrWhiteSpace(this.Notes)
                                ? null
                                : this.Notes.Trim()
                    }
                };

                // إرسال طلب التسجيل من خلال EmployeeService
                var (success, data, error) =
                    await _employeeService.CreateEmployeeAsync(registrationRequest);

                if (success && data != null)
                {
                    IsSuccess = true;

                    StatusMessage =
                        $"تم تسجيل الموظف ({this.UserFullName.Trim()}) بنجاح!";

                    // استخراج اسم الدور الذي اختاره المستخدم
                    string selectedRoleName =
                        RolesList.FirstOrDefault(
                            role => role.RoleId == this.SelectedRoleId
                        )?.RoleName ?? "غير محدد";

                    // تجهيز صف الموظف الجديد لإدراجه في الجدول المحلي
                    CreatedEmployee = new EmployeeListModel
                    {
                        EmployeeId = data.EmployeeId,
                        UserFullName = this.UserFullName.Trim(),
                        Username = this.UserName.Trim(),
                        RoleName = selectedRoleName,

                        Specialization =
                            string.IsNullOrWhiteSpace(this.Specialization)
                                ? null
                                : this.Specialization.Trim(),

                        MedicalLicenseNumber =
                            string.IsNullOrWhiteSpace(this.MedicalLicenseNumber)
                                ? null
                                : this.MedicalLicenseNumber.Trim(),

                        UserPhone = this.UserPhone.Trim(),
                        UserEmail = this.UserEmail.Trim(),
                        EmployeeStatus = "Active"
                    };

                    // إشعار نجاح التسجيل
                    ToastNotificationWindow.ShowToast(
                        $"تم تسجيل الموظف \"{this.UserFullName.Trim()}\" بنجاح"
                    );

                    // إغلاق النافذة وإرجاع نتيجة النجاح
                    CloseWithSuccess?.Invoke();
                }
                else
                {
                    IsSuccess = false;
                    StatusMessage = error;

                    ToastNotificationWindow.ShowToast(
                        error,
                        isError: true
                    );
                }
            }
            catch (Exception ex)
            {
                IsSuccess = false;
                StatusMessage = ex.Message;

                ToastNotificationWindow.ShowToast(
                    $"حدث خطأ أثناء تسجيل الموظف: {ex.Message}",
                    isError: true
                );
            }
            finally
            {
                // إعادة حالة التحميل سواء نجحت العملية أو فشلت
                IsLoading = false;
            }
        }

        // =========================================================================
        // 12. إعادة ضبط نموذج إضافة الموظف
        // =========================================================================

        /// <summary>
        /// تفريغ الحقول وإعادة ضبط الأخطاء دون حذف الأدوار المحملة.
        /// </summary>
        public void ResetForm()
        {
            UserFullName = string.Empty;
            UserName = string.Empty;
            UserPhone = string.Empty;
            UserEmail = string.Empty;
            UserPassword = string.Empty;

            // يجب اختيار الدور يدوياً بعد إعادة ضبط النموذج
            SelectedRoleId = 0;

            Gender = "ذكر";
            BirthDate = new DateTime(1995, 1, 1);
            UserAddress = string.Empty;

            MedicalLicenseNumber = string.Empty;
            Qualification = string.Empty;
            Specialization = string.Empty;
            EmergencyContactPhone = string.Empty;
            Notes = string.Empty;

            // إعادة ضبط حالة الرسائل
            StatusMessage = string.Empty;
            IsSuccess = false;

            // إزالة أخطاء التحقق السابقة
            ClearErrors(nameof(UserFullName));
            ClearErrors(nameof(UserName));
            ClearErrors(nameof(UserPhone));
            ClearErrors(nameof(UserEmail));
            ClearErrors(nameof(UserPassword));
            ClearErrors(nameof(SelectedRoleId));
            ClearErrors(nameof(UserAddress));

            SaveEmployeeCommand?.RaiseCanExecuteChanged();
        }
    }
}
