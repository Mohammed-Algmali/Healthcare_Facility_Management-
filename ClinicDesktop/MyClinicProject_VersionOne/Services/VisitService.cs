
using System.Threading.Tasks;
using MyClinicProject_VersionOne.Model.HealthCareSystem.PatientAndAppointment.MedicalRecords.Visits;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace MyClinicProject_VersionOne.Services
{
    public class VisitService : BaseService
    {
        public Task<(bool Success, VisitCheckInResponseModel? Data, string ErrorMessage)>
            ConfirmCheckInAsync(long visitId)
        {
            return SendPostRequestAsync<VisitCheckInResponseModel, object>(
                $"/visits/{visitId}/check-in",
                new { }
            );
        }


        public Task<(bool Success, List<VisitListItemModel>? Data, string ErrorMessage)>
            GetVisitsByDateAsync(DateTime visitDate)
        {
            string date = visitDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            string endpoint = $"/visits/?visit_date={date}";

            return SendGetRequestAsync<List<VisitListItemModel>>(endpoint);
        }



        // عرض الزيارات المنتظرة للطبيب المسجّل دخوله حسب تاريخ الموعد
        public Task<(bool Success, List<VisitListItemModel>? Data, string ErrorMessage)>
            GetMyWaitingVisitsAsync(DateTime visitDate)
        {
            string date = visitDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            string endpoint = $"/visits/me/waiting?visit_date={date}";

            return SendGetRequestAsync<List<VisitListItemModel>>(endpoint);
        }


        public Task<(bool Success, VisitStartResponseModel? Data, string ErrorMessage)>
            StartVisitAsync(long visitId)
        {
            return SendPostRequestAsync<VisitStartResponseModel, object>(
                $"/visits/{visitId}/start",
                new { }
            );
        }

        // تجلب زيارات الطبيب المسجّل دخوله التي بدأ الكشف فيها ولم يُنهِها بعد،
        // حسب تاريخ الموعد الذي اختاره في الشاشة.
        public Task<(bool Success, List<VisitListItemModel>? Data, string ErrorMessage)>
            GetMyInProgressVisitsAsync(DateTime visitDate)
        {
            string date = visitDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            string endpoint = $"/visits/me/inprogress?visit_date={date}";

            return SendGetRequestAsync<List<VisitListItemModel>>(endpoint);
        }

        // عرض السجل الشامل لزيارات العيادة
        public Task<(bool Success, List<VisitListItemModel>? Data, string ErrorMessage)>
            GetAllClinicVisitsAsync()
        {
            string endpoint = "/visits/all";

            return SendGetRequestAsync<List<VisitListItemModel>>(endpoint);
        }

    }

}
