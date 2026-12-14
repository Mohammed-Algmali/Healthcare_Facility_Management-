using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.HumanResources.EmployeeShift
{
    public class EmployeeCreateViewModel: ViewModelBase
    {
        private readonly EmployeeService _employeeService = new EmployeeService();
        private readonly ShiftService _shiftService = new ShiftService();

        private List<EmployeeListModel> _allEmployees = new List<EmployeeListModel>();

        // قوائم نتائج البحث وقوالب الورديات
        public ObservableCollection<EmployeeListModel> FilteredEmployees { get; set; } = new ObservableCollection<EmployeeListModel>();
        public ObservableCollection<ShiftResponseModel> ShiftsList { get; set; } = new ObservableCollection<ShiftResponseModel>();

        public int SelectedEmployeeId { get; private set; }

        private bool _isEmployeeDropdownOpen;
        public bool IsEmployeeDropdownOpen
        {
            get => _isEmployeeDropdownOpen;
            set { _isEmployeeDropdownOpen = value; OnPropertyChanged(); }
        }

        private string _employeeSearchText = string.Empty;
        public string EmployeeSearchText
        {
            get => _employeeSearchText;
            set
            {
                if (_employeeSearchText == value) return;
                _employeeSearchText = value;
                OnPropertyChanged();
                FilterEmployees(value);
            }
        }

        private EmployeeListModel? _selectedEmployee;
        public EmployeeListModel? SelectedEmployee
        {
            get => _selectedEmployee;
            set
            {
                _selectedEmployee = value;
                OnPropertyChanged();

                if (value != null)
                {
                    SelectedEmployeeId = (int)value.EmployeeId;
                    _employeeSearchText = value.UserFullName;
                    OnPropertyChanged(nameof(EmployeeSearchText));
                    IsEmployeeDropdownOpen = false;
                }
            }
        }

        private int _selectedShiftId;
        public int SelectedShiftId
        {
            get => _selectedShiftId;
            set { _selectedShiftId = value; OnPropertyChanged(); }
        }

        private DateTime _effectiveFrom = DateTime.Today;
        public DateTime EffectiveFrom
        {
            get => _effectiveFrom;
            set { _effectiveFrom = value; OnPropertyChanged(); }
        }

        private DateTime? _effectiveTo = DateTime.Today.AddMonths(1);
        public DateTime? EffectiveTo
        {
            get => _effectiveTo;
            set { _effectiveTo = value; OnPropertyChanged(); }
        }

        private string? _notes;
        public string? Notes
        {
            get => _notes;
            set { _notes = value; OnPropertyChanged(); }
        }

        // أيام الأسبوع
        private bool _isSat; public bool IsSat { get => _isSat; set { _isSat = value; OnPropertyChanged(); } }
        private bool _isSun; public bool IsSun { get => _isSun; set { _isSun = value; OnPropertyChanged(); } }
        private bool _isMon; public bool IsMon { get => _isMon; set { _isMon = value; OnPropertyChanged(); } }
        private bool _isTue; public bool IsTue { get => _isTue; set { _isTue = value; OnPropertyChanged(); } }
        private bool _isWed; public bool IsWed { get => _isWed; set { _isWed = value; OnPropertyChanged(); } }
        private bool _isThu; public bool IsThu { get => _isThu; set { _isThu = value; OnPropertyChanged(); } }
        private bool _isFri; public bool IsFri { get => _isFri; set { _isFri = value; OnPropertyChanged(); } }

        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(); }
        }

        public RelayCommand AssignShiftCommand { get; }
        public RelayCommand ResetCommand { get; }

        public EmployeeCreateViewModel()
        {
            AssignShiftCommand = new RelayCommand(async _ => await ExecuteAssignShiftAsync());
            ResetCommand = new RelayCommand(_ => ExecuteReset());

            _ = LoadInitialDataAsync();
        }

        public async Task LoadInitialDataAsync()
        {
            IsLoading = true;

            var (empOk, empData, _) = await _employeeService.GetEmployeesAsync();
            if (empOk && empData != null)
            {
                _allEmployees = empData;
            }

            var (shiftOk, shiftData, _) = await _shiftService.GetAllShiftsAsync();
            if (shiftOk && shiftData != null)
            {
                ShiftsList.Clear();
                foreach (var s in shiftData) ShiftsList.Add(s);
            }

            IsLoading = false;
        }

        private void FilterEmployees(string query)
        {
            FilteredEmployees.Clear();
            if (string.IsNullOrWhiteSpace(query))
            {
                IsEmployeeDropdownOpen = false;
                return;
            }

            foreach (var emp in _allEmployees)
            {
                if ((emp.UserFullName?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (emp.Specialization?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (emp.UserPhone?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false))
                {
                    FilteredEmployees.Add(emp);
                }
            }

            IsEmployeeDropdownOpen = FilteredEmployees.Count > 0;
        }

        private async Task ExecuteAssignShiftAsync()
        {
            if (SelectedEmployeeId <= 0)
            {
                MessageBox.Show("يرجى البحث عن الموظف واختياره من القائمة أولاً.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (SelectedShiftId <= 0)
            {
                MessageBox.Show("يرجى اختيار المناوبة أولاً.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var selectedDays = new List<string>();
            if (IsSat) selectedDays.Add("Sat");
            if (IsSun) selectedDays.Add("Sun");
            if (IsMon) selectedDays.Add("Mon");
            if (IsTue) selectedDays.Add("Tue");
            if (IsWed) selectedDays.Add("Wed");
            if (IsThu) selectedDays.Add("Thu");
            if (IsFri) selectedDays.Add("Fri");

            if (selectedDays.Count == 0)
            {
                MessageBox.Show("يرجى تحديد يوم عمل واحد على الأقل.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            IsLoading = true;

            var request = new EmployeeShiftCreateModel
            {
                EmployeeId = SelectedEmployeeId,
                ShiftId = SelectedShiftId,
                WorkDays = selectedDays,
                EffectiveFrom = EffectiveFrom.ToString("yyyy-MM-dd"),
                EffectiveTo = EffectiveTo?.ToString("yyyy-MM-dd"),
                Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim()
            };

            var (success, data, error) = await _shiftService.AssignEmployeeShiftAsync(request);

            IsLoading = false;

            if (success && data != null)
            {
                MessageBox.Show("تم إسناد المناوبة للموظف بنجاح!", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);
                ExecuteReset();
            }
            else
            {
                MessageBox.Show($"فشل إسناد المناوبة:\n{error}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExecuteReset()
        {
            SelectedEmployeeId = 0;
            _selectedEmployee = null;
            OnPropertyChanged(nameof(SelectedEmployee));
            _employeeSearchText = string.Empty;
            OnPropertyChanged(nameof(EmployeeSearchText));
            IsEmployeeDropdownOpen = false;

            SelectedShiftId = 0;
            IsSat = IsSun = IsMon = IsTue = IsWed = IsThu = IsFri = false;
            EffectiveFrom = DateTime.Today;
            EffectiveTo = DateTime.Today.AddMonths(1);
            Notes = string.Empty;
        }
    }
}