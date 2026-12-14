using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MyClinicProject_VersionOne.Services
{
    public class SurgeryService:BaseService
    {
        // جلب جميع العمليات الجراحية المسجلة في قاعدة البيانات
        public async Task<(bool Success, List<SurgeryListModel>? Data, string ErrorMessage)> GetSurgeriesAsync()
        {
            return await SendGetRequestAsync<List<SurgeryListModel>>("/surgery/surgeries/");
        }



        public Task<(bool Success, PagedResponseModel<SurgeryCatalogModel>? Data, string ErrorMessage)> SearchSurgeriesAsync(
               string? search = null, string? department = null, bool? isActive = null, int page = 1, int pageSize = 20)
        {
            return SearchPagedAsync<SurgeryCatalogModel>("/surgery/search", new Dictionary<string, string?>
            {
                ["search"] = search,
                ["department"] = department,
                ["is_active"] = isActive?.ToString().ToLower()
            }, page, pageSize);
        }

        // تسجيل عملية جراحية خاصة بالمريض
        public async Task<(bool Success, PatientSurgeryCreateModel? Data, string ErrorMessage)>
            CreatePatientSurgeryAsync(PatientSurgeryCreateModel newSurgery)

        {
            return await SendPostRequestAsync<
                PatientSurgeryCreateModel,
                PatientSurgeryCreateModel>(
                    "/surgery/patient/",
                    newSurgery
                );
        }

        // عرض العمليات الجراحية الخاصة بالمريض
        public async Task<(bool Success,
            List<PatientSurgeryListModel>? Data,
            string ErrorMessage)> GetPatientSurgeriesAsync(long medicalFileId)
        {
            return await SendGetRequestAsync<List<PatientSurgeryListModel>>(
                $"/surgery/patient/{medicalFileId}"
            );
        }


        /* public async Task<(bool Success, object? Data, string ErrorMessage)> CreatePatientSurgeryAsync(
     CreatePatientSurgeryAsync request)
         {
             return await SendPostRequestAsync<object, CreatePatientSurgeryAsync>(
                 "/medical-records/patient-surgeries/",
                 request
             );
         }*/
    }
}

