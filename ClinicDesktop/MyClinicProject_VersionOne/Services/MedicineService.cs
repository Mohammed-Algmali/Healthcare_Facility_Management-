using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MyClinicProject_VersionOne.Services
{
    public class MedicineService : BaseService
    {
        /// <summary>
        /// جلب جميع الأدوية المسجلة في الدليل الدوائي
        /// </summary>
        public async Task<(bool Success, List<MedicineResponseModel>? Data, string ErrorMessage)> GetAllMedicinesAsync()
        {
            return await SendGetRequestAsync<List<MedicineResponseModel>>("medicines/");
        }

        /// <summary>
        /// إضافة دواء جديد إلى الدليل الدوائي
        /// </summary>
        public async Task<(bool Success, MedicineResponseModel? Data, string ErrorMessage)> CreateMedicineAsync(
            MedicineCreateModel model)
        {
            return await SendPostRequestAsync<MedicineResponseModel, MedicineCreateModel>(
                "medicines/",
                model
            );
        }



        public async Task<(bool Success, MedicineResponseModel? Data, string ErrorMessage)> UpdateMedicineAsync(int medicineId,MedicineUpdateModel model)

        {
            return await SendPutRequestAsync<MedicineResponseModel, MedicineUpdateModel>($"medicines/{medicineId}", model);


        }
    }
}

    
    

