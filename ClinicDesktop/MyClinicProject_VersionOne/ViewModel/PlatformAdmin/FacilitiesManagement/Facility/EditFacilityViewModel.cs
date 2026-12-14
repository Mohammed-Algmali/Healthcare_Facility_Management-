
// ==============================================================================
// نموذج العرض الخاص بشاشة تعديل بيانات المنشأة (EditFacilityViewModel)
//
// المسؤوليات الرئيسية:
// 1. استقبال بيانات المنشأة الحالية وتعبئة جميع حقول الواجهة والقوائم المنسدلة.
// 2. عكس صلاحيات التعديل الديناميكية (ACTION و FIELD) القادمة من PermissionService
//    عبر UserSession لقفل الحقول غير المصرّح بها وإخفاء زر الحفظ عند غياب الصلاحية.
// 3. التحقق الفوري من صحة المدخلات للحقول المسموح للمستخدم بتعديلها فقط.
// 4. بناء طلب تحديث جزئي (Patch Request) يرسل الحقول المتغيرة والمسموح بها فقط
//    لضمان التوافق الكامل مع حماية الحقول في FastAPI ومنع أخطاء 403 Forbidden.
// 5. استدعاء خدمة التحديث وعرض الإشعارات المناسبة وتحديث النتيجة للنافذة المستدعية.
// ==============================================================================

using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using MyClinicProject_VersionOne.Command;
using MyClinicProject_VersionOne.Model.Enums;
using MyClinicProject_VersionOne.Model.PlatformAdmin.FacilitiesManagement.Facility;
using MyClinicProject_VersionOne.Services;

namespace MyClinicProject_VersionOne.ViewModel.PlatformAdmin.FacilitiesManagement.Facility
{
    /// <summary>
    /// ViewModel لإدارة عرض وتعديل تفاصيل منشأة طبية محددة وفق نمط MVVM
    /// مع تطبيق نظام الصلاحيات الديناميكي على مستوى العملية والحقل.
    /// </summary>
    public class EditFacilityViewModel : ViewModelBase
    {
        // خدمة التواصل مع نقاط نهاية المنشآت في خادم FastAPI
        private readonly FacilityService _facilityService = new();

        // نسخة مرجعية من بيانات المنشأة قبل التعديل تُستخدم لحساب الفروقات فقط عند الحفظ
        private readonly FacilityResponseModel _originalFacility;

        /// <summary>
        /// يحتفظ ببيانات المنشأة المحدّثة العائدة من السيرفر بعد نجاح الحفظ،
        /// لتتمكن شاشة القائمة من تحديث الصف مباشرة دون إعادة تحميل كامل عند الحاجة.
        /// </summary>
        public FacilityResponseModel? UpdatedFacility { get; private set; }


        // =====================================================================
        // 1. خصائص الصلاحيات الديناميكية للواجهة (Dynamic Field-Level RBAC)
        //    تُقرأ مباشرة من UserSession وتُربط بحقول وزر الحفظ في EditFacilityView.xaml
        // =====================================================================

        /// <summary>صلاحية التعديل العامة على المنشأة (facilities.update) — تتحكم بإظهار وتفعيل زر الحفظ.</summary>
        public bool CanUpdateFacility => UserSession.HasPermission(PermissionCodes.Facilities.Update);

        /// <summary>صلاحية تعديل اسم المنشأة (facilities.update.name).</summary>
        public bool CanEditName => UserSession.HasPermission(PermissionCodes.Facilities.UpdateName);

        /// <summary>قفل حقل «اسم المنشأة» للقراءة فقط عند غياب الصلاحية.</summary>
        public bool IsNameReadOnly => !CanEditName;

        /// <summary>صلاحية تعديل رمز المنشأة (facilities.update.code).</summary>
        public bool CanEditCode => UserSession.HasPermission(PermissionCodes.Facilities.UpdateCode);

        /// <summary>قفل حقل «رمز المنشأة» للقراءة فقط عند غياب الصلاحية.</summary>
        public bool IsCodeReadOnly => !CanEditCode;

        /// <summary>صلاحية تعديل نوع المنشأة (facilities.update.type) — تُربط بـ ComboBox.IsEnabled.</summary>
        public bool CanEditType => UserSession.HasPermission(PermissionCodes.Facilities.UpdateType);

        /// <summary>صلاحية تعديل رقم الترخيص (facilities.update.license_number).</summary>
        public bool CanEditLicenseNumber => UserSession.HasPermission(PermissionCodes.Facilities.UpdateLicenseNumber);

        /// <summary>قفل حقل «رقم الترخيص» للقراءة فقط عند غياب الصلاحية.</summary>
        public bool IsLicenseNumberReadOnly => !CanEditLicenseNumber;

        /// <summary>صلاحية تعديل تاريخ إصدار الترخيص (facilities.update.license_issue_date).</summary>
        public bool CanEditLicenseIssueDate => UserSession.HasPermission(PermissionCodes.Facilities.UpdateLicenseIssueDate);

        /// <summary>صلاحية تعديل تاريخ انتهاء الترخيص (facilities.update.license_expiry_date).</summary>
        public bool CanEditLicenseExpiryDate => UserSession.HasPermission(PermissionCodes.Facilities.UpdateLicenseExpiryDate);

        /// <summary>صلاحية تعديل الدولة (facilities.update.country) — تُربط بـ ComboBox.IsEnabled.</summary>
        public bool CanEditCountry => UserSession.HasPermission(PermissionCodes.Facilities.UpdateCountry);

        /// <summary>صلاحية تعديل المحافظة / المدينة (facilities.update.city) — تُربط بـ ComboBox.IsEnabled.</summary>
        public bool CanEditCity => UserSession.HasPermission(PermissionCodes.Facilities.UpdateCity);

        /// <summary>صلاحية تعديل العنوان التفصيلي (facilities.update.address).</summary>
        public bool CanEditAddress => UserSession.HasPermission(PermissionCodes.Facilities.UpdateAddress);

        /// <summary>قفل حقل «العنوان التفصيلي» للقراءة فقط عند غياب الصلاحية.</summary>
        public bool IsAddressReadOnly => !CanEditAddress;

        /// <summary>صلاحية تعديل رقم الهاتف (facilities.update.phone).</summary>
        public bool CanEditPhone => UserSession.HasPermission(PermissionCodes.Facilities.UpdatePhone);

        /// <summary>قفل حقل «رقم الهاتف» للقراءة فقط عند غياب الصلاحية.</summary>
        public bool IsPhoneReadOnly => !CanEditPhone;

        /// <summary>صلاحية تعديل البريد الإلكتروني (facilities.update.email).</summary>
        public bool CanEditEmail => UserSession.HasPermission(PermissionCodes.Facilities.UpdateEmail);

        /// <summary>قفل حقل «البريد الإلكتروني» للقراءة فقط عند غياب الصلاحية.</summary>
        public bool IsEmailReadOnly => !CanEditEmail;

        /// <summary>صلاحية تعديل الموقع الإلكتروني (facilities.update.website).</summary>
        public bool CanEditWebsite => UserSession.HasPermission(PermissionCodes.Facilities.UpdateWebsite);

        /// <summary>قفل حقل «الموقع الإلكتروني» للقراءة فقط عند غياب الصلاحية.</summary>
        public bool IsWebsiteReadOnly => !CanEditWebsite;

        /// <summary>صلاحية تعديل حالة المنشأة (facilities.update.status) — تُربط بـ ComboBox.IsEnabled.</summary>
        public bool CanEditStatus => UserSession.HasPermission(PermissionCodes.Facilities.UpdateStatus);


        // =====================================================================
        // 2. خصائص بيانات المنشأة المربوطة بالواجهة (Data Binding Properties)
        // =====================================================================

        /// <summary>معرف المنشأة في قاعدة البيانات (للقراءة فقط).</summary>
        public int FacilityId { get; private set; }

        private DateTime? _createdAt;
        /// <summary>تاريخ إنشاء المنشأة (يُعرض منسقاً في XAML عبر StringFormat='yyyy-MM-dd').</summary>
        public DateTime? CreatedAt
        {
            get => _createdAt;
            set { _createdAt = value; OnPropertyChanged(); }
        }

        private string _facilityStatus = string.Empty;
        /// <summary>الحالة التشغيلية للمنشأة (Active / Inactive / Suspended).</summary>
        public string FacilityStatus
        {
            get => _facilityStatus;
            set { _facilityStatus = value ?? string.Empty; OnPropertyChanged(); }
        }

        /// <summary>قائمة الحالات المتاحة للعرض في القائمة المنسدلة لحالة المنشأة.</summary>
        public ObservableCollection<string> FacilityStatusesList { get; } = new()
        {
            "Active",
            "Inactive",
            "Suspended"
        };

        private string _facilityCode = string.Empty;
        /// <summary>الرمز المختصر الفريد للمنشأة.</summary>
        public string FacilityCode
        {
            get => _facilityCode;
            set { _facilityCode = value ?? string.Empty; OnPropertyChanged(); }
        }

        private string _facilityName = string.Empty;
        /// <summary>اسم المنشأة الرسمي مع تفعيل التحقق الفوري عند امتلاك صلاحية تعديله.</summary>
        public string FacilityName
        {
            get => _facilityName;
            set
            {
                _facilityName = value ?? string.Empty;
                OnPropertyChanged();

                // التحقق من صحة الاسم فقط إذا كان المستخدم يملك صلاحية تعديله
                ValidateProperty(
                    nameof(FacilityName),
                    CanEditName ? Validations.ValidateTextField(_facilityName, "اسم المنشأة") : string.Empty
                );
                SaveCommand?.RaiseCanExecuteChanged();
            }
        }

        private FacilityTypes _selectedFacilityType;
        /// <summary>نوع المنشأة المحدد حالياً من التعداد FacilityTypes.</summary>
        public FacilityTypes SelectedFacilityType
        {
            get => _selectedFacilityType;
            set
            {
                if (_selectedFacilityType != value)
                {
                    _selectedFacilityType = value;
                    OnPropertyChanged();
                }
            }
        }

        /// <summary>قائمة أنواع المنشآت المسموح اختيارها في الـ ComboBox.</summary>
        public ObservableCollection<FacilityTypes> FacilityTypesList { get; }

        /// <summary>قائمة الدول المتاحة للاختيار في الواجهة.</summary>
        public ObservableCollection<string> CountriesList { get; } = new()
        {
            "اليمن",
            "السعودية",
            "الإمارات",
            "عُمان",
            "الأردن",
            "مصر"
        };

        /// <summary>قائمة المحافظات والمدن المتاحة للاختيار في الواجهة.</summary>
        public ObservableCollection<string> CitiesList { get; } = new()
        {
            "صنعاء",
            "عدن",
            "تعز",
            "إب",
            "الحديدة",
            "حضرموت",
            "البيضاء",
            "ذمار",
            "مأرب"
        };

        private string _facilityLicenseNumber = string.Empty;
        /// <summary>رقم الترخيص الرسمي للمنشأة.</summary>
        public string FacilityLicenseNumber
        {
            get => _facilityLicenseNumber;
            set { _facilityLicenseNumber = value ?? string.Empty; OnPropertyChanged(); }
        }

        private DateTime? _licenseIssueDate;
        /// <summary>تاريخ إصدار الترخيص (يرتبط بأداة DatePicker ويعيد فحص علاقة التاريخين).</summary>
        public DateTime? LicenseIssueDate
        {
            get => _licenseIssueDate;
            set
            {
                if (_licenseIssueDate != value)
                {
                    _licenseIssueDate = value;
                    OnPropertyChanged();
                    ValidateLicenseDates();
                    SaveCommand?.RaiseCanExecuteChanged();
                }
            }
        }

        private DateTime? _licenseExpiryDate;
        /// <summary>تاريخ انتهاء الترخيص (يجب أن يكون لاحقاً لتاريخ الإصدار).</summary>
        public DateTime? LicenseExpiryDate
        {
            get => _licenseExpiryDate;
            set
            {
                if (_licenseExpiryDate != value)
                {
                    _licenseExpiryDate = value;
                    OnPropertyChanged();
                    ValidateLicenseDates();
                    SaveCommand?.RaiseCanExecuteChanged();
                }
            }
        }

        private string _facilityCountry = string.Empty;
        /// <summary>الدولة المحددة للمنشأة.</summary>
        public string FacilityCountry
        {
            get => _facilityCountry;
            set { _facilityCountry = value ?? string.Empty; OnPropertyChanged(); }
        }

        private string _facilityCity = string.Empty;
        /// <summary>المحافظة أو المدينة المحددة للمنشأة.</summary>
        public string FacilityCity
        {
            get => _facilityCity;
            set { _facilityCity = value ?? string.Empty; OnPropertyChanged(); }
        }

        private string _facilityAddress = string.Empty;
        /// <summary>العنوان التفصيلي للمنشأة.</summary>
        public string FacilityAddress
        {
            get => _facilityAddress;
            set { _facilityAddress = value ?? string.Empty; OnPropertyChanged(); }
        }

        private string _facilityPhone = string.Empty;
        /// <summary>رقم هاتف المنشأة مع التحقق الفوري عند امتلاك صلاحية تعديله.</summary>
        public string FacilityPhone
        {
            get => _facilityPhone;
            set
            {
                _facilityPhone = value ?? string.Empty;
                OnPropertyChanged();

                // التحقق من صيغة الهاتف فقط إذا كان المستخدم يملك صلاحية تعديله
                ValidateProperty(
                    nameof(FacilityPhone),
                    CanEditPhone ? Validations.ValidatePhone(_facilityPhone) : string.Empty
                );
                SaveCommand?.RaiseCanExecuteChanged();
            }
        }

        private string _facilityEmail = string.Empty;
        /// <summary>البريد الإلكتروني للمنشأة (اختياري؛ يُفحص فقط عند الإدخال وامتلاك صلاحية تعديله).</summary>
        public string FacilityEmail
        {
            get => _facilityEmail;
            set
            {
                _facilityEmail = value ?? string.Empty;
                OnPropertyChanged();

                // تجاهل فحص البريد إذا كان الحقل مقفولاً أو فارغاً
                var emailError = (!CanEditEmail || string.IsNullOrWhiteSpace(_facilityEmail))
                    ? string.Empty
                    : Validations.ValidateEmail(_facilityEmail);

                ValidateProperty(nameof(FacilityEmail), emailError);
                SaveCommand?.RaiseCanExecuteChanged();
            }
        }

        private string _facilityWebSite = string.Empty;
        /// <summary>رابط الموقع الإلكتروني الرسمي للمنشأة.</summary>
        public string FacilityWebSite
        {
            get => _facilityWebSite;
            set { _facilityWebSite = value ?? string.Empty; OnPropertyChanged(); }
        }


        // =====================================================================
        // 3. خصائص حالة التنفيذ والتغذية الراجعة للمستخدم (UI State)
        // =====================================================================

        private bool _isLoading;
        /// <summary>مؤشر انشغال الشاشة أثناء الاتصال بالسيرفر (يعطّل زر الحفظ تلقائياً لمنع التكرار).</summary>
        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                if (_isLoading == value) return;
                _isLoading = value;
                OnPropertyChanged();
                SaveCommand?.RaiseCanExecuteChanged();
            }
        }

        private bool _isSuccess;
        /// <summary>مؤشر نجاح آخر عملية حفظ تم تنفيذها.</summary>
        public bool IsSuccess
        {
            get => _isSuccess;
            set { _isSuccess = value; OnPropertyChanged(); }
        }

        private string _statusMessage = string.Empty;
        /// <summary>نص رسالة الحالة أو الخطأ المرتبط بآخر عملية.</summary>
        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value ?? string.Empty; OnPropertyChanged(); }
        }


        // =====================================================================
        // 4. الأوامر المربوطة بأزرار الشاشة (RelayCommand)
        // =====================================================================

        /// <summary>أمر حفظ التعديلات وإرسال الحقول المسموحة والمتغيرة فقط إلى السيرفر.</summary>
        public RelayCommand SaveCommand { get; }

        /// <summary>أمر إلغاء التعديل وإغلاق النافذة.</summary>
        public RelayCommand CancelCommand { get; }


        // =====================================================================
        // 5. الباني (Constructor) — تهيئة القوائم وتعبئة الحقول من بيانات السيرفر
        // =====================================================================

        public EditFacilityViewModel(FacilityResponseModel facility)
        {
            // حفظ النسخة الأصلية والتأكد من عدم تمرير كائن فارغ
            _originalFacility = facility ?? throw new ArgumentNullException(nameof(facility));

            // استبعاد نوع "Platform" من القائمة المنسدلة لجميع المنشآت باستثناء منشأة المنصة نفسها
            var isCurrentPlatform = string.Equals(facility.FacilityType, "Platform", StringComparison.OrdinalIgnoreCase);
            var enumValues = Enum.GetValues(typeof(FacilityTypes))
                                 .Cast<FacilityTypes>()
                                 .Where(t => isCurrentPlatform || !string.Equals(t.ToString(), "Platform", StringComparison.OrdinalIgnoreCase));
            FacilityTypesList = new ObservableCollection<FacilityTypes>(enumValues);

            // تعبئة المعرف وتاريخ الإنشاء
            FacilityId = facility.FacilityId;
            CreatedAt = facility.CreatedAt;

            // ضمان وجود الحالة الحالية ضمن القائمة المنسدلة حتى لا يظهر الحقل فارغاً
            if (!string.IsNullOrWhiteSpace(facility.FacilityStatus) && !FacilityStatusesList.Contains(facility.FacilityStatus))
                FacilityStatusesList.Add(facility.FacilityStatus);
            FacilityStatus = facility.FacilityStatus ?? string.Empty;

            // تعبئة بيانات الهوية والترخيص
            FacilityCode = facility.FacilityCode ?? string.Empty;
            FacilityName = facility.FacilityName ?? string.Empty;

            // تحويل نص نوع المنشأة القادم من السيرفر (مثل "Hospital") إلى قيمة التعداد المقابلة
            if (Enum.TryParse<FacilityTypes>(facility.FacilityType, ignoreCase: true, out var parsedType))
                SelectedFacilityType = parsedType;
            else
                SelectedFacilityType = FacilityTypesList.FirstOrDefault();

            FacilityLicenseNumber = facility.FacilityLicenseNumber ?? string.Empty;
            LicenseIssueDate = facility.FacilityLicenseIssueDate;
            LicenseExpiryDate = facility.FacilityLicenseExpiryDate;

            // ضمان وجود الدولة والمدينة القادمتين من السيرفر داخل القوائم المنسدلة
            if (!string.IsNullOrWhiteSpace(facility.FacilityCountry) && !CountriesList.Contains(facility.FacilityCountry))
                CountriesList.Add(facility.FacilityCountry);
            if (!string.IsNullOrWhiteSpace(facility.FacilityCity) && !CitiesList.Contains(facility.FacilityCity))
                CitiesList.Add(facility.FacilityCity);

            // تعبئة بيانات الموقع والتواصل
            FacilityCountry = facility.FacilityCountry ?? string.Empty;
            FacilityCity = facility.FacilityCity ?? string.Empty;
            FacilityAddress = facility.FacilityAddress ?? string.Empty;
            FacilityPhone = facility.FacilityPhone ?? string.Empty;
            FacilityEmail = facility.FacilityEmail ?? string.Empty;
            FacilityWebSite = facility.FacilityWebsiteUrl ?? string.Empty;

            // ربط الأوامر بـ RelayCommand مع تفعيل التحقق من الصلاحيات والشروط في canExecute
            SaveCommand = new RelayCommand(
                executeAsync: async param => await ExecuteUpdateFacilityAsync(param),
                canExecute: _ => CanSaveFacility()
            );

            CancelCommand = new RelayCommand(param => ExecuteCancel(param));
        }


        // =====================================================================
        // 6. دوال التحقق من الصحة وشروط تفعيل الحفظ (Validation)
        // =====================================================================

        /// <summary>
        /// التحقق من تواريخ الترخيص فقط إذا كان المستخدم يملك صلاحية تعديل أحدهما،
        /// لمنع تعطّل الحفظ بسبب حقل تاريخ مقفول على الدور الحالي.
        /// </summary>
        private void ValidateLicenseDates()
        {
            if (!CanEditLicenseIssueDate && !CanEditLicenseExpiryDate)
            {
                ValidateProperty(nameof(LicenseIssueDate), string.Empty);
                ValidateProperty(nameof(LicenseExpiryDate), string.Empty);
                return;
            }

            var issueError = (CanEditLicenseIssueDate && _licenseIssueDate == null)
                ? "تاريخ إصدار الترخيص مطلوب."
                : string.Empty;

            string expiryError = string.Empty;
            if (CanEditLicenseExpiryDate && _licenseExpiryDate == null)
                expiryError = "تاريخ انتهاء الترخيص مطلوب.";
            else if (_licenseIssueDate != null && _licenseExpiryDate != null && _licenseExpiryDate <= _licenseIssueDate)
                expiryError = "يجب أن يكون تاريخ انتهاء الترخيص بعد تاريخ الإصدار.";

            ValidateProperty(nameof(LicenseIssueDate), issueError);
            ValidateProperty(nameof(LicenseExpiryDate), expiryError);
        }

        /// <summary>
        /// تحديد ما إذا كان زر الحفظ مفعّلاً:
        /// امتلاك صلاحية التعديل العامة، عدم وجود أخطاء أو تحميل جارٍ، واكتمال الحقول الإلزامية المسموح بتعديلها فقط.
        /// </summary>
        private bool CanSaveFacility()
        {
            return CanUpdateFacility &&
                   !HasErrors &&
                   !IsLoading &&
                   (!CanEditName || !string.IsNullOrWhiteSpace(FacilityName)) &&
                   (!CanEditPhone || !string.IsNullOrWhiteSpace(FacilityPhone)) &&
                   (!CanEditLicenseIssueDate || LicenseIssueDate.HasValue) &&
                   (!CanEditLicenseExpiryDate || LicenseExpiryDate.HasValue);
        }


        // =====================================================================
        // 7. بناء طلب التحديث الجزئي وتنفيذ الحفظ والإلغاء (Field-Protected Patch)
        // =====================================================================

        /// <summary>
        /// مقارنة القيم الحالية في الواجهة مع النسخة الأصلية لبناء كائن UpdateFacilityModel
        /// يحتوي فقط على الحقول التي تغيّرت ويمتلك المستخدم صلاحية تعديلها فعلياً.
        /// </summary>
        /// <returns>كائن الطلب المعدّل وقيمة منطقية تحدد وجود تغييرات من عدمه.</returns>
        private (UpdateFacilityModel Request, bool HasChanges) BuildPatchRequest()
        {
            var req = new UpdateFacilityModel();
            var hasChanges = false;

            if (!CanUpdateFacility)
                return (req, false);

            // دالة مساعدة لتوحيد النصوص الاختيارية (تحويل الفراغ إلى null وحذف المسافات الطرفية)
            static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

            // 1. اسم المنشأة (facilities.update.name)
            if (CanEditName)
            {
                var newName = FacilityName.Trim();
                if (newName != (_originalFacility.FacilityName ?? string.Empty).Trim())
                { req.FacilityName = newName; hasChanges = true; }
            }

            // 2. نوع المنشأة (facilities.update.type)
            if (CanEditType)
            {
                var newType = SelectedFacilityType.ToString();
                if (!string.Equals(newType, _originalFacility.FacilityType, StringComparison.OrdinalIgnoreCase))
                { req.FacilityType = newType; hasChanges = true; }
            }

            // 3. رمز المنشأة (facilities.update.code)
            if (CanEditCode)
            {
                var newCode = FacilityCode.Trim();
                if (newCode != (_originalFacility.FacilityCode ?? string.Empty).Trim())
                { req.FacilityCode = newCode; hasChanges = true; }
            }

            // 4. رقم الترخيص (facilities.update.license_number)
            if (CanEditLicenseNumber)
            {
                var newLicense = FacilityLicenseNumber.Trim();
                if (newLicense != (_originalFacility.FacilityLicenseNumber ?? string.Empty).Trim())
                { req.FacilityLicenseNumber = newLicense; hasChanges = true; }
            }

            // 5. تاريخ إصدار الترخيص (facilities.update.license_issue_date)
            if (CanEditLicenseIssueDate && LicenseIssueDate?.Date != _originalFacility.FacilityLicenseIssueDate?.Date)
            { req.FacilityLicenseIssueDate = LicenseIssueDate; hasChanges = true; }

            // 6. تاريخ انتهاء الترخيص (facilities.update.license_expiry_date)
            if (CanEditLicenseExpiryDate && LicenseExpiryDate?.Date != _originalFacility.FacilityLicenseExpiryDate?.Date)
            { req.FacilityLicenseExpiryDate = LicenseExpiryDate; hasChanges = true; }

            // 7. الدولة (facilities.update.country)
            if (CanEditCountry)
            {
                var newCountry = FacilityCountry.Trim();
                if (newCountry != (_originalFacility.FacilityCountry ?? string.Empty).Trim())
                { req.FacilityCountry = newCountry; hasChanges = true; }
            }

            // 8. المحافظة / المدينة (facilities.update.city)
            if (CanEditCity)
            {
                var newCity = FacilityCity.Trim();
                if (newCity != (_originalFacility.FacilityCity ?? string.Empty).Trim())
                { req.FacilityCity = newCity; hasChanges = true; }
            }

            // 9. العنوان التفصيلي (facilities.update.address)
            if (CanEditAddress)
            {
                var newAddress = FacilityAddress.Trim();
                if (newAddress != (_originalFacility.FacilityAddress ?? string.Empty).Trim())
                { req.FacilityAddress = newAddress; hasChanges = true; }
            }

            // 10. رقم الهاتف (facilities.update.phone)
            if (CanEditPhone)
            {
                var newPhone = FacilityPhone.Trim();
                if (newPhone != (_originalFacility.FacilityPhone ?? string.Empty).Trim())
                { req.FacilityPhone = newPhone; hasChanges = true; }
            }

            // 11. البريد الإلكتروني (facilities.update.email)
            if (CanEditEmail)
            {
                var newEmail = Clean(FacilityEmail);
                if (newEmail != Clean(_originalFacility.FacilityEmail))
                { req.FacilityEmail = newEmail; hasChanges = true; }
            }

            // 12. الموقع الإلكتروني (facilities.update.website)
            if (CanEditWebsite)
            {
                var newWeb = Clean(FacilityWebSite);
                if (newWeb != Clean(_originalFacility.FacilityWebsiteUrl))
                { req.FacilityWebsiteUrl = newWeb; hasChanges = true; }
            }

            // 13. حالة المنشأة (facilities.update.status)
            if (CanEditStatus)
            {
                var newStatus = FacilityStatus.Trim();
                if (!string.Equals(newStatus, _originalFacility.FacilityStatus, StringComparison.OrdinalIgnoreCase))
                { req.FacilityStatus = newStatus; hasChanges = true; }
            }

            return (req, hasChanges);
        }

        /// <summary>
        /// تنفيذ عملية حفظ التعديلات عبر استدعاء FacilityService وإغلاق النافذة عند النجاح.
        /// </summary>
        private async Task ExecuteUpdateFacilityAsync(object? windowObj)
        {
            // حماية إضافية تمنع تنفيذ التحديث عند غياب صلاحية facilities.update
            if (!CanUpdateFacility)
            {
                ToastNotificationWindow.ShowToast("ليس لديك صلاحية تعديل بيانات المنشأة.", isError: true);
                return;
            }

            // استخراج الحقول المتغيرة والمسموح بها فقط وإيقاف العملية إذا لم يُجرَ أي تعديل
            var (updateRequest, hasChanges) = BuildPatchRequest();
            if (!hasChanges)
            {
                ToastNotificationWindow.ShowToast("لم تقم بأي تعديل للحفظ.");
                return;
            }

            try
            {
                // تفعيل حالة التحميل وتفريغ رسالة الحالة السابقة
                StatusMessage = string.Empty;
                IsLoading = true;

                // إرسال طلب التحديث الجزئي إلى الباك-إند
                var (success, data, error) = await _facilityService.UpdateFacilityAsync(FacilityId, updateRequest);

                if (success && data != null)
                {
                    // حفظ البيانات المحدّثة وإظهار إشعار النجاح ثم إغلاق النافذة بنتيجة إيجابية
                    IsSuccess = true;
                    UpdatedFacility = data;
                    StatusMessage = $"تم تحديث بيانات المنشأة ({data.FacilityName}) بنجاح!";
                    ToastNotificationWindow.ShowToast(StatusMessage);

                    if (windowObj is Window win)
                    {
                        win.DialogResult = true;
                        win.Close();
                    }
                }
                else
                {
                    // عرض رسالة الخطأ القادمة من السيرفر (مثل أخطاء الصلاحيات 403 أو التحقق 422)
                    IsSuccess = false;
                    StatusMessage = error;
                    ToastNotificationWindow.ShowToast(error, isError: true);
                }
            }
            catch (Exception ex)
            {
                // حماية النافذة من التوقف عند حدوث خطأ غير متوقع في الاتصال أو الشبكة
                IsSuccess = false;
                StatusMessage = $"تعذّر حفظ تعديلات المنشأة: {ex.Message}";
                ToastNotificationWindow.ShowToast(StatusMessage, isError: true);
            }
            finally
            {
                // إيقاف مؤشر التحميل دائماً لإعادة تفعيل زر الحفظ عند فشل المحاولة
                IsLoading = false;
            }
        }

        /// <summary>
        /// إلغاء التعديلات وإغلاق نافذة التعديل بدون حفظ.
        /// </summary>
        private static void ExecuteCancel(object? windowObj)
        {
            if (windowObj is Window win)
            {
                win.DialogResult = false;
                win.Close();
            }
        }
    }
}

