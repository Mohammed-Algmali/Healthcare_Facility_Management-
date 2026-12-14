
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
        /// ثوابت صلاحيات وحدة المنشآت الطبية (Module: facilities)
        /// مطابقة حرفياً لجدول tbPermissions في PostgreSQL.
        /// </summary>
        public static class Facilities
        {
            // =================================================================
            // 1. صلاحية الصفحة الرئيسية للوحدة (PAGE)
            // =================================================================

            // صلاحية فتح والدخول إلى صفحات وحدة المنشآت
            public const string Page = "facilities.page";

            // =================================================================
            // 2. صلاحيات العمليات الرئيسية (ACTION - ترتبط بـ DataScope)
            // =================================================================

            // صلاحية عرض جدول قائمة المنشآت (شاشة إدارة المنشآت)
            public const string ViewList = "facilities.view_list";

            // صلاحية عرض تفاصيل وإعدادات منشأة طبية
            public const string ViewDetails = "facilities.view_details";

            // صلاحية البحث في قائمة المنشآت
            public const string Search = "facilities.search";

            // صلاحية إنشاء وإضافة منشأة طبية جديدة
            public const string Create = "facilities.create";

            // الصلاحية الأب المسؤولة عن السماح بتعديل بيانات المنشأة
            public const string Update = "facilities.update";

            // =================================================================
            // 3. صلاحيات تعديل الحقول الدقيقة (FIELD - تابعة لـ facilities.update)
            // =================================================================

            // صلاحية تعديل اسم المنشأة
            public const string UpdateName = "facilities.update.name";

            // صلاحية تعديل رمز المنشأة (Code)
            public const string UpdateCode = "facilities.update.code";

            // صلاحية تعديل نوع المنشأة (عيادة، مستشفى، مركز طبي...)
            public const string UpdateType = "facilities.update.type";

            // صلاحية تعديل رقم هاتف المنشأة
            public const string UpdatePhone = "facilities.update.phone";

            // صلاحية تعديل البريد الإلكتروني للمنشأة
            public const string UpdateEmail = "facilities.update.email";

            // صلاحية تعديل الدولة
            public const string UpdateCountry = "facilities.update.country";

            // صلاحية تعديل المحافظة / المدينة
            public const string UpdateCity = "facilities.update.city";

            // صلاحية تعديل العنوان التفصيلي
            public const string UpdateAddress = "facilities.update.address";

            // صلاحية تعديل رقم ترخيص المنشأة
            public const string UpdateLicenseNumber = "facilities.update.license_number";

            // صلاحية تعديل الموقع الإلكتروني للمنشأة
            public const string UpdateWebsite = "facilities.update.website";

            // صلاحية تعديل تاريخ إصدار الترخيص
            public const string UpdateLicenseIssueDate = "facilities.update.license_issue_date";

            // صلاحية تعديل تاريخ انتهاء الترخيص
            public const string UpdateLicenseExpiryDate = "facilities.update.license_expiry_date";

            // صلاحية تعديل حالة المنشأة (Active / Suspended...)
            public const string UpdateStatus = "facilities.update.status";
        }
    }
}