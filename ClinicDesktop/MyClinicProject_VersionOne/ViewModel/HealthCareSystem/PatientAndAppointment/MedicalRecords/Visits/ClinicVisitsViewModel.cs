using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using MyClinicProject_VersionOne.Command;
using MyClinicProject_VersionOne.Model.HealthCareSystem.PatientAndAppointment.MedicalRecords.Visits;
using MyClinicProject_VersionOne.Services;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.PatientAndAppointment.MedicalRecords.Visits
{
    public class ClinicVisitsViewModel : ViewModelBase
    {
        private readonly VisitService _visitService;

        private bool _isLoading;
        private string _statusMessage = string.Empty;

        // قائمة زيارات العيادة
        public ObservableCollection<VisitRow> VisitsList { get; }

        // أمر تحديث القائمة
        public RelayCommand RefreshCommand { get; }

        // البيانات المعروضة في كل صف
        public class VisitRow : ViewModelBase
        {
            public VisitListItemModel Visit { get; }

            public VisitRow(VisitListItemModel visit)
            {
                Visit = visit;
            }

            public long VisitId => Visit.VisitId;
            public long? PatientId => Visit.PatientId;
            public string PatientName => Visit.PatientName;
            public string RecordNumber => Visit.RecordNumber;
            public string DoctorName => Visit.DoctorName;
            public DateTime AppointmentDate => Visit.AppointmentDate;
            public decimal? AppointmentFee => Visit.AppointmentFee;

            public DateTime? VisitCheckinTime => Visit.VisitCheckinTime;
            public DateTime? VisitCheckoutTime => Visit.VisitCheckoutTime;

            public string VisitType => Visit.VisitType;

            public string StatusKey =>
                Visit.VisitStatus?.Trim().ToLowerInvariant()
                ?? string.Empty;

            // ترجمة حالة الزيارة
            public string VisitStatusText => StatusKey switch
            {
                "scheduled" => "لم يحضر بعد",
                "waiting" => "قيد الانتظار",
                "inprogress" => "قيد الكشف",
                "completed" => "مكتملة",
                "cancelled" => "ملغاة",
                _ => "غير محددة"
            };
        }

        // حالة تحميل البيانات
        public bool IsLoading
        {
            get => _isLoading;
            private set
            {
                _isLoading = value;
                OnPropertyChanged();
                RefreshCommand.RaiseCanExecuteChanged();
            }
        }

        // رسالة حالة العملية
        public string StatusMessage
        {
            get => _statusMessage;
            private set
            {
                _statusMessage = value;
                OnPropertyChanged();
            }
        }

        // Constructor
        public ClinicVisitsViewModel()
        {
            _visitService = new VisitService();

            VisitsList = new ObservableCollection<VisitRow>();

            RefreshCommand = new RelayCommand(
                executeAsync: _ => LoadVisitsAsync(),
                canExecute: _ => !IsLoading
            );

            // تحميل الزيارات عند فتح الواجهة
            _ = LoadVisitsAsync();
        }

        // تحميل سجل زيارات العيادة
        private async Task LoadVisitsAsync()
        {
            if (IsLoading)
                return;

            IsLoading = true;
            StatusMessage = string.Empty;

            try
            {
                var (success, visits, error) =
                    await _visitService.GetAllClinicVisitsAsync();

                if (!success || visits == null)
                {
                    StatusMessage = string.IsNullOrWhiteSpace(error)
                        ? "تعذر تحميل زيارات العيادة."
                        : error;

                    return;
                }

                VisitsList.Clear();

                foreach (var visit in visits)
                {
                    VisitsList.Add(new VisitRow(visit));
                }

                if (VisitsList.Count == 0)
                {
                    StatusMessage = "لا توجد زيارات مسجلة.";
                }
            }
            catch (Exception)
            {
                StatusMessage = "تعذر تحميل زيارات العيادة.";
            }
            finally
            {
                IsLoading = false;
            }
        }
    }
}