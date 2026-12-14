using MyClinicProject_VersionOne.Model.Enums;                      // استيراد تعداد أنواع المنشآت
using System;                                                        // استيراد الأنواع الأساسية
using System.Collections.ObjectModel;                                // استيراد المجموعات المراقبة للربط
using System.Linq;                                                   // استيراد LINQ لتحويل التعداد لقائمة
using System.Threading.Tasks;                                        // استيراد المهام غير المتزامنة
using System.Windows;                                                // استيراد Window لاستخدامه في أمر الإغلاق

namespace MyClinicProject_VersionOne.ViewModel.PlatformAdmin.FacilitiesManagement.Facility // مساحة أسماء فيومودل المنشآت
{
    /// <summary>
    /// الـ ViewModel الخاص بصفحة إنشاء منشأة طبية جديدة مع مديرها
    /// </summary>
    public class CreateFacilityViewModel : ViewModelBase             // وراثة ViewModelBase للتحقق والإشعارات
    {
        private readonly FacilityService _facilityService;           // خدمة الاتصال بمسارات المنشآت في FastAPI

        /// <summary>
        /// دالة استدعاء لإغلاق نافذة إضافة المنشأة مع إرجاع true عند نجاح الحفظ
        /// </summary>
        public Action? CloseWithSuccess { get; set; }                // دالة رد نداء لإغلاق النافذة

        /// <summary>
        /// يحفظ بيانات المنشأة الجديدة العائدة من السيرفر لإضافتها مباشرة إلى الجدول بدون إعادة تحميل
        /// </summary>
        public FacilityListModel? CreatedFacility { get; private set; } // كائن المنشأة المضافة للجدول

        private bool _isLoading = false;                             // مؤشر التحميل أثناء الطلب
        private string _statusMessage = string.Empty;                // رسالة الحالة النصية
        private bool _isSuccess = false;                             // مؤشر نجاح العملية

        private string _facilityName = string.Empty;                 // اسم المنشأة
        private string _facilityLicenseNumber = string.Empty;        // رقم ترخيص المنشأة
        private FacilityTypes _selectedFacilityType;                 // نوع المنشأة المختار
        private DateTime _facilityLicenseIssueDate = DateTime.Today; // تاريخ إصدار الترخيص الافتراضي
        private DateTime _facilityLicenseExpiryDate = DateTime.Today.AddYears(1); // تاريخ انتهاء الترخيص الافتراضي
        private string _facilityCode = string.Empty;                 // كود المنشأة
        private string _facilityCountry = "اليمن";                   // الدولة الافتراضية
        private string _facilityCity = "صنعاء";                      // المدينة أو المحافظة الافتراضية
        private string _facilityPhone = string.Empty;                // هاتف المنشأة
        private string _facilityEmail = string.Empty;                // بريد المنشأة
        private string _facilityAddress = string.Empty;              // عنوان المنشأة
        private string _facilityWebsiteUrl = string.Empty;           // الموقع الإلكتروني للمنشأة

        private string _managerFullName = string.Empty;              // الاسم الكامل لمدير المنشأة
        private string _managerUsername = string.Empty;              // اسم المستخدم للمدير
        private string _managerPhone = string.Empty;                 // رقم هاتف المدير
        private string _managerEmail = string.Empty;                 // البريد الإلكتروني للمدير
        private string _managerTemporaryPassword = string.Empty;     // كلمة المرور المؤقتة للمدير

        public string FacilityName                                   // خاصية اسم المنشأة
        {
            get => _facilityName;                                    // إرجاع الاسم الحالي
            set                                                      // تعيين الاسم والتحقق منه
            {
                _facilityName = value ?? string.Empty;               // حفظ القيمة بأمان
                OnPropertyChanged();                                 // إشعار الواجهة بالتغيير
                ValidateProperty(nameof(FacilityName), Validations.ValidateTextField(_facilityName, "اسم المنشاه")); // التحقق من صحة النص
            }
        }

        public string FacilityLicenseNumber                          // خاصية رقم الترخيص
        {
            get => _facilityLicenseNumber;                           // إرجاع رقم الترخيص
            set { _facilityLicenseNumber = value ?? string.Empty; OnPropertyChanged(); } // تحديث رقم الترخيص
        }

        public FacilityTypes SelectedFacilityType                    // خاصية نوع المنشأة المختار
        {
            get => _selectedFacilityType;                            // إرجاع النوع المختار
            set                                                      // تحديث النوع عند التغيير
            {
                if (_selectedFacilityType != value)                  // منع التحديث المكرر
                {
                    _selectedFacilityType = value;                   // حفظ النوع الجديد
                    OnPropertyChanged();                             // إشعار الواجهة بالتحديث
                }
            }
        }

        public DateTime FacilityLicenseIssueDate                     // خاصية تاريخ إصدار الترخيص
        {
            get => _facilityLicenseIssueDate;                        // إرجاع تاريخ الإصدار
            set { _facilityLicenseIssueDate = value; OnPropertyChanged(); } // تحديث تاريخ الإصدار
        }

        public DateTime FacilityLicenseExpiryDate                    // خاصية تاريخ انتهاء الترخيص
        {
            get => _facilityLicenseExpiryDate;                       // إرجاع تاريخ الانتهاء
            set { _facilityLicenseExpiryDate = value; OnPropertyChanged(); } // تحديث تاريخ الانتهاء
        }

        public string FacilityCode                                   // خاصية كود المنشأة
        {
            get => _facilityCode;                                    // إرجاع الكود
            set { _facilityCode = value ?? string.Empty; OnPropertyChanged(); } // تحديث الكود
        }

        public string FacilityCountry                                // خاصية الدولة المختارة
        {
            get => _facilityCountry;                                 // إرجاع الدولة
            set { _facilityCountry = value ?? string.Empty; OnPropertyChanged(); } // تحديث الدولة
        }

        public string FacilityCity                                   // خاصية المحافظة / المدينة المختارة
        {
            get => _facilityCity;                                    // إرجاع المدينة
            set { _facilityCity = value ?? string.Empty; OnPropertyChanged(); } // تحديث المدينة
        }

        public string FacilityPhone                                  // خاصية هاتف المنشأة
        {
            get => _facilityPhone;                                   // إرجاع الهاتف
            set                                                      // تعيين الهاتف والتحقق منه
            {
                _facilityPhone = value ?? string.Empty;              // حفظ القيمة
                OnPropertyChanged();                                 // إشعار الواجهة
                ValidateProperty(nameof(FacilityPhone), Validations.ValidatePhone(_facilityPhone)); // التحقق من رقم الهاتف
            }
        }

        public string FacilityEmail                                  // خاصية بريد المنشأة
        {
            get => _facilityEmail;                                   // إرجاع البريد
            set                                                      // تعيين البريد والتحقق منه
            {
                _facilityEmail = value ?? string.Empty;              // حفظ القيمة
                OnPropertyChanged();                                 // إشعار الواجهة
                ValidateProperty(nameof(FacilityEmail), Validations.ValidateEmail(_facilityEmail)); // التحقق من صيغة البريد
            }
        }

        public string FacilityAddress                                // خاصية عنوان المنشأة
        {
            get => _facilityAddress;                                 // إرجاع العنوان
            set { _facilityAddress = value ?? string.Empty; OnPropertyChanged(); } // تحديث العنوان
        }

        public string FacilityWebsiteUrl                             // خاصية الموقع الإلكتروني
        {
            get => _facilityWebsiteUrl;                              // إرجاع الرابط
            set { _facilityWebsiteUrl = value ?? string.Empty; OnPropertyChanged(); } // تحديث الرابط
        }

        public string ManagerFullName                                // خاصية الاسم الكامل للمدير
        {
            get => _managerFullName;                                 // إرجاع اسم المدير
            set                                                      // تعيين الاسم والتحقق منه
            {
                _managerFullName = value ?? string.Empty;            // حفظ القيمة
                OnPropertyChanged();                                 // إشعار الواجهة
                ValidateProperty(nameof(ManagerFullName), Validations.ValidateFullName(_managerFullName)); // التحقق من الاسم الكامل
            }
        }

        public string ManagerUsername                                // خاصية اسم المستخدم للمدير
        {
            get => _managerUsername;                                 // إرجاع اسم المستخدم
            set                                                      // تعيين اسم المستخدم والتحقق منه
            {
                _managerUsername = value?.Trim().ToLower() ?? string.Empty; // تنظيف وتحويل لحروف صغيرة
                OnPropertyChanged();                                 // إشعار الواجهة
                ValidateProperty(nameof(ManagerUsername), Validations.ValidateUsername(_managerUsername)); // التحقق من اسم المستخدم
            }
        }

        public string ManagerPhone                                   // خاصية هاتف المدير
        {
            get => _managerPhone;                                    // إرجاع هاتف المدير
            set                                                      // تعيين الهاتف والتحقق منه
            {
                _managerPhone = value ?? string.Empty;               // حفظ القيمة
                OnPropertyChanged();                                 // إشعار الواجهة
                ValidateProperty(nameof(ManagerPhone), Validations.ValidatePhone(_managerPhone)); // التحقق من رقم الهاتف
            }
        }

        public string ManagerEmail                                   // خاصية بريد المدير
        {
            get => _managerEmail;                                    // إرجاع بريد المدير
            set                                                      // تعيين البريد والتحقق منه
            {
                _managerEmail = value ?? string.Empty;               // حفظ القيمة
                OnPropertyChanged();                                 // إشعار الواجهة
                ValidateProperty(nameof(ManagerEmail), Validations.ValidateEmail(_managerEmail)); // التحقق من البريد
            }
        }

        public string ManagerTemporaryPassword                       // خاصية كلمة المرور المؤقتة للمدير
        {
            get => _managerTemporaryPassword;                        // إرجاع كلمة المرور
            set                                                      // تعيين كلمة المرور والتحقق منها
            {
                _managerTemporaryPassword = value ?? string.Empty;   // حفظ القيمة
                OnPropertyChanged();                                 // إشعار الواجهة
                ValidateProperty(nameof(ManagerTemporaryPassword), Validations.ValidatePassword(_managerTemporaryPassword)); // التحقق من قوة كلمة المرور
            }
        }

        public bool IsLoading                                        // خاصية حالة التحميل
        {
            get => _isLoading;                                       // إرجاع حالة التحميل
            set { _isLoading = value; OnPropertyChanged(); }         // تحديث حالة التحميل
        }

        public string StatusMessage                                  // خاصية رسالة الحالة
        {
            get => _statusMessage;                                   // إرجاع رسالة الحالة
            set { _statusMessage = value; OnPropertyChanged(); }     // تحديث رسالة الحالة
        }

        public bool IsSuccess                                        // خاصية نجاح العملية
        {
            get => _isSuccess;                                       // إرجاع حالة النجاح
            set { _isSuccess = value; OnPropertyChanged(); }         // تحديث حالة النجاح
        }

        public RelayCommand SaveFacilityCommand { get; }             // أمر حفظ المنشأة
        public RelayCommand CancelCommand { get; }                   // أمر إغلاق النافذة بدون حفظ

        public ObservableCollection<FacilityTypes> FacilityType { get; set; } // قائمة أنواع المنشآت للـ ComboBox

        public ObservableCollection<string> CountriesList { get; } = new() // قائمة الدول للـ ComboBox
        {
            "اليمن",
            "السعودية",
            "الإمارات",
            "عُمان",
            "الأردن",
            "مصر" // أسماء الدول المتاحة
        };

        public ObservableCollection<string> CitiesList { get; } = new() // قائمة المحافظات للـ ComboBox
        {
            "صنعاء",
            "عدن",
            "تعز",
            "إب",
            "الحديدة",
            "حضرموت",
            "البيضاء",
            "ذمار",
            "مأرب" // المحافظات الرئيسية
        };

        /// <summary>
        /// مشيد الـ ViewModel وتهيئة القوائم والأوامر
        /// </summary>
        public CreateFacilityViewModel()                             // دالة البناء
        {
            _facilityService = new FacilityService();                // تهيئة خدمة المنشآت

            var enumValues = Enum.GetValues(typeof(FacilityTypes)).Cast<FacilityTypes>(); // جلب قيم أنواع المنشآت
            FacilityType = new ObservableCollection<FacilityTypes>(enumValues); // تعبئة القائمة المنسدلة
            SelectedFacilityType = FacilityType.FirstOrDefault();    // تحديد أول نوع افتراضياً
            FacilityCountry = CountriesList.First();                 // تحديد الدولة الافتراضية
            FacilityCity = CitiesList.First();                       // تحديد المحافظة الافتراضية

            SaveFacilityCommand = new RelayCommand(                  // ربط أمر الحفظ
                executeAsync: async (param) => await ExecuteSaveFacilityAsync(), // تنفيذ الحفظ غير المتزامن
                canExecute: (param) => CanSaveFacility()             // شرط تفعيل الزر
            );

            CancelCommand = new RelayCommand(param =>                // ربط أمر الإغلاق
            {
                if (param is Window win)                             // التحقق من تمرير النافذة
                {
                    win.DialogResult = false;                        // إرجاع نتيجة الإلغاء
                    win.Close();                                     // إغلاق النافذة فوراً
                }
            });
        }

        /// <summary>
        /// شرط تفعيل زر الحفظ عند اكتمال الحقول الأساسية
        /// </summary>
        private bool CanSaveFacility()                               // التحقق من إمكانية الحفظ
        {
            return !HasErrors &&                                     // خلو الحقول من أخطاء التحقق
                   !IsLoading &&                                     // عدم وجود عملية إرسال جارية
                   !string.IsNullOrWhiteSpace(FacilityName) &&       // توفر اسم المنشأة
                   !string.IsNullOrWhiteSpace(FacilityPhone);        // توفر هاتف المنشأة
        }

        /// <summary>
        /// إرسال طلب تسجيل المنشأة والمدير للخادم ومعالجة النتيجة محلياً
        /// </summary>
        private async Task ExecuteSaveFacilityAsync()                // دالة تنفيذ الحفظ
        {
            StatusMessage = string.Empty;                            // تصفير رسالة الحالة
            IsLoading = true;                                        // تفعيل مؤشر التحميل

            var registrationRequest = new FacilityRegistrationRequestModel // تجهيز كائن الطلب المرسل
            {
                Facility = new CreateFacilityModel                   // تعبئة بيانات المنشأة
                {
                    FacilityName = this.FacilityName.Trim(),         // اسم المنشأة
                    FacilityCode = this.FacilityCode.Trim(),         // كود المنشأة
                    FacilityType = this.SelectedFacilityType.ToString(), // تحويل نوع المنشأة لنص
                    FacilityLicenseNumber = this.FacilityLicenseNumber, // رقم الترخيص
                    FacilityLicenseIssueDate = this.FacilityLicenseIssueDate, // تاريخ الإصدار
                    FacilityLicenseExpiryDate = this.FacilityLicenseExpiryDate, // تاريخ الانتهاء
                    FacilityCountry = this.FacilityCountry.Trim(),   // الدولة
                    FacilityCity = this.FacilityCity.Trim(),         // المدينة
                    FacilityAddress = this.FacilityAddress.Trim(),   // العنوان
                    FacilityPhone = this.FacilityPhone.Trim(),       // الهاتف
                    FacilityEmail = string.IsNullOrWhiteSpace(this.FacilityEmail) ? null : this.FacilityEmail.Trim(), // البريد الإلكتروني
                    FacilityWebsiteUrl = string.IsNullOrWhiteSpace(this.FacilityWebsiteUrl) ? null : this.FacilityWebsiteUrl.Trim() // الموقع الإلكتروني
                },
                Manager = new FacilityManagerModel                   // تعبئة بيانات مدير المنشأة
                {
                    UserFullName = this.ManagerFullName.Trim(),      // الاسم الكامل للمدير
                    UserName = this.ManagerUsername.Trim(),          // اسم المستخدم
                    UserPassword = this.ManagerTemporaryPassword,    // كلمة المرور المؤقتة
                    UserPhone = this.ManagerPhone.Trim(),            // هاتف المدير
                    UserEmail = this.ManagerEmail.Trim()             // بريد المدير
                }
            };

            var (success, data, error) = await _facilityService.CreateFacilityAsync(registrationRequest); // إرسال الطلب للـ API
            IsLoading = false;                                       // إيقاف مؤشر التحميل

            if (success && data != null)                             // التحقق من نجاح التسجيل
            {
                IsSuccess = true;                                    // تفعيل مؤشر النجاح
                StatusMessage = $"تم تسجيل المنشأة ({this.FacilityName}) بنجاح!"; // تحديث رسالة الحالة

                CreatedFacility = new FacilityListModel              // تجهيز صف المنشأة للجدول بكل الأعمدة الظاهرة
                {
                    FacilityId = data.FacilityId,                    // رقم المنشأة
                    FacilityName = this.FacilityName.Trim(),         // اسم المنشأة
                    ManagerFullName = this.ManagerFullName.Trim(),   // اسم المدير المسؤول
                    FacilityCity = this.FacilityCity.Trim(),         // المحافظة
                    FacilityAddress = this.FacilityAddress.Trim(),   // العنوان
                    FacilityStatus = "Active"                        // الحالة الافتراضية نشطة
                };

                ToastNotificationWindow.ShowToast($"تم تسجيل المنشأة \"{this.FacilityName.Trim()}\" بنجاح"); // إظهار الإشعار الداكن العائم
                CloseWithSuccess?.Invoke();                          // إغلاق نافذة الإضافة وإرجاع النتيجة للجدول
            }
            else                                                     // في حال فشل التسجيل
            {
                IsSuccess = false;                                   // تعيين حالة الفشل
                StatusMessage = error;                               // حفظ نص الخطأ
                ToastNotificationWindow.ShowToast(error, isError: true); // عرض الخطأ في الإشعار العائم
            }
        }
    }
}