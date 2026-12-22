using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using MyClinicProject_VersionOne.Command;
using MyClinicProject_VersionOne.Model.HealthCareSystem.HumanResources;
using MyClinicProject_VersionOne.Model.HealthCareSystem.PatientAndAppointment.Appointment;
using MyClinicProject_VersionOne.Services;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.PatientAndAppointment.Appointment
{
    public class CreateAppointmentViewModel : ViewModelBase
    {
        private readonly PatientService _patientService;
        private readonly EmployeeService _employeeService;
        private readonly AppointmentService _appointmentService;

        private PatientListModel? _selectedPatient;
        private EmployeeListModel? _selectedDoctor;
        private DateTime? _appointmentDate = DateTime.Today;
        private string? _visitType = "initial";
        private string _appointmentFee = string.Empty;
        private decimal? _feeAmount;
        private string _notes = string.Empty;
        private string _statusMessage = string.Empty;
        private bool _isLoading;
        private bool _isSuccess;

        public ObservableCollection<PatientListModel> PatientsList { get; } = new();
        public ObservableCollection<EmployeeListModel> Doctors { get; } = new();
        public IReadOnlyList<string> VisitTypes { get; } =
            new[] { "initial", "emergency", "follow up" };

        public RelayCommand SaveCommand { get; }
        public RelayCommand CancelCommand { get; }

        public CreateAppointmentViewModel()
        {
            _patientService = new PatientService();
            _employeeService = new EmployeeService();
            _appointmentService = new AppointmentService();

            SaveCommand = new RelayCommand(
                executeAsync: parameter => ExecuteSaveAppointmentAsync(parameter as Window),
                canExecute: _ => CanSaveAppointment());

            CancelCommand = new RelayCommand(
                execute: parameter => (parameter as Window)?.Close(),
                canExecute: _ => !IsLoading);

            _ = LoadBookingListsAsync();
        }

        public PatientListModel? SelectedPatient
        {
            get => _selectedPatient;
            set
            {
                _selectedPatient = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(SelectedPatientAge));
                ValidateProperty(nameof(SelectedPatient), value == null ? "اختر المريض." : null);
                SaveCommand.RaiseCanExecuteChanged();
            }
        }

        public string SelectedPatientAge
        {
            get
            {
                if (!DateTime.TryParse(SelectedPatient?.PatientBirthDate,
                        CultureInfo.InvariantCulture, DateTimeStyles.None, out var birthDate))
                    return "—";

                var today = DateTime.Today;
                if (birthDate.Date > today) return "—";
                int age = today.Year - birthDate.Year;
                if (birthDate.Date.AddYears(age) > today) age--;
                return age.ToString();
            }
        }

        public EmployeeListModel? SelectedDoctor
        {
            get => _selectedDoctor;
            set
            {
                _selectedDoctor = value;
                OnPropertyChanged();
                ValidateProperty(nameof(SelectedDoctor), value == null ? "اختر الطبيب." : null);
                SaveCommand.RaiseCanExecuteChanged();
            }
        }

        public DateTime? AppointmentDate
        {
            get => _appointmentDate;
            set
            {
                _appointmentDate = value?.Date;
                OnPropertyChanged();
                ValidateProperty(nameof(AppointmentDate), value == null ? "اختر تاريخ الموعد." : null);
                SaveCommand.RaiseCanExecuteChanged();
            }
        }

        public string? VisitType
        {
            get => _visitType;
            set
            {
                _visitType = value;
                OnPropertyChanged();
                SaveCommand.RaiseCanExecuteChanged();
            }
        }

        // الاحتفاظ بنص الحقل يتيح عرض خطأ عند إدخال مبلغ غير صالح.
        public string AppointmentFee
        {
            get => _appointmentFee;
            set
            {
                _appointmentFee = value?.Trim() ?? string.Empty;
                OnPropertyChanged();

                const NumberStyles style = NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign;
                bool parsed = decimal.TryParse(_appointmentFee, style, CultureInfo.CurrentCulture, out var amount)
                    || decimal.TryParse(_appointmentFee, style, CultureInfo.InvariantCulture, out amount);

                _feeAmount = parsed && amount >= 0 && amount <= 99999999.99m
                    && decimal.Round(amount, 2) == amount ? amount : null;
                ValidateProperty(nameof(AppointmentFee), _feeAmount.HasValue
                    ? null : "أدخل مبلغًا من 0 إلى 99999999.99 وبمنزلتين عشريتين كحد أقصى.");
                SaveCommand.RaiseCanExecuteChanged();
            }
        }

        public string Notes
        {
            get => _notes;
            set
            {
                _notes = value ?? string.Empty;
                OnPropertyChanged();
                ValidateProperty(nameof(Notes), _notes.Trim().Length > 255
                    ? "الحد الأقصى للملاحظات 255 حرفًا." : null);
                SaveCommand.RaiseCanExecuteChanged();
            }
        }

        public bool IsLoading
        {
            get => _isLoading;
            private set
            {
                _isLoading = value;
                OnPropertyChanged();
                SaveCommand.RaiseCanExecuteChanged();
                CancelCommand.RaiseCanExecuteChanged();
            }
        }

        public string StatusMessage
        {
            get => _statusMessage;
            private set { _statusMessage = value; OnPropertyChanged(); }
        }

        public bool IsSuccess
        {
            get => _isSuccess;
            private set { _isSuccess = value; OnPropertyChanged(); }
        }

        private async Task LoadBookingListsAsync()
        {
            IsLoading = true;
            try
            {
                var messages = new List<string>();
                var (patientsOk, patients, patientError) = await _patientService.GetPatientsAsync();
                if (patientsOk && patients != null)
                {
                    foreach (var patient in patients) PatientsList.Add(patient);
                    if (PatientsList.Count == 0) messages.Add("لا يوجد مرضى مسجلون في العيادة.");
                }
                else messages.Add("تعذر تحميل المرضى. " + patientError);

                var (employeesOk, employees, employeeError) = await _employeeService.GetEmployeesAsync();
                if (employeesOk && employees != null)
                {
                    foreach (var employee in employees)
                    {
                        /*if (string.Equals(employee.RoleName, "Doctor", StringComparison.OrdinalIgnoreCase))
                            Doctors.Add(employee);*/
                        if (employee.RoleName?.Trim() == "طبيب" ||
                            string.Equals(employee.RoleName?.Trim(), "Doctor", StringComparison.OrdinalIgnoreCase))
                        {
                            Doctors.Add(employee);
                        }
                    }
                    if (Doctors.Count == 0) messages.Add("لا يوجد أطباء في قائمة موظفي العيادة.");
                }
                else messages.Add("تعذر تحميل الأطباء. " + employeeError);

                StatusMessage = string.Join(Environment.NewLine, messages);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private bool CanSaveAppointment()
        {
            return !IsLoading && !IsSuccess && !HasErrors
                && SelectedPatient?.MedicalFileId > 0 && SelectedDoctor?.EmployeeId > 0
                && AppointmentDate.HasValue && _feeAmount.HasValue && VisitType != null;
        }

        private async Task ExecuteSaveAppointmentAsync(Window? window)
        {
            if (!CanSaveAppointment()) return;

            var request = new AppointmentCreateModel
            {
                MedicalFileId = SelectedPatient!.MedicalFileId,
                EmployeeId = SelectedDoctor!.EmployeeId,
                AppointmentDate = AppointmentDate!.Value.Date,
                AppointmentFee = _feeAmount!.Value,
                VisitType = VisitType!,
                Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim()
            };

            IsLoading = true;
            StatusMessage = string.Empty;
            try
            {
                var (success, data, error) = await _appointmentService.CreateAppointmentAsync(request);
                if (!success || data == null)
                {
                    StatusMessage = string.IsNullOrWhiteSpace(error) ? "تعذر تأكيد الحجز." : error;
                    MessageBox.Show(StatusMessage, "حجز الموعد", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                IsSuccess = true;
                StatusMessage = $"تم حجز الموعد رقم {data.AppointmentId} بنجاح.";
                MessageBox.Show(StatusMessage, "حجز الموعد", MessageBoxButton.OK, MessageBoxImage.Information);
                window?.Close();
            }
            finally
            {
                IsLoading = false;
            }
        }
    }
}
