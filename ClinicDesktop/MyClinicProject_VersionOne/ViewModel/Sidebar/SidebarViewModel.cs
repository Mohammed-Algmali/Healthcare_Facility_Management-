using System.Collections.Generic;
using System.Collections.ObjectModel;
using MyClinicProject_VersionOne.Services;

namespace MyClinicProject_VersionOne.ViewModel.Sidebar
{
    /// <summary>
    /// نموذج العرض الأساسي المسؤول عن إدارة القائمة الجانبية (Sidebar) بالكامل:
    /// 1. يبني عناصر القائمة ديناميكياً بناءً على الصلاحيات الفعلية في UserSession.
    /// 2. يُخفي أي عنصر فرعي لا يمتلك المستخدم صلاحيته، ويُخفي القسم الرئيسي تلقائياً إذا خلا من العناصر.
    /// 3. يعتمد على ViewModelBase في إشعارات تغيير الخصائص (INotifyPropertyChanged) دون تكرار.
    /// </summary>
    public class SidebarViewModel : ViewModelBase
    {
        // =========================================================================
        // 1. الخصائص المربوطة بواجهة القائمة الجانبية
        // =========================================================================

        // متغير داخلي لحفظ حالة القائمة الجانبية (هل هي ممتدة أم مصغّرة)
        private bool _isSidebarExpanded = true;

        /// <summary>
        /// القائمة التي تحتوي على العناصر الرئيسية والفرعية المسموح بها للمستخدم الحالي فقط.
        /// استخدام ObservableCollection يضمن تحديث الواجهة تلقائياً عند إعادة البناء (مثل تبديل المنشأة).
        /// </summary>
        public ObservableCollection<SidebarItemViewModel> MenuItems { get; } = new();

        /// <summary>
        /// خاصية للتحكم في تمديد أو تصغير القائمة الجانبية وتحديث الواجهة فوراً.
        /// </summary>
        public bool IsSidebarExpanded
        {
            get => _isSidebarExpanded;
            set
            {
                if (_isSidebarExpanded != value)
                {
                    _isSidebarExpanded = value;
                    OnPropertyChanged(); // استخدام OnPropertyChanged الموروثة من ViewModelBase
                }
            }
        }

        // =========================================================================
        // 2. دوال البناء (Constructors)
        // =========================================================================

        /// <summary>
        /// المشيّد الأساسي المعتمد في النظام الديناميكي:
        /// يبني القائمة مباشرة من صلاحيات الجلسة الحالية في UserSession دون الحاجة لـ AccountType.
        /// </summary>
        public SidebarViewModel()
        {
            RefreshMenu();
        }

        // =========================================================================
        // 3. بناء القائمة وتحديثها ديناميكياً حسب الصلاحيات
        // =========================================================================

        /// <summary>
        /// مسح القائمة وإعادة بنائها وفق الصلاحيات الفعلية للمستخدم الحالي.
        /// تُستدعى عند فتح لوحة التحكم، ويمكن استدعاؤها مجدداً فور تبديل المنشأة (switch-facility).
        /// </summary>
        public void RefreshMenu()
        {
            // تفريغ العناصر السابقة لمنع بقاء قوائم جلسة أو منشأة سابقة
            MenuItems.Clear();

            // بناء القائمة الموحدة مع تصفية العناصر بالصلاحيات
            BuildDynamicMenu();
        }

        /// <summary>
        /// بناء القائمة الجانبية الموحدة للنظام:
        /// - العناصر المرتبطة بصلاحية تُفحص عبر UserSession.HasPermission أو HasAnyPermission.
        /// - العناصر التي تُمرَّر لها صلاحية null تبقى ظاهرة مؤقتاً لحين تفعيل صلاحيات وحداتها.
        /// </summary>
        private void BuildDynamicMenu()
        {
            // 1. لوحة التحكم الرئيسية
            AddTopLevelItemIfAllowed(
                title: "لوحة التحكم",
                icon: "📊",
                pageName: "Dashboard",
                requiredPermission: null
            );

            // 2. المنشأة والفروع (مربوطة بصلاحية facilities.view_list لشاشة قائمة المنشآت)
            AddGroupIfAllowed(
                title: "المنشأة والفروع",
                icon: "🏥",
                childrenSpecs: new[]
                {
                    // يظهر فقط لمن يملك صلاحية عرض قائمة المنشآت (facilities.view_list)
                    ("بيانات المنشأة", "FacilityListView", (string?)PermissionCodes.Facilities.ViewList),
                    ("الباقات و الاسعار", "PlanListView", null),
                    ("الاشتراكات", "SubscriptionListView", null),
                    ("تغيرات الاشتراكات", "SubscriptionChangesLogView", null)
                }
            );

            // 3. الموارد البشرية: ملفات الموظفين والدوام والمناوبات
            AddGroupIfAllowed(
                title: "الموارد البشرية",
                icon: "👥",
                childrenSpecs: new (string Title, string PageName, string[]? RequiredPermissions)[]
                {
                    // يظهر لمن يملك صلاحية الدخول للوحدة أو عرض القائمة أو إضافة موظف جديد
                    (
                        "ملفات الموظفين",
                        "EmployeeListView",
                        new[]
                        {
                            PermissionCodes.Employees.Page,
                            PermissionCodes.Employees.ViewList,
                            PermissionCodes.Employees.Create
                        }
                    ),
                    ("الحضور والانصراف", "AttendanceListView", null),
                   // تظهر واجهة المناوبات لمن يملك إحدى صلاحيات دخول الوحدة أو عرض القائمة أو الإسناد
                    (
                        "المناوبات",
                        "DailyShiftsTabView",
                        new[]
                        {
                            PermissionCodes.EmployeeShifts.Page,
                            PermissionCodes.EmployeeShifts.ViewAssignments,
                            PermissionCodes.EmployeeShifts.Assign
                        }
                    ),
                   // تظهر واجهة الورديات لمن يملك إحدى صلاحيات دخول الوحدة أو عرض القائمة أو الإنشاء
                    (
                        "الدوام والمناوبات",
                        "ShiftListView",
                        new[]
                        {
                            PermissionCodes.Shifts.Page,
                            PermissionCodes.Shifts.ViewList,
                            PermissionCodes.Shifts.Create
                        }
                    ),
                    ("تقييم الأداء والتدريب", "SurgeryListView", null)
                }
            );

            // 4. المستخدمون والصلاحيات: إدارة الحسابات والأدوار والوصول
            AddGroupIfAllowed(
                title: "المستخدمون والصلاحيات",
                icon: "🔐",
                childrenSpecs: new[]
                {
                    ("إدارة المستخدمين", "PlatformTeamListView", (string?)null),
                    ("الأدوار والصلاحيات", "RoleListView", null),
                    ("الاشعارات", "NotificationTabView", null),
                    ("سجل الصلاحيات", "PermissionAudit", null)
                }
            );

            // 5. الإدارة الطبية: الأدوية والوصفات والمختبرات والعمليات
            AddGroupIfAllowed(
                title: "الإدارة الطبية",
                icon: "🩺",
                childrenSpecs: new[]
                {
                    ("الادويه", "MedicenTabView", (string?)null),
                    ("الوصفات", "PrescriptionTabView", null),
                    ("المختبرات", "LabOrderTabView", null),
                    ("الصيدلية", "Pharmacy", null),
                    ("العمليات والتخدير", "Operations", null),
                    ("الوصفات وطلبات الفحوصات", "MedicalOrders", null)
                }
            );

            // 6. المرضى والمواعيد: التسجيل والملفات الطبية وإدارة الزيارات
            AddGroupIfAllowed(
                title: "المرضى والمواعيد",
                icon: "🗓️",
                childrenSpecs: new[]
                {
                    ("جميع المرضى", "PatientListView", (string?)null),
                  /*  ("إضافة مريض جديد", "llPatient", null),*/
                    ("الملفات الطبية", "MedicalRecords", null),
                    ("تاريخ الزيارات", "VisitListView", null),
                    ("جميع المواعيد", "AppointmentListView", null),
                    ("الامراض المزمنه", "ChronicDiseasesListView", null),
                   /* ("الحضور وقوائم الانتظار", "WaitingList", null),
                    ("إعادة الجدولة والإلغاء", "AppointmentChanges", null)*/
                }
            );

            // 7. التقارير والإحصائيات: متابعة الأداء ومقارنة الفروع
            AddGroupIfAllowed(
                title: "التقارير والإحصائيات",
                icon: "📈",
                childrenSpecs: new[]
                {
                    ("تقارير الفروع", "BranchReports", (string?)null),
                    ("تقارير المرضى والمواعيد", "PatientReports", null),
                    ("تقارير الموارد البشرية", "HRReports", null),
                    ("تقارير المشتريات والمخزون", "InventoryReports", null),
                    ("مقارنة أداء الفروع", "BranchPerformance", null)
                }
            );

            // 8. التواصل والإشعارات: التنبيهات والتعميمات وسجل الإشعارات
            AddGroupIfAllowed(
                title: "التواصل والإشعارات",
                icon: "📢",
                childrenSpecs: new[]
                {
                    ("الإشعارات الإدارية", "Notifications", (string?)null),
                    ("التعميمات", "Announcements", null),
                    ("قوالب الإشعارات", "NotificationTemplates", null),
                    ("سجل الإشعارات", "NotificationHistory", null)
                }
            );

            // 9. سجل العمليات
            AddTopLevelItemIfAllowed(
                title: "سجل العمليات",
                icon: "📜",
                pageName: "AuditLogView",
                requiredPermission: null
            );

            // 10. الإعدادات والاشتراك (عنصر «الإعدادات» مربوط بصلاحية facilities.view_details)
            AddGroupIfAllowed(
                title: "الإعدادات والاشتراك",
                icon: "⚙️",
                childrenSpecs: new[]
                {
                    ("سجلات التدقيق", "AuditLogView", (string?)null),
                    ("تفضيلات الإشعارات", "NotificationSettings", null),
                    ("الوحدات المفعّلة", "EnabledModules", null),
                    ("الباقة وتجديد الاشتراك", "Subscription", null),
                    // يظهر فقط لمن يملك صلاحية عرض تفاصيل وإعدادات المنشأة (facilities.view_details)
                    ("الإعدادات", "FacilitySettingsView", PermissionCodes.Facilities.ViewDetails)
                }
            );
        }

        // =========================================================================
        // 4. دوال داخلية مساعدة للتحقق من الصلاحيات وإضافة العناصر
        // =========================================================================

        /// <summary>
        /// فحص هل العنصر مسموح بعرضه:
        /// - إذا لم تُحدد صلاحيات (null أو فارغة): يُسمح بعرضه مؤقتاً لحين تفعيل صلاحيات وحدته.
        /// - إذا حُددت صلاحية واحدة أو أكثر: يكفي امتلاك المستخدم لإحداها عبر UserSession.HasAnyPermission.
        /// </summary>
        private static bool IsAllowed(params string[]? requiredPermissions)
        {
            if (requiredPermissions == null || requiredPermissions.Length == 0)
                return true;

            return UserSession.HasAnyPermission(requiredPermissions);
        }

        /// <summary>
        /// إضافة عنصر رئيسي مستقل (بدون أبناء) إلى القائمة الجانبية فقط إذا امتلك المستخدم صلاحيته.
        /// </summary>
        private void AddTopLevelItemIfAllowed(
            string title,
            string icon,
            string pageName,
            string? requiredPermission)
        {
            var perms = string.IsNullOrWhiteSpace(requiredPermission)
                ? null
                : new[] { requiredPermission };

            if (!IsAllowed(perms))
                return;

            MenuItems.Add(new SidebarItemViewModel
            {
                Title = title,
                Icon = icon,
                PageName = pageName
            });
        }

        /// <summary>
        /// صيغة مختصرة لإضافة مجموعة عناصر بصلاحية مفردة لكل عنصر فرعي.
        /// </summary>
        private void AddGroupIfAllowed(
            string title,
            string icon,
            IEnumerable<(string Title, string PageName, string? RequiredPermission)> childrenSpecs)
        {
            var normalizedSpecs = new List<(string Title, string PageName, string[]? RequiredPermissions)>();
            foreach (var child in childrenSpecs)
            {
                var perms = string.IsNullOrWhiteSpace(child.RequiredPermission)
                    ? null
                    : new[] { child.RequiredPermission };

                normalizedSpecs.Add((child.Title, child.PageName, perms));
            }

            AddGroupIfAllowed(title, icon, normalizedSpecs);
        }

        /// <summary>
        /// إنشاء قسم رئيسي وتعبئة العناصر الفرعية المسموحة فقط؛
        /// وفي حال لم يتبقَّ أي عنصر فرعي مسموح به، لا يُضاف القسم الرئيسي نهائياً للقائمة.
        /// </summary>
        private void AddGroupIfAllowed(
            string title,
            string icon,
            IEnumerable<(string Title, string PageName, string[]? RequiredPermissions)> childrenSpecs)
        {
            var group = new SidebarItemViewModel
            {
                Title = title,
                Icon = icon
            };

            // فحص كل عنصر فرعي وإضافة المسموح به فقط
            foreach (var child in childrenSpecs)
            {
                if (!IsAllowed(child.RequiredPermissions))
                    continue;

                group.Children.Add(new SidebarItemViewModel
                {
                    Title = child.Title,
                    PageName = child.PageName
                });
            }

            // لا نعرض القسم الرئيسي في القائمة الجانبية إلا إذا احتوى على عنصر فرعي واحد مسموح به على الأقل
            if (group.Children.Count > 0)
            {
                MenuItems.Add(group);
            }
        }
    }
}