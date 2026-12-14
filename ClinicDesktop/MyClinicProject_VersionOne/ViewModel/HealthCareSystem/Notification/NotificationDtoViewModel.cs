using System;                                                          // استخدام DateTime لتواريخ الإشعارات التجريبية
using System.Collections.ObjectModel;                                  // استخدام ObservableCollection لتحديث القائمة في الواجهة
using System.Linq;                                                     // استخدام LINQ للعد والفلترة حسب التصنيف
using System.Windows;                                                  // استخدام MessageBox لعرض التنبيهات

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.Notification
{
    /// <summary>
    /// فيومودل شاشة الإشعارات بنمط MVVM الصافي (يرث من ViewModelBase بدون أحداث واجهة)
    /// </summary>
    public class NotificationDtoViewModel : ViewModelBase
    {
        private readonly ObservableCollection<NotificationDtoModel> _allNotifications = new(); // المصدر الكامل لجميع الإشعارات في الذاكرة

        /// <summary>
        /// قائمة الإشعارات المعروضة حالياً في الواجهة بعد الفلترة
        /// </summary>
        public ObservableCollection<NotificationDtoModel> NotificationsList { get; } = new(); // المجموعة المرتبطة بـ ItemsSource في XAML

        private string _unreadCountText = "0 غير مقروء";               // المتغير الداخلي لنص عدد الإشعارات غير المقروءة
        public string UnreadCountText
        {
            get => _unreadCountText;                                   // إرجاع نص العداد للواجهة
            set { _unreadCountText = value; OnPropertyChanged(); }     // تحديث النص وإشعار الواجهة بالتغيير
        }

        private string _selectedCategory = "all";                      // التصنيف النشط حالياً للفلترة
        public string SelectedCategory
        {
            get => _selectedCategory;                                  // إرجاع التصنيف الحالي
            set { _selectedCategory = value; OnPropertyChanged(); }    // تحديث التصنيف وإشعار الواجهة
        }

        private NotificationDtoModel? _selectedNotification;           // الإشعار المحدد حالياً من المستخدم
        public NotificationDtoModel? SelectedNotification
        {
            get => _selectedNotification;                              // إرجاع الإشعار المحدد
            set
            {
                _selectedNotification = value;                         // حفظ الإشعار المحدد
                OnPropertyChanged();                                   // إشعار الواجهة بتغيير التحديد

                if (_selectedNotification != null && !_selectedNotification.IsRead) // إذا كان الإشعار غير مقروء عند اختياره
                {
                    _selectedNotification.IsRead = true;               // تعليمه كمقروء تلقائياً
                    UpdateUnreadCount();                               // تحديث عداد الإشعارات غير المقروءة فوراً
                }
            }
        }

        public RelayCommand FilterCategoryCommand { get; }             // أمر فلترة الإشعارات حسب التصنيف (Tag)
        public RelayCommand OpenRelatedRecordCommand { get; }          // أمر فتح الشاشة المرتبطة بالإشعار المحدد
        public RelayCommand MarkAllAsReadCommand { get; }              // أمر تعليم جميع الإشعارات كمقروءة

        /// <summary>
        /// المُنشئ: يهيئ الأوامر ويحمل الإشعارات ويحسب العداد
        /// </summary>
        public NotificationDtoViewModel()
        {
            FilterCategoryCommand = new RelayCommand(p => ApplyCategoryFilter(p?.ToString() ?? "all")); // ربط أزرار التصنيف بالأمر
            OpenRelatedRecordCommand = new RelayCommand(_ => ExecuteOpenRelatedRecord()); // ربط زر فتح السجل المرتبط
            MarkAllAsReadCommand = new RelayCommand(_ => ExecuteMarkAllAsRead()); // ربط زر قراءة الكل

            LoadSampleNotifications();                                 // تحميل الإشعارات التجريبية
            ApplyCategoryFilter("all");                                // عرض جميع الإشعارات في القائمة الظاهرة
            UpdateUnreadCount();                                       // حساب عدد غير المقروء عند الفتح
        }

        /// <summary>
        /// تعبئة إشعارات تجريبية أولية
        /// </summary>
        private void LoadSampleNotifications()
        {
            _allNotifications.Add(new NotificationDtoModel
            {
                NotificationId = 1,                                    // رقم الإشعار
                Icon = "👤",                                           // أيقونة المستخدم
                Title = "تسجيل مريض جديد",                             // عنوان الإشعار
                ShortMessage = "تم تسجيل مريض جديد باسم أحمد محمد في النظام.", // الملخص القصير
                FullMessage = "تم تسجيل مريض جديد عبر منصة المرضى. يرجى مراجعة بيانات المريض واستكمال الإجراءات المطلوبة.", // التفاصيل الكاملة
                Category = "المستخدمون",                               // اسم التصنيف
                CategoryColor = "#2798DF",                             // لون شارة التصنيف
                RelatedPage = "PatientDetailsView",                    // اسم الصفحة المرتبطة
                RelatedRecordId = 1005,                                // رقم السجل المرتبط
                CreatedAt = DateTime.Now.AddMinutes(-10),              // وقت الإشعار
                IsRead = false                                         // غير مقروء
            });

            _allNotifications.Add(new NotificationDtoModel
            {
                NotificationId = 2,                                    // رقم الإشعار
                Icon = "🏥",                                           // أيقونة المنشأة
                Title = "تسجيل منشأة جديدة",                           // عنوان الإشعار
                ShortMessage = "تم تسجيل منشأة جديدة باسم عيادة النور الطبية.", // الملخص القصير
                FullMessage = "تم تسجيل منشأة جديدة في النظام. يرجى مراجعة بيانات المنشأة وتفعيل الحساب.", // التفاصيل الكاملة
                Category = "المنشآت",                                 // اسم التصنيف
                CategoryColor = "#2DBB96",                             // لون شارة التصنيف
                RelatedPage = "FacilityDetailsView",                   // اسم الصفحة المرتبطة
                RelatedRecordId = 204,                                 // رقم السجل المرتبط
                CreatedAt = DateTime.Now.AddHours(-1),                 // وقت الإشعار
                IsRead = false                                         // غير مقروء
            });

            _allNotifications.Add(new NotificationDtoModel
            {
                NotificationId = 3,                                    // رقم الإشعار
                Icon = "📅",                                           // أيقونة الموعد
                Title = "تأكيد موعد",                                  // عنوان الإشعار
                ShortMessage = "تم تأكيد موعد جديد للمريضة فاطمة.",   // الملخص القصير
                FullMessage = "تم تأكيد موعد المريضة فاطمة بتاريخ 2026-10-28 الساعة 10:00 صباحًا.", // التفاصيل الكاملة
                Category = "المواعيد",                                 // اسم التصنيف
                CategoryColor = "#F2A51A",                             // لون شارة التصنيف
                RelatedPage = "AppointmentDetailsView",                // اسم الصفحة المرتبطة
                RelatedRecordId = 3001,                                // رقم السجل المرتبط
                CreatedAt = DateTime.Now.AddHours(-2),                 // وقت الإشعار
                IsRead = true                                          // مقروء مسبقاً
            });

            _allNotifications.Add(new NotificationDtoModel
            {
                NotificationId = 4,                                    // رقم الإشعار
                Icon = "💳",                                           // أيقونة الاشتراك
                Title = "تنبيه الاشتراك",                              // عنوان الإشعار
                ShortMessage = "انتهت صلاحية الاشتراك الخاص بك، يرجى تجديده.", // الملخص القصير
                FullMessage = "انتهت صلاحية الاشتراك الخاص بالمنشأة. يرجى فتح صفحة الاشتراكات لتجديد الباقة.", // التفاصيل الكاملة
                Category = "الاشتراكات",                               // اسم التصنيف
                CategoryColor = "#7654D9",                             // لون شارة التصنيف
                RelatedPage = "SubscriptionView",                      // اسم الصفحة المرتبطة
                RelatedRecordId = 15,                                  // رقم السجل المرتبط
                CreatedAt = DateTime.Now.AddHours(-4),                 // وقت الإشعار
                IsRead = false                                         // غير مقروء
            });
        }

        /// <summary>
        /// حساب وتحديث نص عدد الإشعارات غير المقروءة
        /// </summary>
        private void UpdateUnreadCount()
        {
            int unreadCount = _allNotifications.Count(x => !x.IsRead); // عدّ الإشعارات التي لم تُقرأ بعد
            UnreadCountText = $"{unreadCount} غير مقروء";              // تحديث النص مع إطلاق OnPropertyChanged
        }

        /// <summary>
        /// فلترة الإشعارات حسب التصنيف المختار وتحديث القائمة الظاهرة
        /// </summary>
        private void ApplyCategoryFilter(string category)
        {
            SelectedCategory = category;                               // حفظ التصنيف النشط
            NotificationsList.Clear();                                 // تفريغ القائمة الظاهرة قبل إعادة التعبئة

            string categoryName = category switch                      // تحويل رمز الزر إلى اسم التصنيف العربي
            {
                "users" => "المستخدمون",
                "facilities" => "المنشآت",
                "appointments" => "المواعيد",
                "laboratory" => "المختبر",
                "subscriptions" => "الاشتراكات",
                "system" => "النظام",
                _ => string.Empty
            };

            var filtered = category == "all"                           // إذا كان التصنيف "الكل"
                ? _allNotifications                                    // عرض جميع الإشعارات
                : _allNotifications.Where(x => x.Category == categoryName); // وإلا عرض التصنيف المطابق فقط

            foreach (var item in filtered)
                NotificationsList.Add(item);                           // إضافة النتائج إلى القائمة المربوطة بالواجهة
        }

        /// <summary>
        /// تعليم جميع الإشعارات كمقروءة دفعة واحدة
        /// </summary>
        private void ExecuteMarkAllAsRead()
        {
            foreach (var item in _allNotifications)
                item.IsRead = true;                                    // تحويل حالة كل إشعار إلى مقروء

            UpdateUnreadCount();                                       // تصفير عداد غير المقروء
        }

        /// <summary>
        /// فتح الشاشة المرتبطة بالإشعار المحدد
        /// </summary>
        private void ExecuteOpenRelatedRecord()
        {
            if (SelectedNotification == null)                          // التحقق من اختيار إشعار أولاً
            {
                MessageBox.Show("يرجى اختيار إشعار أولًا.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning); // تنبيه المستخدم
                return;
            }

            long? recordId = SelectedNotification.RelatedRecordId;     // جلب رقم السجل المرتبط

            switch (SelectedNotification.RelatedPage)                  // التوجيه حسب الصفحة المرتبطة
            {
                case "PatientDetailsView":
                    MessageBox.Show($"سيتم فتح تفاصيل المريض رقم {recordId}", "فتح السجل", MessageBoxButton.OK, MessageBoxImage.Information);
                    break;

                case "AppointmentDetailsView":
                    MessageBox.Show($"سيتم فتح تفاصيل الموعد رقم {recordId}", "فتح السجل", MessageBoxButton.OK, MessageBoxImage.Information);
                    break;

                case "SubscriptionView":
                    MessageBox.Show("سيتم فتح صفحة الاشتراكات.", "فتح السجل", MessageBoxButton.OK, MessageBoxImage.Information);
                    break;

                default:
                    MessageBox.Show("لا توجد واجهة مرتبطة بهذا الإشعار.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                    break;
            }
        }
    }
}