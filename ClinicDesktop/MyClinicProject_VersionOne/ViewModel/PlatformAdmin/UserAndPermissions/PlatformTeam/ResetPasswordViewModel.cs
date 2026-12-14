using System.Threading.Tasks;                                      // دعم الدوال غير المتزامنة (async/await)
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.PlatformAdmin.UserAndPermissions.PlatformTeam
{/// <summary>
 /// فيومودل نافذة إعادة تعيين كلمة مرور مستخدم عبر المدير
 /// </summary>
    public class ResetPasswordViewModel : ViewModelBase
    {
        private readonly UserService _userService = new UserService(); // كائن الخدمة المسؤول عن إرسال طلب تغيير كلمة المرور للسيرفر
        private readonly int _targetUserId;                            // رقم المستخدم المستهدف الذي سيتم تغيير كلمة مروره

        public string TargetUserDisplay { get; }                       // الاسم الكامل للمستخدم لعرضه في رأس النافذة

        private string _newPassword = string.Empty;                    // المتغير الداخلي لكلمة المرور الجديدة
        public string NewPassword
        {
            get => _newPassword;                                       // إرجاع قيمة كلمة المرور الجديدة للواجهة
            set { _newPassword = value; OnPropertyChanged(); }         // تحديث القيمة وإشعار الواجهة بالتغيير
        }

        private string _confirmPassword = string.Empty;                // المتغير الداخلي لتأكيد كلمة المرور
        public string ConfirmPassword
        {
            get => _confirmPassword;                                   // إرجاع قيمة تأكيد كلمة المرور للواجهة
            set { _confirmPassword = value; OnPropertyChanged(); }     // تحديث القيمة وإشعار الواجهة بالتغيير
        }

        private bool _isSaving;                                        // مؤشر يوضح هل عملية الحفظ جارية حالياً أم لا
        public bool IsSaving
        {
            get => _isSaving;                                          // إرجاع حالة الحفظ الحالية
            set { _isSaving = value; OnPropertyChanged(); }            // تحديث حالة الحفظ وتعطيل الزر مؤقتاً أثناء الإرسال
        }

        public RelayCommand SaveCommand { get; }                       // أمر زر حفظ كلمة المرور الجديدة
        public RelayCommand CancelCommand { get; }                     // أمر زر إلغاء وإغلاق النافذة

        /// <summary>
        /// المُنشئ: يستقبل رقم المستخدم واسمه ويربط الأوامر
        /// </summary>
        public ResetPasswordViewModel(int userId, string fullName)
        {
            _targetUserId = userId;                                    // حفظ رقم المستخدم المستهدف
            TargetUserDisplay = fullName;                              // تعيين اسم المستخدم للعرض في العنوان

            SaveCommand = new RelayCommand(async p => await SaveAsync(p as Window), _ => !IsSaving); // ربط زر الحفظ بدالة الإرسال مع منعه أثناء التحميل
            CancelCommand = new RelayCommand(p => { if (p is Window win) win.DialogResult = false; }); // إغلاق النافذة وإرجاع false عند الإلغاء
        }

        /// <summary>
        /// التحقق من صحة كلمتي المرور وإرسال طلب التغيير إلى الباك إند
        /// </summary>
        private async Task SaveAsync(Window? win)
        {
            if (string.IsNullOrWhiteSpace(NewPassword) || NewPassword.Length < 6) // التحقق أن كلمة المرور ليست فارغة ولا تقل عن 6 أحرف
            {
                MessageBox.Show("كلمة المرور يجب أن تكون 6 أحرف على الأقل.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning); // تنبيه المستخدم بالحد الأدنى للطول
                return;                                                // إيقاف التنفيذ وعدم الإرسال للسيرفر
            }

            if (NewPassword != ConfirmPassword)                        // التحقق من تطابق كلمة المرور مع حقل التأكيد
            {
                MessageBox.Show("كلمتا المرور غير متطابقتين.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning); // تنبيه المستخدم بعدم التطابق
                return;                                                // إيقاف التنفيذ لحين تصحيح الإدخال
            }

            IsSaving = true;                                           // تفعيل حالة التحميل لمنع الضغط المتكرر
            try
            {
                var request = new ResetPasswordRequest                 // تجهيز كائن الطلب بنفس صيغة الباك إند
                {
                    NewPassword = NewPassword,                         // تمرير كلمة المرور الجديدة
                    ConfirmPassword = ConfirmPassword                  // تمرير تأكيد كلمة المرور
                };

                var (ok, _, error) = await _userService.ResetPasswordAsync(_targetUserId, request); // إرسال طلب PUT إلى user/{id}/reset-password
                if (!ok)                                               // في حال فشل الطلب أو رجوع خطأ من السيرفر
                {
                    MessageBox.Show($"فشل تغيير كلمة المرور:\n{error}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error); // عرض رسالة الخطأ للمستخدم
                    return;                                            // الخروج دون إغلاق النافذة
                }

                MessageBox.Show("تم تغيير كلمة المرور بنجاح.", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information); // عرض رسالة نجاح العملية
                if (win != null) win.DialogResult = true;              // إغلاق النافذة وإرجاع true عند النجاح
            }
            finally
            {
                IsSaving = false;                                      // إعادة تفعيل زر الحفظ في جميع الحالات
            }
        }
    }
}