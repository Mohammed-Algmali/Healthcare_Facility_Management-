using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.PatientAndAppointment.MedicalRecords.Surgery
{
    public class PatientSurgeryCreateViewModel : ViewModelBase
    {
        private readonly SurgeryService _surgeryService;

        public PatientSurgeryCreateModel NewSurgery { get; set; }

        public DateTime? SurgeryDate { get; set; }

        public ObservableCollection<SurgeryListModel> Surgeries { get; set; }

        public RelayCommand SaveCommand { get; }

        public PatientSurgeryCreateViewModel(long medicalFileId)
        {
            _surgeryService = new SurgeryService();

            NewSurgery = new PatientSurgeryCreateModel
            {
                MedicalFileId = medicalFileId
            };

            Surgeries = new ObservableCollection<SurgeryListModel>();

            SaveCommand = new RelayCommand(
                async _ => await SaveSurgeryAsync());

            _ = LoadSurgeriesAsync();
        }

        // جلب كتالوج العمليات الجراحية
        private async Task LoadSurgeriesAsync()
        {
            var (success, data, errorMessage) =
                await _surgeryService.GetSurgeriesAsync();

            if (success && data != null)
            {
                Surgeries.Clear();

                foreach (var surgery in data)
                {
                    Surgeries.Add(surgery);
                }
            }
            else
            {
                MessageBox.Show(errorMessage);
            }
        }

        // تسجيل عملية جراحية للمريض
        private async Task SaveSurgeryAsync()
        {
            NewSurgery.SurgeryDate =
                SurgeryDate?.ToString(
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture
                ) ?? string.Empty;

            var (success, data, errorMessage) =
                await _surgeryService.CreatePatientSurgeryAsync(NewSurgery);

            if (success)
            {
                MessageBox.Show("تم تسجيل العملية الجراحية بنجاح");
            }
            else
            {
                MessageBox.Show(errorMessage);
            }
        }
    }
}