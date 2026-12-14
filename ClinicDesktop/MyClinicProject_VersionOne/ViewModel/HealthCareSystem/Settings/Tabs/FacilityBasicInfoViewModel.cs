using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.Settings.Tabs
{
    /// <summary>
    /// نموذج العرض (ViewModel) الخاص بتبويب «البيانات الأساسية والهوية» داخل شاشة إعدادات المنشأة.
    /// المسؤوليات المعمارية:
    /// 1. جلب بيانات المنشأة مرة واحدة عند فتح التبويب (Lazy Loading عبر IAsyncInitializable) بعد التحقق من صلاحية العرض.
    /// 2. عكس صلاحيات الحقول (FIELD) القادمة من PermissionService ديناميكياً على الواجهة دون أي شروط ثابتة على RoleId.
    /// 3. التحقق الفوري من صحة المدخلات للحقول المسموح للمستخدم بتعديلها فقط (لمنع تعطّل الحفظ بسبب حقل مقفول).
    /// 4. إرسال الحقول المعدّلة والمسموح بها فقط (Partial Update / Patch) لضمان عدم رفض الخادم (403 Forbidden).
    /// </summary>
    public class FacilityBasicInfoViewModel : ViewModelBase, IAsyncInitializable
    {
        // =========================================================================
        // 1. الخدمات والمتغيرات الخاصة بحالة المنشأة والتحميل
        // =========================================================================

        // خدمة الاتصال بنقاط نهاية المنشآت في خادم FastAPI
        private readonly FacilityService _facilityService = new();

        // معرف المنشأة النشطة المراد عرض أو تعديل بياناتها
        private readonly int _facilityId;

        // نسخة مرجعية من آخر بيانات محفوظة في الخادم للمقارنة واستخراج الحقول المتغيرة فقط
        private FacilityResponseModel? _originalFacility;

        // علامة تمنع إعادة طلب البيانات من الخادم في كل مرة يتنقل فيها المستخدم بين التبويبات
        private bool _hasLoadedOnce;


        // =========================================================================
        // 2. خصائص الصلاحيات الديناميكية للواجهة (Dynamic UI-Level RBAC Mirroring)
        //    تُقرأ مباشرة من UserSession بناءً على الصلاحيات الفعلية القادمة من FastAPI
        // =========================================================================

        /// <summary>صلاحية عرض تفاصيل وإعدادات المنشأة (facilities.view_details).</summary>
        public bool CanViewDetails => UserSession.HasPermission(PermissionCodes.Facilities.ViewDetails);

        /// <summary>صلاحية التعديل العامة على المنشأة (facilities.update) — تتحكم بإظهار وتفعيل زر الحفظ.</summary>
        public bool CanUpdateFacility => UserSession.HasPermission(PermissionCodes.Facilities.Update);

        /// <summary>صلاحية تعديل اسم المنشأة (facilities.update.name).</summary>
        public bool CanEditName => UserSession.HasPermission(PermissionCodes.Facilities.UpdateName);

        /// <summary>قفل حقل «اسم المنشأة» للقراءة فقط (TextBox.IsReadOnly) عند غياب الصلاحية.</summary>
        public bool IsNameReadOnly => !CanEditName;

        /// <summary>صلاحية تعديل رمز المنشأة (facilities.update.code).</summary>
        public bool CanEditCode => UserSession.HasPermission(PermissionCodes.Facilities.UpdateCode);

        /// <summary>قفل حقل «رمز المنشأة» للقراءة فقط (TextBox.IsReadOnly) عند غياب الصلاحية.</summary>
        public bool IsCodeReadOnly => !CanEditCode;

        /// <summary>صلاحية تعديل نوع المنشأة (facilities.update.type) — تُربط بـ ComboBox.IsEnabled.</summary>
        public bool CanEditType => UserSession.HasPermission(PermissionCodes.Facilities.UpdateType);

        /// <summary>صلاحية تعديل رقم الترخيص (facilities.update.license_number).</summary>
        public bool CanEditLicenseNumber => UserSession.HasPermission(PermissionCodes.Facilities.UpdateLicenseNumber);

        /// <summary>قفل حقل «رقم الترخيص» للقراءة فقط (TextBox.IsReadOnly) عند غياب الصلاحية.</summary>
        public bool IsLicenseNumberReadOnly => !CanEditLicenseNumber;

        /// <summary>صلاحية تعديل تاريخ إصدار الترخيص (facilities.update.license_issue_date) — تُربط بـ DatePicker.IsEnabled.</summary>
        public bool CanEditLicenseIssueDate => UserSession.HasPermission(PermissionCodes.Facilities.UpdateLicenseIssueDate);

        /// <summary>صلاحية تعديل تاريخ انتهاء الترخيص (facilities.update.license_expiry_date) — تُربط بـ DatePicker.IsEnabled.</summary>
        public bool CanEditLicenseExpiryDate => UserSession.HasPermission(PermissionCodes.Facilities.UpdateLicenseExpiryDate);

        /// <summary>صلاحية تعديل الدولة (facilities.update.country).</summary>
        public bool CanEditCountry => UserSession.HasPermission(PermissionCodes.Facilities.UpdateCountry);

        /// <summary>قفل حقل «الدولة» للقراءة فقط (TextBox.IsReadOnly) عند غياب الصلاحية.</summary>
        public bool IsCountryReadOnly => !CanEditCountry;

        /// <summary>صلاحية تعديل المدينة / المحافظة (facilities.update.city).</summary>
        public bool CanEditCity => UserSession.HasPermission(PermissionCodes.Facilities.UpdateCity);

        /// <summary>قفل حقل «المحافظة / المدينة» للقراءة فقط (TextBox.IsReadOnly) عند غياب الصلاحية.</summary>
        public bool IsCityReadOnly => !CanEditCity;

        /// <summary>صلاحية تعديل العنوان التفصيلي (facilities.update.address).</summary>
        public bool CanEditAddress => UserSession.HasPermission(PermissionCodes.Facilities.UpdateAddress);

        /// <summary>قفل حقل «العنوان» للقراءة فقط (TextBox.IsReadOnly) عند غياب الصلاحية.</summary>
        public bool IsAddressReadOnly => !CanEditAddress;

        /// <summary>صلاحية تعديل رقم الهاتف (facilities.update.phone).</summary>
        public bool CanEditPhone => UserSession.HasPermission(PermissionCodes.Facilities.UpdatePhone);

        /// <summary>قفل حقل «رقم الهاتف» للقراءة فقط (TextBox.IsReadOnly) عند غياب الصلاحية.</summary>
        public bool IsPhoneReadOnly => !CanEditPhone;

        /// <summary>صلاحية تعديل البريد الإلكتروني (facilities.update.email).</summary>
        public bool CanEditEmail => UserSession.HasPermission(PermissionCodes.Facilities.UpdateEmail);

        /// <summary>قفل حقل «البريد الإلكتروني» للقراءة فقط (TextBox.IsReadOnly) عند غياب الصلاحية.</summary>
        public bool IsEmailReadOnly => !CanEditEmail;

        /// <summary>صلاحية تعديل الموقع الإلكتروني (facilities.update.website).</summary>
        public bool CanEditWebsite => UserSession.HasPermission(PermissionCodes.Facilities.UpdateWebsite);

        /// <summary>قفل حقل «الموقع الإلكتروني» للقراءة فقط (TextBox.IsReadOnly) عند غياب الصلاحية.</summary>
        public bool IsWebsiteReadOnly => !CanEditWebsite;

        /// <summary>صلاحية تعديل حالة المنشأة (facilities.update.status).</summary>
        public bool CanEditStatus => UserSession.HasPermission(PermissionCodes.Facilities.UpdateStatus);


        // =========================================================================
        // 3. خصائص البيانات الأساسية والهوية (مربوطة مباشرة مع XAML)
        // =========================================================================

        private string _facilityStatus = string.Empty;
        /// <summary>حالة المنشأة الحالية (Active / Inactive / Suspended) — للعرض فقط في هذا التبويب.</summary>
        public string FacilityStatus
        {
            get => _facilityStatus;
            private set { _facilityStatus = value ?? string.Empty; OnPropertyChanged(); }
        }

        private string? _logoImage;
        /// <summary>مسار أو رابط صورة شعار المنشأة المعروض في بطاقة الهوية.</summary>
        public string? LogoImage
        {
            get => _logoImage;
            set { _logoImage = value; OnPropertyChanged(); }
        }

        private string _facilityName = string.Empty;
        /// <summary>الاسم الرسمي للمنشأة الطبية.</summary>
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
                SaveSettingsCommand?.RaiseCanExecuteChanged();
            }
        }

        private string _facilityCode = string.Empty;
        /// <summary>الرمز التعريفي المميز للمنشأة.</summary>
        public string FacilityCode
        {
            get => _facilityCode;
            set { _facilityCode = value ?? string.Empty; OnPropertyChanged(); }
        }

        private FacilityTypes _selectedFacilityType;
        /// <summary>نوع المنشأة المختار من القائمة المنسدلة (مستشفى، عيادة، مركز طبي...).</summary>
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

        /// <summary>قائمة أنواع المنشآت المتاحة للاختيار في الـ ComboBox.</summary>
        public ObservableCollection<FacilityTypes> FacilityTypesList { get; } = new();

        private string _facilityLicenseNumber = string.Empty;
        /// <summary>رقم الترخيص الرسمي للمنشأة الصادر من الجهة الصحية.</summary>
        public string FacilityLicenseNumber
        {
            get => _facilityLicenseNumber;
            set { _facilityLicenseNumber = value ?? string.Empty; OnPropertyChanged(); }
        }

        private DateTime? _licenseIssueDate;
        /// <summary>تاريخ إصدار ترخيص المنشأة.</summary>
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
                    SaveSettingsCommand?.RaiseCanExecuteChanged();
                }
            }
        }

        private DateTime? _licenseExpiryDate;
        /// <summary>تاريخ انتهاء صلاحية ترخيص المنشأة.</summary>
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
                    SaveSettingsCommand?.RaiseCanExecuteChanged();
                }
            }
        }


        // =========================================================================
        // 4. خصائص الموقع الجغرافي وبيانات التواصل
        // =========================================================================

        private string _facilityCountry = string.Empty;
        /// <summary>الدولة التي تقع فيها المنشأة.</summary>
        public string FacilityCountry
        {
            get => _facilityCountry;
            set { _facilityCountry = value ?? string.Empty; OnPropertyChanged(); }
        }

        private string _facilityCity = string.Empty;
        /// <summary>المحافظة أو المدينة.</summary>
        public string FacilityCity
        {
            get => _facilityCity;
            set { _facilityCity = value ?? string.Empty; OnPropertyChanged(); }
        }

        private string _facilityAddress = string.Empty;
        /// <summary>العنوان التفصيلي لمقر المنشأة.</summary>
        public string FacilityAddress
        {
            get => _facilityAddress;
            set { _facilityAddress = value ?? string.Empty; OnPropertyChanged(); }
        }

        private string _facilityPhone = string.Empty;
        /// <summary>رقم الهاتف الرسمي للتواصل مع المنشأة.</summary>
        public string FacilityPhone
        {
            get => _facilityPhone;
            set
            {
                _facilityPhone = value ?? string.Empty;
                OnPropertyChanged();

                // التحقق من رقم الهاتف فقط إذا كان المستخدم يملك صلاحية تعديله
                ValidateProperty(
                    nameof(FacilityPhone),
                    CanEditPhone ? Validations.ValidatePhone(_facilityPhone) : string.Empty
                );
                SaveSettingsCommand?.RaiseCanExecuteChanged();
            }
        }

        private string _facilityEmail = string.Empty;
        /// <summary>البريد الإلكتروني الرسمي للمنشأة (اختياري، ويُتحقق من صيغته عند إدخاله).</summary>
        public string FacilityEmail
        {
            get => _facilityEmail;
            set
            {
                _facilityEmail = value ?? string.Empty;
                OnPropertyChanged();

                // التحقق من صيغة البريد فقط إذا كان المستخدم يملك صلاحية تعديله وأدخل قيمة غير فارغة
                var emailError = (!CanEditEmail || string.IsNullOrWhiteSpace(_facilityEmail))
                    ? string.Empty
                    : Validations.ValidateEmail(_facilityEmail);

                ValidateProperty(nameof(FacilityEmail), emailError);
                SaveSettingsCommand?.RaiseCanExecuteChanged();
            }
        }

        private string _facilityWebSite = string.Empty;
        /// <summary>رابط الموقع الإلكتروني الرسمي للمنشأة.</summary>
        public string FacilityWebSite
        {
            get => _facilityWebSite;
            set { _facilityWebSite = value ?? string.Empty; OnPropertyChanged(); }
        }


        // =========================================================================
        // 5. خصائص حالة التحميل ورسائل المتابعة الفورية
        // =========================================================================

        private bool _isLoading;
        /// <summary>تشير إلى وجود عملية اتصال جارية مع الخادم (جلب أو حفظ).</summary>
        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                if (_isLoading != value)
                {
                    _isLoading = value;
                    OnPropertyChanged();

                    // إعادة تقييم حالة الأزرار فوراً عند بدء أو انتهاء الاتصال
                    SaveSettingsCommand?.RaiseCanExecuteChanged();
                    ReloadCommand?.RaiseCanExecuteChanged();
                }
            }
        }

        private string _statusMessage = string.Empty;
        /// <summary>رسالة حالة مختصرة تظهر في الشريط السفلي للتبويب (تحميل / نجاح / خطأ).</summary>
        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value ?? string.Empty; OnPropertyChanged(); }
        }


        // =========================================================================
        // 6. الأوامر (Commands) المربوطة بأزرار الواجهة
        // =========================================================================

        /// <summary>أمر حفظ التعديلات وإرسال الحقول المتغيرة والمسموح بها فقط إلى خادم FastAPI.</summary>
        public RelayCommand SaveSettingsCommand { get; }

        /// <summary>أمر استعادة القيم الحالية المحفوظة من الخادم وتجاهل التعديلات غير المحفوظة.</summary>
        public RelayCommand ReloadCommand { get; }

        /// <summary>أمر فتح نافذة اختيار ملف صورة لشعار المنشأة.</summary>
        public RelayCommand SelectLogoCommand { get; }


        // =========================================================================
        // 7. دالة البناء (Constructor)
        // =========================================================================

        /// <param name="facilityId">معرف المنشأة المراد عرض أو تعديل بياناتها.</param>
        public FacilityBasicInfoViewModel(int facilityId)
        {
            _facilityId = facilityId;

            // تهيئة القائمة المبدئية لأنواع المنشآت (مع استبعاد نوع Platform للمنشآت العادية)
            PopulateFacilityTypes(includePlatform: false);

            // ربط أمر الحفظ بالباني غير المتزامن لتفعيل حماية النقر المكرر (_isExecuting)
            SaveSettingsCommand = new RelayCommand(
                executeAsync: async _ => await ExecuteSaveAsync(),
                canExecute: _ => CanSave()
            );

            // ربط أمر الاستعادة بالباني غير المتزامن (يتطلب صلاحية عرض التفاصيل)
            ReloadCommand = new RelayCommand(
                executeAsync: async _ => await LoadFacilityAsync(),
                canExecute: _ => CanViewDetails && !IsLoading
            );

            // ربط أمر اختيار الشعار بالباني المتزامن العادي (متاح فقط عند امتلاك صلاحية التعديل)
            SelectLogoCommand = new RelayCommand(
                execute: _ => ExecuteSelectLogo(),
                canExecute: _ => CanUpdateFacility
            );
        }


        // =========================================================================
        // 8. تحميل البيانات والتهيئة الكسولة (IAsyncInitializable)
        // =========================================================================

        /// <summary>
        /// تُستدعى تلقائياً من FacilitySettingsViewModel عند اختيار هذا التبويب؛
        /// تضمن تحميل البيانات مرة واحدة فقط دون تكرار الطلبات عند التنقل.
        /// </summary>
        public async Task EnsureLoadedAsync()
        {
            if (_hasLoadedOnce || IsLoading) return;
            await LoadFacilityAsync();
        }

        /// <summary>
        /// جلب أحدث بيانات للمنشأة من خادم FastAPI وتعبئة جميع الحقول والنسخة المرجعية.
        /// </summary>
        public async Task LoadFacilityAsync()
        {
            // التحقق المسبق من صلاحية عرض تفاصيل المنشأة قبل إرسال أي طلب للخادم
            if (!CanViewDetails)
            {
                StatusMessage = "ليس لديك صلاحية عرض بيانات هذه المنشأة.";
                ToastNotificationWindow.ShowToast(StatusMessage, isError: true);
                return;
            }

            if (_facilityId <= 0)
            {
                StatusMessage = "معرف المنشأة غير صالح.";
                return;
            }

            try
            {
                IsLoading = true;
                StatusMessage = "جاري تحميل بيانات المنشأة...";

                var (success, data, error) = await _facilityService.GetFacilityByIdAsync(_facilityId);

                if (success && data != null)
                {
                    _hasLoadedOnce = true;
                    _originalFacility = data;
                    ApplyFacilityToFields(data);
                    StatusMessage = string.Empty;
                }
                else
                {
                    StatusMessage = error;
                    ToastNotificationWindow.ShowToast(error, isError: true);
                }
            }
            catch (Exception ex)
            {
                // حماية التطبيق من التوقف عند انقطاع الاتصال أو خطأ غير متوقع في الشبكة
                StatusMessage = $"تعذّر تحميل بيانات المنشأة: {ex.Message}";
                ToastNotificationWindow.ShowToast(StatusMessage, isError: true);
            }
            finally
            {
                IsLoading = false;
            }
        }


        // =========================================================================
        // 9. تعبئة الحقول والتحقق من صحة البيانات (Mapping & Validation)
        // =========================================================================

        /// <summary>
        /// تعبئة قائمة أنواع المنشآت مع التحكم في إظهار نوع «Platform» للمنشأة الخاصة بالمنصة فقط.
        /// </summary>
        private void PopulateFacilityTypes(bool includePlatform)
        {
            FacilityTypesList.Clear();

            var values = Enum.GetValues(typeof(FacilityTypes))
                             .Cast<FacilityTypes>()
                             .Where(t => includePlatform || !string.Equals(t.ToString(), "Platform", StringComparison.OrdinalIgnoreCase));

            foreach (var item in values)
                FacilityTypesList.Add(item);
        }

        /// <summary>
        /// نسخ قيم نموذج الاستجابة القادم من FastAPI إلى خصائص الواجهة.
        /// </summary>
        private void ApplyFacilityToFields(FacilityResponseModel facility)
        {
            var isPlatform = string.Equals(facility.FacilityType, "Platform", StringComparison.OrdinalIgnoreCase);
            PopulateFacilityTypes(includePlatform: isPlatform);

            FacilityStatus = facility.FacilityStatus ?? string.Empty;
            FacilityName = facility.FacilityName ?? string.Empty;
            FacilityCode = facility.FacilityCode ?? string.Empty;

            if (Enum.TryParse<FacilityTypes>(facility.FacilityType, ignoreCase: true, out var parsedType))
                SelectedFacilityType = parsedType;
            else
                SelectedFacilityType = FacilityTypesList.FirstOrDefault();

            FacilityLicenseNumber = facility.FacilityLicenseNumber ?? string.Empty;
            LicenseIssueDate = facility.FacilityLicenseIssueDate;
            LicenseExpiryDate = facility.FacilityLicenseExpiryDate;

            FacilityCountry = facility.FacilityCountry ?? string.Empty;
            FacilityCity = facility.FacilityCity ?? string.Empty;
            FacilityAddress = facility.FacilityAddress ?? string.Empty;
            FacilityPhone = facility.FacilityPhone ?? string.Empty;
            FacilityEmail = facility.FacilityEmail ?? string.Empty;
            FacilityWebSite = facility.FacilityWebsiteUrl ?? string.Empty;

            SaveSettingsCommand?.RaiseCanExecuteChanged();
        }

        /// <summary>
        /// التحقق من تواريخ الترخيص فقط إذا كان المستخدم يملك صلاحية تعديل أحد التاريخين،
        /// حتى لا يمنع حقل تاريخ مقفول حفظ تعديلات المستخدم على حقول أخرى مسموحة (مثل الهاتف أو العنوان).
        /// </summary>
        private void ValidateLicenseDates()
        {
            // إذا كان كلا التاريخين مقفولين على المستخدم نلغي أي أخطاء تحقق عليهما
            if (!CanEditLicenseIssueDate && !CanEditLicenseExpiryDate)
            {
                ValidateProperty(nameof(LicenseIssueDate), string.Empty);
                ValidateProperty(nameof(LicenseExpiryDate), string.Empty);
                return;
            }

            // التحقق من وجود تاريخ الإصدار فقط عند امتلاك صلاحية تعديله
            var issueError = (CanEditLicenseIssueDate && _licenseIssueDate == null)
                ? "تاريخ إصدار الترخيص مطلوب."
                : string.Empty;

            // التحقق من وجود تاريخ الانتهاء وترتيبه الزمني عند امتلاك صلاحية تعديل أي من التاريخين
            string expiryError = string.Empty;
            if (CanEditLicenseExpiryDate && _licenseExpiryDate == null)
                expiryError = "تاريخ انتهاء الترخيص مطلوب.";
            else if (_licenseIssueDate != null && _licenseExpiryDate != null && _licenseExpiryDate <= _licenseIssueDate)
                expiryError = "يجب أن يكون تاريخ انتهاء الترخيص بعد تاريخ الإصدار.";

            ValidateProperty(nameof(LicenseIssueDate), issueError);
            ValidateProperty(nameof(LicenseExpiryDate), expiryError);
        }

        /// <summary>
        /// شرط تفعيل زر «حفظ الإعدادات»:
        /// امتلاك صلاحية التعديل العامة، وجود بيانات محمّلة، خلو الحقول المسموحة من أخطاء التحقق، وعدم وجود تحميل جارٍ.
        /// </summary>
        private bool CanSave()
        {
            return CanUpdateFacility &&
                   _originalFacility != null &&
                   !HasErrors &&
                   !IsLoading &&
                   (!CanEditName || !string.IsNullOrWhiteSpace(FacilityName)) &&
                   (!CanEditPhone || !string.IsNullOrWhiteSpace(FacilityPhone)) &&
                   (!CanEditLicenseIssueDate || LicenseIssueDate.HasValue) &&
                   (!CanEditLicenseExpiryDate || LicenseExpiryDate.HasValue);
        }


        // =========================================================================
        // 10. بناء طلب التحديث الجزئي وتنفيذ الحفظ (Partial Update / Patch)
        // =========================================================================

        /// <summary>
        /// مقارنة القيم الحالية بالنسخة الأصلية وإدراج الحقول المتغيرة التي يمتلك المستخدم صلاحية تعديلها فقط،
        /// لضمان التطابق الكامل مع طبقة Field-Level RBAC في FastAPI ومنع أخطاء 403 Forbidden.
        /// </summary>
        private (UpdateFacilityModel Request, bool HasChanges) BuildPatchRequest()
        {
            var req = new UpdateFacilityModel();
            var hasChanges = false;

            if (_originalFacility == null || !CanUpdateFacility)
                return (req, false);

            static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

            // 1. اسم المنشأة (facilities.update.name)
            if (CanEditName)
            {
                var newName = FacilityName.Trim();
                if (newName != (_originalFacility.FacilityName ?? string.Empty).Trim())
                {
                    req.FacilityName = newName;
                    hasChanges = true;
                }
            }

            // 2. رمز المنشأة (facilities.update.code)
            if (CanEditCode)
            {
                var newCode = FacilityCode.Trim();
                if (newCode != (_originalFacility.FacilityCode ?? string.Empty).Trim())
                {
                    req.FacilityCode = newCode;
                    hasChanges = true;
                }
            }

            // 3. نوع المنشأة (facilities.update.type)
            if (CanEditType)
            {
                var newType = SelectedFacilityType.ToString();
                if (!string.Equals(newType, _originalFacility.FacilityType, StringComparison.OrdinalIgnoreCase))
                {
                    req.FacilityType = newType;
                    hasChanges = true;
                }
            }

            // 4. رقم الترخيص (facilities.update.license_number)
            if (CanEditLicenseNumber)
            {
                var newLicense = FacilityLicenseNumber.Trim();
                if (newLicense != (_originalFacility.FacilityLicenseNumber ?? string.Empty).Trim())
                {
                    req.FacilityLicenseNumber = newLicense;
                    hasChanges = true;
                }
            }

            // 5. تاريخ إصدار الترخيص (facilities.update.license_issue_date)
            if (CanEditLicenseIssueDate && LicenseIssueDate?.Date != _originalFacility.FacilityLicenseIssueDate?.Date)
            {
                req.FacilityLicenseIssueDate = LicenseIssueDate;
                hasChanges = true;
            }

            // 6. تاريخ انتهاء الترخيص (facilities.update.license_expiry_date)
            if (CanEditLicenseExpiryDate && LicenseExpiryDate?.Date != _originalFacility.FacilityLicenseExpiryDate?.Date)
            {
                req.FacilityLicenseExpiryDate = LicenseExpiryDate;
                hasChanges = true;
            }

            // 7. الدولة (facilities.update.country)
            if (CanEditCountry)
            {
                var newCountry = FacilityCountry.Trim();
                if (newCountry != (_originalFacility.FacilityCountry ?? string.Empty).Trim())
                {
                    req.FacilityCountry = newCountry;
                    hasChanges = true;
                }
            }

            // 8. المدينة / المحافظة (facilities.update.city)
            if (CanEditCity)
            {
                var newCity = FacilityCity.Trim();
                if (newCity != (_originalFacility.FacilityCity ?? string.Empty).Trim())
                {
                    req.FacilityCity = newCity;
                    hasChanges = true;
                }
            }

            // 9. العنوان التفصيلي (facilities.update.address)
            if (CanEditAddress)
            {
                var newAddress = FacilityAddress.Trim();
                if (newAddress != (_originalFacility.FacilityAddress ?? string.Empty).Trim())
                {
                    req.FacilityAddress = newAddress;
                    hasChanges = true;
                }
            }

            // 10. رقم الهاتف (facilities.update.phone)
            if (CanEditPhone)
            {
                var newPhone = FacilityPhone.Trim();
                if (newPhone != (_originalFacility.FacilityPhone ?? string.Empty).Trim())
                {
                    req.FacilityPhone = newPhone;
                    hasChanges = true;
                }
            }

            // 11. البريد الإلكتروني (facilities.update.email)
            if (CanEditEmail)
            {
                var newEmail = Clean(FacilityEmail);
                if (newEmail != Clean(_originalFacility.FacilityEmail))
                {
                    req.FacilityEmail = newEmail;
                    hasChanges = true;
                }
            }

            // 12. الموقع الإلكتروني (facilities.update.website)
            if (CanEditWebsite)
            {
                var newWeb = Clean(FacilityWebSite);
                if (newWeb != Clean(_originalFacility.FacilityWebsiteUrl))
                {
                    req.FacilityWebsiteUrl = newWeb;
                    hasChanges = true;
                }
            }

            return (req, hasChanges);
        }

        /// <summary>
        /// تنفيذ حفظ التعديلات عبر FacilityService وتحديث النسخة المرجعية فور نجاح الاستجابة.
        /// </summary>
        private async Task ExecuteSaveAsync()
        {
            // حماية إضافية قبل إرسال طلب التحديث للخادم
            if (!CanUpdateFacility)
            {
                ToastNotificationWindow.ShowToast("ليس لديك صلاحية تعديل بيانات المنشأة.", isError: true);
                return;
            }

            var (updateRequest, hasChanges) = BuildPatchRequest();
            if (!hasChanges)
            {
                ToastNotificationWindow.ShowToast("لم تقم بأي تعديل للحفظ.");
                return;
            }

            try
            {
                IsLoading = true;
                StatusMessage = "جاري حفظ التعديلات...";

                var (success, data, error) = await _facilityService.UpdateFacilityAsync(_facilityId, updateRequest);

                if (success && data != null)
                {
                    _originalFacility = data;
                    ApplyFacilityToFields(data);
                    StatusMessage = $"تم حفظ إعدادات ({data.FacilityName}) بنجاح.";
                    ToastNotificationWindow.ShowToast(StatusMessage);
                }
                else
                {
                    StatusMessage = error;
                    ToastNotificationWindow.ShowToast(error, isError: true);
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"تعذّر حفظ التعديلات: {ex.Message}";
                ToastNotificationWindow.ShowToast(StatusMessage, isError: true);
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// فتح مربع حوار لاختيار صورة شعار المنشأة محلياً لعرضها ومعاينتها.
        /// </summary>
        private void ExecuteSelectLogo()
        {
            var dialog = new OpenFileDialog
            {
                Title = "اختيار شعار المنشأة",
                Filter = "ملفات الصور (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg"
            };

            if (dialog.ShowDialog() == true)
            {
                LogoImage = dialog.FileName;
            }
        }
    }
}