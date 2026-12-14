
using System.Collections.Generic;

using System.Threading.Tasks;

namespace MyClinicProject_VersionOne.Services
{
    public class ChronicDiseaseListService : BaseService
    {
        // جلب الأمراض المزمنة المسجلة في قاعدة البيانات
        public async Task<(bool Success, List<ChronicDiseaseListModel>? Data, string ErrorMessage)> GetChronicDiseasesAsync()
        {
            return await SendGetRequestAsync<List<ChronicDiseaseListModel>>("/chronic-diseases/");
        }


        // إضافة مرض مزمن خاص بالمريض
        public async Task<(bool Success, PatientChronicDiseaseCreateModel? Data, string ErrorMessage)> CreatePatientChronicDiseaseAsync(PatientChronicDiseaseCreateModel newDisease)

        {
            return await SendPostRequestAsync<PatientChronicDiseaseCreateModel, PatientChronicDiseaseCreateModel>("/chronic-diseases/patient/", newDisease);
        }


        // عرض الأمراض المزمنة الخاصة بالمريض
        public async Task<(bool Success, List<PatientChronicDiseaseListModel>? Data, string ErrorMessage)> GetPatientChronicDiseasesAsync(long medicalFileId)
        {
            return await SendGetRequestAsync<List<PatientChronicDiseaseListModel>>(
                $"/chronic-diseases/patient/{medicalFileId}"
            );
        }

        // جلب حالات المرض المزمن لتعبئة القائمة المنسدلة
        public async Task<(bool Success, List<string>? Data, string ErrorMessage)>
            GetStatusOptionsAsync()
        {
            return await SendGetRequestAsync<List<string>>(
                "/chronic-diseases/status-options"
            );
        }
    }
}
