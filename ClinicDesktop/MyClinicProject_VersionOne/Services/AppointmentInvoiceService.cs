
using System;
using System.IO;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Globalization;

using MyClinicProject_VersionOne.Model.HealthCareSystem.PatientAndAppointment.MedicalRecords.Visits;

namespace MyClinicProject_VersionOne.Services
{
    public class AppointmentInvoiceService
    {
        private readonly FacilityService _facilityService = new FacilityService();

        public async Task PrintInvoiceAsync(VisitListItemModel visit)
        {
            // التحقق من بيانات الزيارة
            if (visit == null || visit.VisitId <= 0)
                throw new InvalidOperationException(
                    "بيانات الزيارة غير صالحة.");

            // التحقق من وجود مبلغ الموعد
            if (!visit.AppointmentFee.HasValue)
                throw new InvalidOperationException(
                    "لم يتم تحديد مبلغ الكشف الطبي.");

            // مسار ملف تصميم الفاتورة
            string reportPath = Path.Combine(
                AppContext.BaseDirectory,
                "Reports",
                "AppointmentInvoice.frx"
            );

            if (!File.Exists(reportPath))
                throw new FileNotFoundException(
                    "ملف تصميم الفاتورة غير موجود.",
                    reportPath
                );

            // جلب بيانات المنشأة الحالية
            long facilityId = UserSession.FacilityId
                ?? throw new InvalidOperationException(
                    "لم يتم تحديد المنشأة الحالية.");

            var (success, facility, error) =
                await _facilityService.GetFacilityByIdAsync(
                    checked((int)facilityId));

            if (!success || facility == null)
                throw new InvalidOperationException(
                    string.IsNullOrWhiteSpace(error)
                        ? "تعذر جلب بيانات المنشأة."
                        : error);

            // التأكد من عدم تغير جلسة المستخدم
            if (!UserSession.IsAuthenticated ||
                UserSession.FacilityId != facilityId)
                throw new InvalidOperationException(
                    "تغيرت جلسة المستخدم.");

            // ترجمة نوع الزيارة
            string visitType =
                visit.VisitType?.Trim().ToLowerInvariant() switch
                {
                    "initial" => "كشف جديد",
                    "follow up" => "متابعة دورية",
                    "emergency" => "زيارة طارئة",
                    _ => visit.VisitType ?? "غير محدد"
                };

            // تحميل تصميم الفاتورة
            using var report = new FastReport.Report();

            report.Load(reportPath);

            // ربط بيانات المنشأة
            report.SetParameterValue(
                "FacilityName",
                facility.FacilityName);

            // ربط بيانات المريض
            report.SetParameterValue(
                "PatientName",
                visit.PatientName);

            report.SetParameterValue(
                "PatientId",
                visit.PatientId?.ToString() ?? "—");

            report.SetParameterValue(
                "RecordNumber",
                visit.RecordNumber);

            // ربط بيانات الطبيب
            report.SetParameterValue(
                "DoctorName",
                visit.DoctorName);

            // ربط بيانات الموعد
            report.SetParameterValue(
                "AppointmentId",
                visit.AppointmentId?.ToString() ?? "—");

            report.SetParameterValue(
                "AppointmentDate",
                visit.AppointmentDate.ToString("dd/MM/yyyy"));

            report.SetParameterValue(
                "VisitType",
                visitType);

            // ربط مبلغ الكشف الطبي
            report.SetParameterValue(
                "AppointmentFee",
                visit.AppointmentFee.Value.ToString(
                    "#,##0.##",
                    CultureInfo.InvariantCulture));

            // اسم موظف الاستقبال الحالي
            report.SetParameterValue(
                "ReceptionistName",
                UserSession.FullName);

            // تجهيز الفاتورة
            if (!report.Prepare())
                throw new InvalidOperationException(
                    "تعذر تجهيز الفاتورة.");

            // تصدير الفاتورة بنفس أسلوب الملف الطبي
            string htmlPath = Path.Combine(
                Path.GetTempPath(),
                $"AppointmentInvoice_{Guid.NewGuid():N}.html"
            );

            using var htmlExport =
                new FastReport.Export.Html.HTMLExport();

            report.Export(htmlExport, htmlPath);

            // فتح الفاتورة في المتصفح للطباعة
            Process.Start(
                new ProcessStartInfo
                {
                    FileName = htmlPath,
                    UseShellExecute = true
                }
            );
        }
    }
}
