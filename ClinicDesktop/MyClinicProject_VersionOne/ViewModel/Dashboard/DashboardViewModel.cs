

namespace MyClinicProject_VersionOne.ViewModel.Dashboard
{
    /// <summary>
    /// نموذج العرض الرئيسي للوحة التحكم (DashboardViewModel):
    /// يدير التنقل بين شاشات النظام عبر RelayCommand ويضبط ظهور الأزرار والشاشة الافتراضية ديناميكياً
    /// بناءً على اسم الدور والصلاحيات الفعلية القادمة من FastAPI عبر UserSession دون أي قيم ثابتة.
    /// </summary>
    public class DashboardViewModel : ViewModelBase
    {
        // =========================================================================
        // 1. خصائص معلومات المستخدم الحالي في الشريط العلوي
        // =========================================================================

        /// <summary>الاسم الكامل للمستخدم المسجل دخوله حالياً.</summary>
        public string CurrentUserName { get; set; }

        /// <summary>اسم الدور الوظيفي القادم مباشرة من قاعدة البيانات عبر UserSession (ديناميكي لأي دور جديد).</summary>
        public string CurrentUserRole { get; set; }


        // =========================================================================
        // 2. خصائص الصلاحيات الديناميكية للتحكم في إظهار وإخفاء أزرار القائمة الجانبية
        // =========================================================================

        /// <summary>هل المنشأة النشطة من نوع Platform (وفق القاعدة الذهبية من PermissionService).</summary>
        public bool IsPlatformFacility => UserSession.IsPlatformFacility;

        /// <summary>صلاحية عرض شاشة «إدارة المنشآت» (facilities.view_list).</summary>
        public bool CanViewFacilitiesList => UserSession.HasPermission(PermissionCodes.Facilities.ViewList);

        /// <summary>صلاحية فتح شاشة «إعدادات المنشأة» (facilities.view_details).</summary>
        public bool CanViewFacilitySettings => UserSession.HasPermission(PermissionCodes.Facilities.ViewDetails);

        /// <summary>تحديد هل للمستخدم صلاحية الدخول لأي شاشة ضمن وحدة المنشآت.</summary>
        public bool HasAnyFacilityAccess => UserSession.HasAnyPermission(
            PermissionCodes.Facilities.ViewList,
            PermissionCodes.Facilities.ViewDetails
        );


        // =========================================================================
        // 3. الشاشة النشطة حالياً وأمر التنقل الرئيسي (RelayCommand)
        // =========================================================================

        private object? _currentView;
        /// <summary>الـ ViewModel أو الشاشة المعروضة حالياً داخل منطقة المحتوى الرئيسية للوحة التحكم.</summary>
        public object? CurrentView
        {
            get => _currentView;
            set
            {
                _currentView = value;
                OnPropertyChanged();
            }
        }

        /// <summary>أمر التنقل بين صفحات النظام من القائمة الجانبية مع التحقق من الصلاحيات عبر canExecute.</summary>
        public RelayCommand NavigateToHomeCommand { get; }


        // =========================================================================
        // 4. دالة البناء (Constructor)
        // =========================================================================

        public DashboardViewModel()
        {
            // تحميل اسم المستخدم مباشرة من الجلسة الحالية
            CurrentUserName = UserSession.FullName;

            // عرض اسم الدور كما يأتي من قاعدة البيانات مباشرة دون أي switch ثابت
            CurrentUserRole = string.IsNullOrWhiteSpace(UserSession.RoleName)
                ? "مستخدم"
                : UserSession.RoleName.Trim();

            // فتح الشاشة الافتراضية المناسبة ديناميكياً حسب الصلاحيات الفعلية للمستخدم
            InitializeDefaultView();

            // ربط أمر التنقل بـ RelayCommand مع تفعيل التحقق المسبق عبر canExecute
            NavigateToHomeCommand = new RelayCommand(
                execute: parameter =>
                {
                    if (parameter is string pageName)
                    {
                        NavigateToPage(pageName);
                    }
                },
                canExecute: parameter => parameter is string pageName && CanNavigateToPage(pageName)
            );
        }


        // =========================================================================
        // 5. دوال داخلية مساعدة لتهيئة الشاشة الافتراضية والتحقق من الصلاحيات والتنقل
        // =========================================================================

        /// <summary>
        /// تحديد الشاشة الافتراضية عند فتح لوحة التحكم بناءً على الصلاحيات الفعلية للجلسة:
        /// - من يملك صلاحية قائمة المنشآت تفتح له شاشة «إدارة المنشآت».
        /// - وإلا إن كان يملك صلاحية عرض التفاصيل تفتح له شاشة «إعدادات المنشأة» لمنشأته.
        /// </summary>
        private void InitializeDefaultView()
        {
            if (CanViewFacilitiesList)
            {
                CurrentView = new FacilityListViewModel();
                return;
            }

            if (CanViewFacilitySettings && UserSession.FacilityId.HasValue && UserSession.FacilityId.Value > 0)
            {
                CurrentView = new FacilitySettingsViewModel((int)UserSession.FacilityId.Value);
                return;
            }

            // في حال لم يمتلك المستخدم أياً من الشاشتين نترك منطقة العرض فارغة بأمان
            CurrentView = null;
        }

        /// <summary>
        /// دالة فحص صلاحية الانتقال إلى الصفحة المطلوبة (تُستخدم داخل canExecute في RelayCommand):
        /// أي صفحة لم تُربط بصلاحية بعد تعيد true مؤقتاً حتى يتم تفعيل صلاحيات وحدتها.
        /// </summary>
        private bool CanNavigateToPage(string pageName)
        {
            return pageName switch
            {
                "FacilityListView" => CanViewFacilitiesList,
                "FacilitySettingsView" => CanViewFacilitySettings,
                _ => true
            };
        }

        /// <summary>
        /// تنفيذ التنقل إلى الشاشة المطلوبة مع حماية إضافية بالتحقق من الصلاحيات للشاشات المحمية.
        /// </summary>
        private void NavigateToPage(string pageName)
        {
            switch (pageName)
            {
                // =================================================
                // 1. القسم الأول: المنشآت والباقات والاشتراكات
                // =================================================
                case "FacilityListView":
                    // منع فتح شاشة قائمة المنشآت إذا لم يمتلك المستخدم صلاحية facilities.view_list
                    if (!CanViewFacilitiesList)
                    {
                        ToastNotificationWindow.ShowToast(
                            "ليس لديك صلاحية الوصول إلى شاشة إدارة المنشآت.",
                            isError: true
                        );
                        break;
                    }

                    CurrentView = new FacilityListViewModel();
                    break;

                case "PlanListView":
                    CurrentView = new PlanListViewModel();
                    break;

                case "SubscriptionListView":
                    CurrentView = new SubscriptionListViewModel();
                    break;

                case "SubscriptionChangesLogView":
                    CurrentView = new SubscriptionChangesLogViewModel();
                    break;

                // =================================================
                // فريق المنصة والأدوار
                // =================================================
                case "PlatformTeamListView":
                    CurrentView = new PlatformTeamListViewModel();
                    break;

                case "RoleListView":
                    CurrentView = new RoleListViewModel();
                    break;

                // =================================================
                // 2. الموارد البشرية والدوام
                // =================================================
                case "EmployeeListView":
                    CurrentView = new EmployeeListViewModel();
                    break;

                case "AttendanceListView":
                    CurrentView = new AttendanceListViewModel();
                    break;

                case "ShiftListView":
                    CurrentView = new ShiftListViewModel();
                    break;

                case "DailyShiftsTabView":
                    CurrentView = new DailyShiftsTabViewModel();
                    break;

                case "JobListView":
                    CurrentView = new JobListViewModel();
                    break;

                case "AuditLogView":
                    CurrentView = new AuditLogViewModel();
                    break;

                // =================================================
                // 3. المرضى والعمليات الطبية
                // =================================================
                case "PatientListView":
                    CurrentView = new PatientListView();
                    break;

                case "AppointmentListView":
                    CurrentView = new AppointmentListViewModel();
                    break;

                case "VisitListView":
                    CurrentView = new VisitListViewModel();
                    break;

                case "SurgeryListView":
                    CurrentView = new SurgeryListViewModel();
                    break;

                case "ChronicDiseasesListView":
                    CurrentView = new AllergyListViewModel();
                    break;

                case "MedicenTabView":
                    CurrentView = new MedicineListViewModel();
                    break;

                case "PrescriptionTabView":
                    CurrentView = new PrescriptionListViewModel();
                    break;

                case "LabOrderTabView":
                    CurrentView = new LabOrdersTabViewModel();
                    break;

                // =================================================
                // 4. الإشعارات وإعدادات المنشأة
                // =================================================
                case "NotificationTabView":
                    CurrentView = new NotificationDtoViewModel();
                    break;

                case "FacilitySettingsView":
                    // التحقق من صلاحية عرض تفاصيل وإعدادات المنشأة قبل فتح الشاشة
                    if (!CanViewFacilitySettings)
                    {
                        ToastNotificationWindow.ShowToast(
                            "ليس لديك صلاحية الوصول إلى إعدادات المنشأة.",
                            isError: true
                        );
                        break;
                    }

                    // الاعتماد مباشرة على معرف المنشأة النشطة القادم من FastAPI في الجلسة
                    if (!UserSession.FacilityId.HasValue || UserSession.FacilityId.Value <= 0)
                    {
                        ToastNotificationWindow.ShowToast(
                            "لا توجد منشأة مرتبطة بهذا الحساب في الجلسة الحالية.",
                            isError: true
                        );
                        break;
                    }

                    CurrentView = new FacilitySettingsViewModel((int)UserSession.FacilityId.Value);
                    break;
            }
        }
    }
}