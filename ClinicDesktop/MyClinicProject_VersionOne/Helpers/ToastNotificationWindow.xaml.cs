using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace MyClinicProject_VersionOne.Helpers
{
    /// نافذة إشعار عائمة داكنة تختفي تلقائياً بدلاً من MessageBox
    /// </summary>
    public partial class ToastNotificationWindow : Window            // كلاس نافذة الإشعار العائم
    {
        public ToastNotificationWindow(string message, bool isError = false) // مشيد النافذة مع نص الرسالة ونوعها
        {
            InitializeComponent();                                   // تهيئة مكونات الواجهة
            TxtMessage.Text = isError ? $"✕ {message}" : $"✓ {message}"; // وضع علامة الصح أو الخطأ مع النص
            StatusDot.Fill = isError                                 // تحديد لون النقطة المضيئة حسب الحالة
                ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F43F5E"))  // أحمر للأخطاء
                : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#38BDF8")); // سماوي للنجاح

            Loaded += (_, _) =>                                      // تموضع النافذة أسفل يسار الشاشة عند التحميل
            {
                var workArea = SystemParameters.WorkArea;            // جلب أبعاد مساحة العمل المتاحة
                Left = workArea.Left + 24;                           // ضبط المسافة من اليسار
                Top = workArea.Bottom - ActualHeight - 24;           // ضبط المسافة من الأسفل

                var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.2) }; // مؤقت إغلاق بعد 3.2 ثانية
                timer.Tick += (_, _) => { timer.Stop(); Close(); };  // إيقاف المؤقت وإغلاق الإشعار
                timer.Start();                                       // بدء المؤقت
            };
        }

        /// <summary>
        /// دالة مختصرة لاستدعاء الإشعار من أي ViewModel بسطر واحد
        /// </summary>
        public static void ShowToast(string message, bool isError = false) // دالة عرض الإشعار السريعة
        {
            Application.Current.Dispatcher.Invoke(() =>              // ضمان التشغيل على خيط الواجهة الرئيسي
            {
                new ToastNotificationWindow(message, isError).Show(); // عرض الإشعار بدون حظر الواجهة
            });
        }
    }
}