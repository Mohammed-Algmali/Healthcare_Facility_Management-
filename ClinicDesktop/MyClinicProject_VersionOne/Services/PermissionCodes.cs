
namespace MyClinicProject_VersionOne.Services
{
    /// <summary>
    /// كلاس الثوابت المركزية لأكواد الصلاحيات في النظام (Permission Codes):
    /// وظيفته توحيد أسماء الصلاحيات بين قاعدة البيانات و FastAPI وواجهات WPF
    /// لتفادي الأخطاء الإملائية (Magic Strings) وتسهيل التعديل والبحث لاحقاً.
    /// </summary>
    public static class PermissionCodes
    {
        /// <summary>
        /// ثوابت صلاحيات وحدة المنشآت الطبية (Module: facilities).
        /// مطابقة لأكواد الصلاحيات في PostgreSQL.
        /// </summary>
        public static class Facilities
        {
            // =================================================================
            // 1. صلاحية الصفحة الرئيسية للوحدة (PAGE)
            // =================================================================

            // صلاحية فتح والدخول إلى صفحات وحدة المنشآت
            public const string Page = "facilities.page";

            // =================================================================
            // 2. صلاحيات العمليات الرئيسية (ACTION)
            // =================================================================

            // عرض جدول قائمة المنشآت
            public const string ViewList = "facilities.view_list";

            // عرض تفاصيل وإعدادات منشأة طبية
            public const string ViewDetails = "facilities.view_details";

            // البحث في قائمة المنشآت
            public const string Search = "facilities.search";

            // إنشاء وإضافة منشأة طبية جديدة
            public const string Create = "facilities.create";

            // الصلاحية الأب المسؤولة عن تعديل بيانات المنشأة
            public const string Update = "facilities.update";

            // =================================================================
            // 3. صلاحيات تعديل الحقول الدقيقة (FIELD)
            // =================================================================

            // تعديل اسم المنشأة
            public const string UpdateName = "facilities.update.name";

            // تعديل رمز المنشأة
            public const string UpdateCode = "facilities.update.code";

            // تعديل نوع المنشأة
            public const string UpdateType = "facilities.update.type";

            // تعديل رقم هاتف المنشأة
            public const string UpdatePhone = "facilities.update.phone";

            // تعديل البريد الإلكتروني للمنشأة
            public const string UpdateEmail = "facilities.update.email";

            // تعديل الدولة
            public const string UpdateCountry = "facilities.update.country";

            // تعديل المحافظة أو المدينة
            public const string UpdateCity = "facilities.update.city";

            // تعديل العنوان التفصيلي
            public const string UpdateAddress = "facilities.update.address";

            // تعديل رقم ترخيص المنشأة
            public const string UpdateLicenseNumber = "facilities.update.license_number";

            // تعديل الموقع الإلكتروني للمنشأة
            public const string UpdateWebsite = "facilities.update.website";

            // تعديل تاريخ إصدار الترخيص
            public const string UpdateLicenseIssueDate = "facilities.update.license_issue_date";

            // تعديل تاريخ انتهاء الترخيص
            public const string UpdateLicenseExpiryDate = "facilities.update.license_expiry_date";

            // تعديل حالة المنشأة
            public const string UpdateStatus = "facilities.update.status";
        }

        /// <summary>
        /// ثوابت صلاحيات وحدة الموظفين والأطباء (Module: human_resources).
        /// </summary>
        public static class Employees
        {
            // =================================================================
            // 1. صلاحية الصفحة الرئيسية للوحدة (PAGE)
            // =================================================================

            // فتح واجهة إدارة الموظفين
            public const string Page = "employees.page";

            // =================================================================
            // 2. صلاحيات العمليات الرئيسية (ACTION)
            // =================================================================

            // عرض قائمة الموظفين والأطباء
            public const string ViewList = "employees.view_list";

            // عرض التفاصيل الكاملة لملف الموظف
            public const string ViewDetails = "employees.view_details";

            // تسجيل وإضافة موظف أو طبيب جديد
            public const string Create = "employees.create";

            // تعديل بيانات الموظف وحسابه
            public const string Update = "employees.update";

            // =================================================================
            // 3. صلاحيات تعديل حقول حساب المستخدم للموظف (FIELD)
            // =================================================================

            // تعديل الاسم الكامل للموظف
            public const string UpdateUserFullName = "employees.update.user_full_name";

            // تعديل اسم الدخول
            public const string UpdateUsername = "employees.update.username";

            // تعديل البريد الإلكتروني
            public const string UpdateEmail = "employees.update.email";

            // تعديل رقم الهاتف
            public const string UpdatePhone = "employees.update.phone";

            // تعديل الجنس
            public const string UpdateGender = "employees.update.gender";

            // تعديل تاريخ الميلاد
            public const string UpdateBirthDate = "employees.update.birth_date";

            // تعديل عنوان السكن
            public const string UpdateAddress = "employees.update.address";

            // تعديل حالة حساب الدخول
            public const string UpdateUserStatus = "employees.update.user_status";

            // تغيير الدور الوظيفي للموظف
            public const string UpdateRoleId = "employees.update.role_id";

            // =================================================================
            // 4. صلاحيات تعديل البيانات المهنية والطبية (FIELD)
            // =================================================================

            // تعديل رقم ترخيص مزاولة المهنة
            public const string UpdateMedicalLicense = "employees.update.medical_license";

            // تعديل التخصص الطبي
            public const string UpdateSpecialization = "employees.update.specialization";

            // تعديل المؤهل العلمي
            public const string UpdateQualification = "employees.update.qualification";

            // تعديل هاتف الطوارئ
            public const string UpdateEmergencyPhone = "employees.update.emergency_phone";

            // تعديل الملاحظات الإدارية
            public const string UpdateNotes = "employees.update.notes";

            // تعديل الحالة الوظيفية
            public const string UpdateEmployeeStatus = "employees.update.employee_status";
        }

        // =====================================================================
        // ثوابت صلاحيات إدارة الورديات (Module: human_resources)
        // =====================================================================

        public static class Shifts
        {
            // -------------------------------------------------------------
            // 1. صلاحية دخول واجهة الورديات (PAGE)
            // -------------------------------------------------------------

            public const string Page = "shifts.page";

            // -------------------------------------------------------------
            // 2. صلاحيات العمليات الرئيسية (ACTION)
            // -------------------------------------------------------------

            // عرض قائمة الورديات
            public const string ViewList = "shifts.view_list";

            // عرض تفاصيل الوردية
            public const string ViewDetails = "shifts.view_details";

            // إنشاء وردية جديدة
            public const string Create = "shifts.create";

            // تعديل بيانات الوردية
            public const string Update = "shifts.update";

            // -------------------------------------------------------------
            // 3. صلاحيات تعديل حقول الوردية (FIELD)
            // -------------------------------------------------------------

            // تعديل اسم الوردية
            public const string UpdateName = "shifts.update.name";

            // تعديل وقت بداية الوردية
            public const string UpdateStartTime = "shifts.update.start_time";

            // تعديل وقت نهاية الوردية
            public const string UpdateEndTime = "shifts.update.end_time";

            // تعديل فترة السماح
            public const string UpdateGracePeriod = "shifts.update.grace_period";

            // تعديل إجمالي ساعات العمل
            public const string UpdateTotalHours = "shifts.update.total_hours";

            // تعديل نوع الوردية
            public const string UpdateType = "shifts.update.type";

            // تعديل حالة الوردية
            public const string UpdateStatus = "shifts.update.status";
        }

        // =====================================================================
        // ثوابت صلاحيات إسناد مناوبات الموظفين (Employee Shifts)
        // Module: human_resources
        // =====================================================================

        public static class EmployeeShifts
        {
            // -------------------------------------------------------------
            // 1. صلاحية دخول واجهة جدولة مناوبات الموظفين (PAGE)
            // -------------------------------------------------------------

            // السماح بفتح واجهة جدولة مناوبات الموظفين
            public const string Page = "employee_shifts.page";

            // -------------------------------------------------------------
            // 2. صلاحيات العمليات الرئيسية (ACTION)
            // -------------------------------------------------------------

            // إسناد وردية إلى موظف
            public const string Assign = "employee_shifts.assign";

            // عرض المناوبات المسندة للموظفين
            public const string ViewAssignments = "employee_shifts.view_assignments";

            // الصلاحية الأب المسؤولة عن تعديل إسناد المناوبة
            public const string Update = "employee_shifts.update";

            // -------------------------------------------------------------
            // 3. صلاحيات تعديل حقول إسناد المناوبة (FIELD)
            // -------------------------------------------------------------

            // تغيير الوردية المسندة للموظف
            public const string UpdateShiftId = "employee_shifts.update.shift_id";

            // تعديل أيام عمل الموظف
            public const string UpdateWorkDays = "employee_shifts.update.work_days";

            // تعديل تاريخ بداية سريان المناوبة
            public const string UpdateEffectiveFrom = "employee_shifts.update.effective_from";

            // تعديل تاريخ نهاية سريان المناوبة
            public const string UpdateEffectiveTo = "employee_shifts.update.effective_to";

            // تعديل حالة إسناد المناوبة
            public const string UpdateStatus = "employee_shifts.update.status";

            // تعديل ملاحظات إسناد المناوبة
            public const string UpdateNotes = "employee_shifts.update.notes";
        }
    }
}
