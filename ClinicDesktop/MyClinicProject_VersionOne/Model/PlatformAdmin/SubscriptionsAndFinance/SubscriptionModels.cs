using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace MyClinicProject_VersionOne.Model.PlatformAdmin.SubscriptionsAndFinance
{
    #region 1. موديلات أسعار الباقات (PlanPrices)

    /// <summary>
    /// بند السعر الواحد المرسل داخل طلب إنشاء الباقة (لا يحتاج PlanId مسبقاً).
    /// </summary>
    public class PlanPriceItemCreateModel
    {
        [JsonPropertyName("BillingCycle")]
        public string BillingCycle { get; set; } = "Monthly";         // دورة الفوترة (Monthly, Quarterly, Annually)

        [JsonPropertyName("PriceAmount")]
        public decimal PriceAmount { get; set; }                        // قيمة الاشتراك المالي

        [JsonPropertyName("CurrencyCode")]
        public string CurrencyCode { get; set; } = "USD";               // رمز العملة (USD, SAR, YER)

        [JsonPropertyName("PriceStatus")]
        public string PriceStatus { get; set; } = "Active";             // حالة السعر (Active / Inactive)
    }

    /// <summary>
    /// نموذج إضافة سعر منفرد لباقة موجودة مسبقاً (يرث حقول السعر ويضيف رقم الباقة).
    /// </summary>
    public class PlanPriceCreateModel : PlanPriceItemCreateModel
    {
        [JsonPropertyName("PlanId")]
        public long PlanId { get; set; }                                // معرّف الباقة المرتبط بها السعر
    }

    /// <summary>
    /// نموذج تعديل سعر باقة موجود (الحقول الاختيارية التي يراد تحديثها فقط).
    /// </summary>
    public class PlanPriceUpdateModel
    {
        [JsonPropertyName("BillingCycle")]
        public string? BillingCycle { get; set; }                       // دورة الفوترة الجديدة

        [JsonPropertyName("PriceAmount")]
        public decimal? PriceAmount { get; set; }                       // المبلغ المالي الجديد

        [JsonPropertyName("CurrencyCode")]
        public string? CurrencyCode { get; set; }                       // رمز العملة الجديد

        [JsonPropertyName("PriceStatus")]
        public string? PriceStatus { get; set; }                        // حالة السعر الجديدة
    }

    /// <summary>
    /// نموذج استجابة بيانات السعر العائد من الخادم للعرض في الواجهة.
    /// </summary>
    public class PlanPriceResponseModel
    {
        [JsonPropertyName("PlanPriceId")]
        public long PlanPriceId { get; set; }                           // المعرّف الفريد للسعر

        [JsonPropertyName("PlanId")]
        public long PlanId { get; set; }                                // معرّف الباقة الأب

        [JsonPropertyName("BillingCycle")]
        public string BillingCycle { get; set; } = string.Empty;        // دورة الفوترة

        [JsonPropertyName("PriceAmount")]
        public decimal PriceAmount { get; set; }                        // المبلغ المالي

        [JsonPropertyName("CurrencyCode")]
        public string CurrencyCode { get; set; } = "USD";               // رمز العملة

        [JsonPropertyName("PriceStatus")]
        public string PriceStatus { get; set; } = "Active";             // حالة السعر

        [JsonPropertyName("PlanName")]
        public string? PlanName { get; set; }                           // اسم الباقة (يأتي عند جلب الأسعار منفصلة)
    }

    #endregion

    #region 2. موديلات الباقات الأساسية (Plans)

    /// <summary>
    /// نموذج إنشاء باقة جديدة مع قائمة أسعارها في طلب واحد.
    /// </summary>
    public class PlanCreateModel
    {
        [JsonPropertyName("PlanName")]
        public string PlanName { get; set; } = string.Empty;            // اسم الباقة (إجباري)

        [JsonPropertyName("PlanDescription")]
        public string? PlanDescription { get; set; }                    // وصف مميزات الباقة

        [JsonPropertyName("AllowedBranches")]
        public int AllowedBranches { get; set; } = 1;                   // الحد الأقصى للفروع المسموح بها

        [JsonPropertyName("PlanStatus")]
        public string PlanStatus { get; set; } = "Active";              // حالة الباقة عند الإنشاء

        [JsonPropertyName("prices")]
        public List<PlanPriceItemCreateModel> Prices { get; set; } = new(); // قائمة أسعار الباقة
    }

    /// <summary>
    /// نموذج تعديل البيانات الأساسية لباقة موجودة.
    /// </summary>
    public class PlanUpdateModel
    {
        [JsonPropertyName("PlanName")]
        public string? PlanName { get; set; }                           // اسم الباقة الجديد

        [JsonPropertyName("PlanDescription")]
        public string? PlanDescription { get; set; }                    // الوصف الجديد للباقة

        [JsonPropertyName("AllowedBranches")]
        public int? AllowedBranches { get; set; }                       // تعديل عدد الفروع المسموح بها

        [JsonPropertyName("PlanStatus")]
        public string? PlanStatus { get; set; }                         // تغيير حالة الباقة (Active / Inactive)
    }

    /// <summary>
    /// نموذج استجابة الباقة الكاملة متضمنةً قائمة أسعارها.
    /// </summary>
    public class PlanResponseModel
    {
        [JsonPropertyName("PlanId")]
        public long PlanId { get; set; }                                // المعرّف الفريد للباقة

        [JsonPropertyName("PlanName")]
        public string PlanName { get; set; } = string.Empty;            // اسم الباقة

        [JsonPropertyName("PlanDescription")]
        public string? PlanDescription { get; set; }                    // وصف الباقة

        [JsonPropertyName("AllowedBranches")]
        public int AllowedBranches { get; set; }                        // عدد الفروع المسموح بها

        [JsonPropertyName("PlanStatus")]
        public string PlanStatus { get; set; } = "Active";              // حالة الباقة الحالية

        [JsonPropertyName("PlanCreatedAt")]
        public DateTime PlanCreatedAt { get; set; }                     // تاريخ ووقت إنشاء الباقة

        [JsonPropertyName("prices")]
        public List<PlanPriceResponseModel> Prices { get; set; } = new(); // قائمة الأسعار المرتبطة بالباقة
    }

    #endregion

    #region 3. موديلات الاشتراكات وسجل التغييرات (Subscriptions & History)

    /// <summary>
    /// نموذج تفعيل اشتراك جديد لمنشأة طبية في باقة وسعر محددين.
    /// </summary>
    public class SubscriptionCreateModel
    {
        [JsonPropertyName("FacilityId")]
        public long FacilityId { get; set; }                            // معرّف المنشأة الطبية المشتركة

        [JsonPropertyName("PlanPriceId")]
        public long PlanPriceId { get; set; }                           // معرّف السعر المختار من الباقة

        [JsonPropertyName("SubscriptionStartDate")]
        public DateTime? SubscriptionStartDate { get; set; }            // تاريخ بداية الاشتراك (اختياري)

        [JsonPropertyName("SubscriptionEndDate")]
        public DateTime? SubscriptionEndDate { get; set; }              // تاريخ انتهاء الاشتراك (يُحسب تلقائياً إن تُرك فارغاً)

        [JsonPropertyName("Notes")]
        public string? Notes { get; set; }                              // ملاحظة تُسجّل في سجل التاريخ
    }

    /// <summary>
    /// نموذج تغيير حالة الاشتراك (إيقاف، إلغاء، تفعيل) مع توثيق السبب.
    /// </summary>
    public class SubscriptionStatusUpdateModel
    {
        [JsonPropertyName("NewStatus")]
        public string NewStatus { get; set; } = string.Empty;           // الحالة الجديدة (Active, Suspended, Cancelled)

        [JsonPropertyName("ChangeReason")]
        public string ChangeReason { get; set; } = string.Empty;        // سبب تغيير الحالة (إجباري للتدقيق)
    }

    /// <summary>
    /// نموذج تجديد اشتراك منشأة (مع إمكانية الترقية أو إضافة أيام يدوياً).
    /// </summary>
    public class SubscriptionRenewModel
    {
        [JsonPropertyName("PlanPriceId")]
        public long? PlanPriceId { get; set; }                          // سعر جديد في حال الترقية أثناء التجديد

        [JsonPropertyName("ExtraDays")]
        public int? ExtraDays { get; set; }                             // عدد أيام إضافية يدوياً (اختياري)

        [JsonPropertyName("ChangeReason")]
        public string ChangeReason { get; set; } = "تجديد الاشتراك";    // سبب التجديد في السجل التاريخي
    }

    /// <summary>
    /// نموذج عرض بيانات الاشتراك الكاملة في الجدول.
    /// </summary>
    public class SubscriptionResponseModel
    {
        [JsonPropertyName("SubscriptionId")]
        public long SubscriptionId { get; set; }                        // المعرّف الفريد للاشتراك

        [JsonPropertyName("FacilityId")]
        public long FacilityId { get; set; }                            // معرّف المنشأة

        [JsonPropertyName("FacilityName")]
        public string? FacilityName { get; set; }                       // اسم المنشأة (للعرض)

        [JsonPropertyName("PlanPriceId")]
        public long PlanPriceId { get; set; }                           // معرّف السعر المختار

        [JsonPropertyName("PlanName")]
        public string? PlanName { get; set; }                           // اسم الباقة (للعرض)

        [JsonPropertyName("BillingCycle")]
        public string? BillingCycle { get; set; }                       // دورة الفوترة

        [JsonPropertyName("PriceAmount")]
        public decimal? PriceAmount { get; set; }                       // قيمة الاشتراك

        [JsonPropertyName("CurrencyCode")]
        public string? CurrencyCode { get; set; }                       // رمز العملة

        [JsonPropertyName("SubscriptionStartDate")]
        public DateTime SubscriptionStartDate { get; set; }             // تاريخ بداية الاشتراك

        [JsonPropertyName("SubscriptionEndDate")]
        public DateTime SubscriptionEndDate { get; set; }               // تاريخ انتهاء الاشتراك

        [JsonPropertyName("SubscriptionStatus")]
        public string SubscriptionStatus { get; set; } = "Active";      // حالة الاشتراك الحالية

        [JsonPropertyName("SubscriptionCreatedAt")]
        public DateTime SubscriptionCreatedAt { get; set; }             // تاريخ إنشاء الاشتراك

        [JsonPropertyName("SubscriptionCancelledAt")]
        public DateTime? SubscriptionCancelledAt { get; set; }          // تاريخ الإلغاء (إن وُجد)
    }

    /// <summary>
    /// نموذج عرض سجل التغييرات التاريخي لاشتراك محدد (Audit Trail).
    /// </summary>
    public class SubscriptionHistoryResponseModel
    {
        [JsonPropertyName("HistoryId")]
        public long HistoryId { get; set; }                             // المعرّف الفريد لسجل الحركة

        [JsonPropertyName("SubscriptionId")]
        public long SubscriptionId { get; set; }                        // معرّف الاشتراك المرتبط بالحركة


        [JsonPropertyName("FacilityName")]
        public string? FacilityName { get; set; }

        [JsonPropertyName("SubHOldStatus")]
        public string? SubHOldStatus { get; set; }                      // الحالة السابقة قبل التعديل

        [JsonPropertyName("SubHNewStatus")]
        public string SubHNewStatus { get; set; } = string.Empty;       // الحالة الجديدة بعد التعديل

        [JsonPropertyName("ChangedBy")]
        public long? ChangedBy { get; set; }                            // معرّف المستخدم الذي أجرى التعديل

        [JsonPropertyName("ChangedByName")]
        public string? ChangedByName { get; set; }                      // اسم المستخدم الذي أجرى التعديل

        [JsonPropertyName("SubHChangeReason")]
        public string? SubHChangeReason { get; set; }                   // سبب التغيير

        [JsonPropertyName("SubHChangedAt")]
        public DateTime SubHChangedAt { get; set; }                     // تاريخ ووقت التعديل
    }

    #endregion
}