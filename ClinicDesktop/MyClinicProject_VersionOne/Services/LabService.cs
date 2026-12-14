using System.Collections.Generic;                                    // استيراد القوائم العامة List
using System.Threading.Tasks;
namespace MyClinicProject_VersionOne.Services
{
    /// </summary>
    public class LabService : BaseService                            // وراثة وظائف إرسال الطلبات ومعالجة الأخطاء من BaseService
    {
        /// <summary>
        /// جلب كتالوج الفحوصات المخبرية كاملاً مع مكوناته
        /// </summary>
        public async Task<(bool Success, List<LabTestModel>? Data, string ErrorMessage)> GetAllLabTestsAsync() // دالة جلب الأقسام والتحاليل
        {
            return await SendGetRequestAsync<List<LabTestModel>>("/lab/tests"); // إرسال طلب GET لمسار الكتالوج
        }

        /// <summary>
        /// إنشاء طلب تحاليل جديد مرتبط بزيارة طبية محددة
        /// </summary>
        public async Task<(bool Success, LabOrderModel? Data, string ErrorMessage)> CreateLabOrderAsync(LabOrderCreateRequest request) // دالة إنشاء طلب تحاليل
        {
            return await SendPostRequestAsync<LabOrderModel, LabOrderCreateRequest>("/lab/orders", request); // إرسال طلب POST بترتيب الاستجابة ثم الطلب
        }

        /// <summary>
        /// جلب قائمة طلبات المختبر الخاصة بالمنشأة الحالية
        /// </summary>
        public async Task<(bool Success, List<LabOrderModel>? Data, string ErrorMessage)> GetAllLabOrdersAsync(string? statusFilter = null) // دالة جلب الطلبات مع فلتر اختياري
        {
            string endpoint = string.IsNullOrWhiteSpace(statusFilter) // التحقق من وجود فلتر للحالة
                ? "/lab/orders"                                      // المسار الافتراضي لجلب كل الطلبات
                : $"/lab/orders?status={System.Uri.EscapeDataString(statusFilter)}";        // إضافة معامل التصفية حسب الحالة
            return await SendGetRequestAsync<List<LabOrderModel>>(endpoint); // إرسال طلب GET وجلب القائمة
        }

        /// <summary>
        /// تحديث حالة طلب المختبر (مثلاً إلى Sample Collected)
        /// </summary>
        public async Task<(bool Success, LabOrderModel? Data, string ErrorMessage)> UpdateLabOrderStatusAsync(int labOrderId, string newStatus) // دالة تحديث حالة الطلب
        {
            var payload = new LabOrderStatusUpdateRequest            // تجهيز كائن الحالة الجديدة
            {
                OrderStatus = newStatus                              // تعيين نص الحالة المطلوبة
            };
            return await SendPutRequestAsync<LabOrderModel, LabOrderStatusUpdateRequest>($"/lab/orders/{labOrderId}/status", payload); // إرسال طلب PUT للتحديث
        }

        /// <summary>
        /// اعتماد وإرسال نتائج التحاليل لطلب مختبر محدد
        /// </summary>
        public async Task<(bool Success, LabOrderModel? Data, string ErrorMessage)> SubmitLabOrderResultsAsync(int labOrderId, LabOrderResultsSubmitRequest request) // دالة إرسال النتائج
        {
            return await SendPostRequestAsync<LabOrderModel, LabOrderResultsSubmitRequest>($"/lab/orders/{labOrderId}/results", request); // إرسال طلب POST لحفظ النتائج
        }
    }
}
