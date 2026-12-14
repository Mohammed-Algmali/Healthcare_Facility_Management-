using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MyClinicProject_VersionOne.Services
{
    /// <summary>
    /// خدمة الاتصال بنقاط نهاية وحدة الباقات والأسعار والاشتراكات في خادم FastAPI.
    /// </summary>
    public class SubscriptionService : BaseService
    {
        #region 1. خدمات الباقات والأسعار (Plans & PlanPrices)

        /// <summary>
        /// جلب جميع الباقات المسجلة مع قائمة أسعار كل باقة.
        /// </summary>
        public async Task<(bool Success, List<PlanResponseModel>? Data, string ErrorMessage)> GetAllPlansAsync()
        {
            return await SendGetRequestAsync<List<PlanResponseModel>>("subscriptions/plans");
        }

        /// <summary>
        /// إنشاء باقة جديدة مع أسعارها في طلب واحد.
        /// </summary>
        public async Task<(bool Success, PlanResponseModel? Data, string ErrorMessage)> CreatePlanAsync(PlanCreateModel model)
        {
            return await SendPostRequestAsync<PlanResponseModel, PlanCreateModel>("subscriptions/plans", model);
        }

        /// <summary>
        /// تعديل البيانات الأساسية لباقة موجودة.
        /// </summary>
        public async Task<(bool Success, PlanResponseModel? Data, string ErrorMessage)> UpdatePlanAsync(long planId, PlanUpdateModel model)
        {
            return await SendPutRequestAsync<PlanResponseModel, PlanUpdateModel>($"subscriptions/plans/{planId}", model);
        }

        /// <summary>
        /// جلب أسعار الباقات (مع إمكانية التصفية لباقة محددة).
        /// </summary>
        public async Task<(bool Success, List<PlanPriceResponseModel>? Data, string ErrorMessage)> GetPlanPricesAsync(long? planId = null)
        {
            var endpoint = planId.HasValue
                ? $"subscriptions/plan-prices?plan_id={planId.Value}"
                : "subscriptions/plan-prices";

            return await SendGetRequestAsync<List<PlanPriceResponseModel>>(endpoint);
        }

        /// <summary>
        /// إضافة سعر جديد لباقة موجودة مسبقاً.
        /// </summary>
        public async Task<(bool Success, PlanPriceResponseModel? Data, string ErrorMessage)> AddPlanPriceAsync(PlanPriceCreateModel model)
        {
            return await SendPostRequestAsync<PlanPriceResponseModel, PlanPriceCreateModel>("subscriptions/plan-prices", model);
        }

        /// <summary>
        /// تعديل سعر باقة موجود.
        /// </summary>
        public async Task<(bool Success, PlanPriceResponseModel? Data, string ErrorMessage)> UpdatePlanPriceAsync(long priceId, PlanPriceUpdateModel model)
        {
            return await SendPutRequestAsync<PlanPriceResponseModel, PlanPriceUpdateModel>($"subscriptions/plan-prices/{priceId}", model);
        }

        #endregion

        #region 2. خدمات اشتراكات المنشآت وسجل التغييرات (Subscriptions & History)

        /// <summary>
        /// جلب جميع اشتراكات المنشآت مع إمكانية التصفية حسب المنشأة أو الحالة.
        /// </summary>
        public async Task<(bool Success, List<SubscriptionResponseModel>? Data, string ErrorMessage)> GetAllSubscriptionsAsync(
            long? facilityId = null,
            string? status = null)
        {
            var queryParams = new List<string>();
            if (facilityId.HasValue) queryParams.Add($"facility_id={facilityId.Value}");
            if (!string.IsNullOrWhiteSpace(status)) queryParams.Add($"status={status}");

            var endpoint = queryParams.Count > 0
                ? $"subscriptions/?{string.Join("&", queryParams)}"
                : "subscriptions/";

            return await SendGetRequestAsync<List<SubscriptionResponseModel>>(endpoint);
        }

        /// <summary>
        /// تفعيل اشتراك جديد لمنشأة طبية.
        /// </summary>
        public async Task<(bool Success, SubscriptionResponseModel? Data, string ErrorMessage)> CreateSubscriptionAsync(SubscriptionCreateModel model)
        {
            return await SendPostRequestAsync<SubscriptionResponseModel, SubscriptionCreateModel>("subscriptions/", model);
        }

        /// <summary>
        /// تغيير حالة الاشتراك (نشط / موقوف / ملغي) مع توثيق السبب.
        /// </summary>
        public async Task<(bool Success, SubscriptionResponseModel? Data, string ErrorMessage)> UpdateSubscriptionStatusAsync(
            long subscriptionId,
            SubscriptionStatusUpdateModel model)
        {
            return await SendPutRequestAsync<SubscriptionResponseModel, SubscriptionStatusUpdateModel>(
                $"subscriptions/{subscriptionId}/status", model);
        }

        /// <summary>
        /// تجديد اشتراك منشأة وتمديد تاريخ الانتهاء.
        /// </summary>
        public async Task<(bool Success, SubscriptionResponseModel? Data, string ErrorMessage)> RenewSubscriptionAsync(
            long subscriptionId,
            SubscriptionRenewModel model)
        {
            return await SendPutRequestAsync<SubscriptionResponseModel, SubscriptionRenewModel>(
                $"subscriptions/{subscriptionId}/renew", model);
        }

        /// <summary>
        /// جلب السجل التاريخي للتغييرات التي تمت على اشتراك محدد.
        /// </summary>
        public async Task<(bool Success, List<SubscriptionHistoryResponseModel>? Data, string ErrorMessage)> GetSubscriptionHistoryAsync(long subscriptionId)
        {
            return await SendGetRequestAsync<List<SubscriptionHistoryResponseModel>>($"subscriptions/{subscriptionId}/history");
        }




        /// <summary>
        /// جلب جميع سجلات تغييرات حالات الاشتراكات في المنصة (التفعيل، التجديد، الإيقاف، الإلغاء)
        /// من نقطة النهاية GET /subscriptions/history/all.
        /// </summary>
        /// <returns>نتيجة الطلب، قائمة السجلات المرجعة، ورسالة الخطأ عند الفشل.</returns>
        public async Task<(bool Success, List<SubscriptionHistoryResponseModel>? Data, string ErrorMessage)> GetAllHistoryAsync()
        {
            // إرسال طلب GET موحد عبر BaseService لجلب كافة حركات سجل الاشتراكات
            return await SendGetRequestAsync<List<SubscriptionHistoryResponseModel>>("subscriptions/history/all");
        }

        #endregion
    }
}