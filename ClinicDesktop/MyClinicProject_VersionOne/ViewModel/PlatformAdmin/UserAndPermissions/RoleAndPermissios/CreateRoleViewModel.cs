

using System;
using System.Threading.Tasks;
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.PlatformAdmin.UserAndPermissions.RoleAndPermissios
{
    public class CreateRoleViewModel : ViewModelBase
    {
        private readonly RoleService _roleService;                     // خدمة الأدوار المسؤولة عن التواصل مع FastAPI

        // =====================================================================
        // 1. خصائص الربط مع RoleListViewModel للتحديث المحلي
        // =====================================================================
        public RoleListModel? CreatedRole { get; private set; } // حفظ الدور المنشأ من نوع RoleListModel    // حفظ الدور الجديد لإضافته للجدول محلياً دون طلب السيرفر
        public Action? CloseWithSuccess { get; set; }                  // دالة تُستدعى لإغلاق النافذة وإرجاع DialogResult = true

        // =====================================================================
        // 2. المتغيرات الخاصة (Backing Fields)
        // =====================================================================
        private string _roleName = string.Empty;                       // المتغير الداخلي لاسم الدور
        private string _description = string.Empty;                    // المتغير الداخلي لوصف الدور
        private string _levelText = "1";                               // المتغير الداخلي لمستوى الدور (الافتراضي 1)
        private bool _isLoading = false;                               // مؤشر التحميل أثناء الاتصال بالسيرفر
        private string _statusMessage = string.Empty;                  // نص رسالة الحالة الظاهرة في النافذة
        private bool _isSuccess = false;                               // مؤشر نجاح العملية لتلوين الرسالة

        // =====================================================================
        // 3. الخصائص العامة المربوطة بالواجهة XAML
        // =====================================================================

        /// <summary>
        /// خاصية اسم الدور الوظيفي (مثل: طبيب، ممرض، موظف استقبال)
        /// </summary>
        public string RoleName
        {
            get => _roleName;                                          // إرجاع اسم الدور
            set
            {
                _roleName = value ?? string.Empty;                     // تعيين القيمة مع منع null
                OnPropertyChanged();                                   // إشعار الواجهة بتحديث القيمة
                ValidateProperty(nameof(RoleName), Validations.ValidateTextField(_roleName, "اسم الدور")); // التحقق من صحة اسم الدور
                SaveRoleCommand.RaiseCanExecuteChanged();              // إعادة تقييم تفعيل زر الحفظ
            }
        }

        /// <summary>
        /// خاصية وصف الدور والمسؤوليات الموكلة له
        /// </summary>
        public string Description
        {
            get => _description;                                       // إرجاع وصف الدور
            set
            {
                _description = value ?? string.Empty;                  // تعيين الوصف مع منع null
                OnPropertyChanged();                                   // إشعار الواجهة بالتغيير
                ValidateProperty(nameof(Description), Validations.ValidateRoleDescription(_description, isRequired: false)); // التحقق الاختياري من الوصف
                SaveRoleCommand.RaiseCanExecuteChanged();              // إعادة تقييم تفعيل زر الحفظ
            }
        }

        /// <summary>
        /// خاصية مستوى الدور (نستقبلها كنص من الواجهة لتسهيل التحقق ومنع إدخال الحروف)
        /// </summary>
        public string LevelText
        {
            get => _levelText;                                         // إرجاع نص المستوى
            set
            {
                _levelText = value ?? string.Empty;                    // تعيين نص المستوى
                OnPropertyChanged();                                   // إشعار الواجهة بالتغيير
                ValidateProperty(nameof(LevelText), Validations.ValidateRoleLevel(_levelText, min: 1, max: 10)); // التحقق أن المستوى بين 1 و 10
                SaveRoleCommand.RaiseCanExecuteChanged();              // إعادة تقييم تفعيل زر الحفظ
            }
        }

        /// <summary>
        /// حالة التحميل: تكون true أثناء اتصال البرنامج بالسيرفر لتعطيل الزر
        /// </summary>
        public bool IsLoading
        {
            get => _isLoading;                                         // إرجاع حالة التحميل
            set
            {
                _isLoading = value;                                    // تحديث حالة التحميل
                OnPropertyChanged();                                   // إشعار الواجهة بالتغيير
                SaveRoleCommand.RaiseCanExecuteChanged();              // تعطيل أو تفعيل زر الحفظ
            }
        }

        /// <summary>
        /// رسالة تنبيه نصية تظهر أسفل الزر (بنجاح الحفظ أو نص الخطأ من السيرفر)
        /// </summary>
        public string StatusMessage
        {
            get => _statusMessage;                                     // إرجاع رسالة الحالة
            set { _statusMessage = value; OnPropertyChanged(); }       // تحديث رسالة الحالة
        }

        /// <summary>
        /// متغير لتحديد لون الرسالة (أخضر عند النجاح، أحمر عند الخطأ)
        /// </summary>
        public bool IsSuccess
        {
            get => _isSuccess;                                         // إرجاع حالة النجاح
            set { _isSuccess = value; OnPropertyChanged(); }           // تحديث حالة النجاح
        }

        // =====================================================================
        // 4. أوامر الأزرار (Commands)
        // =====================================================================
        public RelayCommand SaveRoleCommand { get; }                   // أمر حفظ الدور الجديد
        public RelayCommand ResetFormCommand { get; }                  // أمر تفريغ الحقول

        public CreateRoleViewModel()
        {
            _roleService = new RoleService();                          // تهيئة خدمة الأدوار

            SaveRoleCommand = new RelayCommand(
                executeAsync: async (param) => await ExecuteSaveRoleAsync(), // تنفيذ الحفظ
                canExecute: (param) => CanSaveRole()                   // شرط تفعيل زر الحفظ
            );

            ResetFormCommand = new RelayCommand(
                execute: (param) => ResetForm()                        // تنفيذ تفريغ الحقول
            );
        }

        /// <summary>
        /// شرط تفعيل زر الحفظ: الحقول خالية من الأخطاء والاسم والمستوى غير فارغين
        /// </summary>
        private bool CanSaveRole()
        {
            return !HasErrors &&                                       // عدم وجود أخطاء تحقق
                   !IsLoading &&                                       // عدم وجود عملية إرسال جارية
                   !string.IsNullOrWhiteSpace(RoleName) &&             // اسم الدور غير فارغ
                   !string.IsNullOrWhiteSpace(LevelText);              // مستوى الدور غير فارغ
        }

        /// <summary>
        /// تنفيذ إرسال بيانات الدور إلى FastAPI وحفظه
        /// </summary>
        private async Task ExecuteSaveRoleAsync()
        {
            StatusMessage = string.Empty;                              // تفريغ رسالة الحالة السابقة
            IsLoading = true;                                          // تفعيل حالة التحميل

            var newRole = new CreateRoleModel                          // تجهيز كائن الطلب
            {
                RoleName = this.RoleName.Trim(),                       // إزالة المسافات الزائدة من الاسم
                RoleDescription = string.IsNullOrWhiteSpace(this.Description) ? null : this.Description.Trim(), // الوصف اختياري
                RoleLevel = int.TryParse(this.LevelText, out int lvl) ? lvl : 1 // تحويل المستوى لرقم صحيح
            };

            var (success, data, error) = await _roleService.CreateRoleAsync(newRole); // إرسال الطلب إلى FastAPI

            IsLoading = false;                                         // إيقاف حالة التحميل

            if (success && data != null)                               // إذا نجح الحفظ وعادت بيانات الدور من السيرفر
            {
                CreatedRole = data;                                    // حفظ الدور المنشأ لتمريره لجدول الأدوار
                IsSuccess = true;                                      // تعيين حالة النجاح
                StatusMessage = $"تم إنشاء الدور ({data.RoleName}) بنجاح في النظام برقم معرّف #{data.RoleId}!"; // رسالة النجاح

                MessageBox.Show($"تم حفظ الدور الوظيفي الجديد ({data.RoleName}) بنجاح!",
                                "نجاح العملية",
                                MessageBoxButton.OK,
                                MessageBoxImage.Information);          // عرض رسالة تأكيد

                ResetForm();                                           // تفريغ الحقول
                CloseWithSuccess?.Invoke();                            // إغلاق النافذة وإرجاع true للتحديث المحلي في الجدول
            }
            else
            {
                IsSuccess = false;                                     // تعيين حالة الفشل
                StatusMessage = error;                                 // عرض نص الخطأ القادم من السيرفر
            }
        }

        /// <summary>
        /// دالة تفريغ الحقول لإعادة التعيين
        /// </summary>
        public void ResetForm()
        {
            RoleName = string.Empty;                                   // تصفير اسم الدور
            Description = string.Empty;                                // تصفير الوصف
            LevelText = "1";                                           // إعادة المستوى للافتراضي
            ClearErrors(nameof(RoleName));                             // مسح أخطاء الاسم
            ClearErrors(nameof(Description));                          // مسح أخطاء الوصف
            ClearErrors(nameof(LevelText));                            // مسح أخطاء المستوى
        }
    }
}