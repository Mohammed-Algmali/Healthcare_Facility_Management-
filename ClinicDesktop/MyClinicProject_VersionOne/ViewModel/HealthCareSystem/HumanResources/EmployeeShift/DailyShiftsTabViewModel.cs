using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MyClinicProject_VersionOne.ViewModel.HealthCareSystem.HumanResources.EmployeeShift
{
   
    public class DailyShiftsTabViewModel : ViewModelBase
    {
        private readonly ShiftService _shiftService = new ShiftService();
        private List<EmployeeShiftResponseModel> _allAssignments = new();

        // قائمة الجدول المرتبطة بـ DataGrid
        public ObservableCollection<EmployeeShiftResponseModel> AssignmentsList { get; } = new();

        // خيارات فلترة الحالة/الوردية
        public ObservableCollection<string> ShiftFilters { get; } = new() { "الكل" };

        private string _selectedShiftFilter = "الكل";
        public string SelectedShiftFilter
        {
            get => _selectedShiftFilter;
            set { _selectedShiftFilter = value; OnPropertyChanged(); ApplyFilter(); }
        }

        private string _searchText = string.Empty;
        public string SearchText
        {
            get => _searchText;
            set { _searchText = value; OnPropertyChanged(); ApplyFilter(); }
        }

        public RelayCommand OpenAssignShiftCommand { get; }
        public RelayCommand EditShiftCommand { get; }
        public RelayCommand CancelShiftCommand { get; }

        public DailyShiftsTabViewModel()
        {
            // فتح نافذة الإسناد وتحديث الجدول بعد إغلاقها
            OpenAssignShiftCommand = new RelayCommand(async _ =>
            {
                var win = new CreateEmployeeShiftView();
                win.ShowDialog();
                await LoadAssignmentsAsync();
            });

            // زر التعديل ينادي الدالة الجديدة بنفس النمط
            EditShiftCommand = new RelayCommand(async p => await ExecuteEditEmployeeShiftAsync(p));

            CancelShiftCommand = new RelayCommand(p =>
            {
                if (p is EmployeeShiftResponseModel row)
                {
                    // سنربط هنا إلغاء المناوبة
                }
            });

            _ = LoadAssignmentsAsync();
        }

        public async Task LoadAssignmentsAsync()
        {
            var (ok, data, _) = await _shiftService.GetFacilityAssignmentsAsync();
            if (!ok || data == null) return;

            _allAssignments = data;

            // تعبئة فلتر الورديات تلقائياً من البيانات
            ShiftFilters.Clear();
            ShiftFilters.Add("الكل");
            foreach (var name in data.Select(a => a.ShiftName).Where(n => !string.IsNullOrEmpty(n)).Distinct())
            {
                ShiftFilters.Add(name);
            }
            SelectedShiftFilter = "الكل";

            ApplyFilter();
        }

        private void ApplyFilter()
        {
            AssignmentsList.Clear();

            var filtered = _allAssignments.Where(a =>
                (string.IsNullOrWhiteSpace(SearchText) ||
                 (a.EmployeeName?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false)) &&
                (string.IsNullOrEmpty(SelectedShiftFilter) || SelectedShiftFilter == "الكل" ||
                 a.ShiftName == SelectedShiftFilter));

            foreach (var item in filtered)
            {
                AssignmentsList.Add(item);
            }
        }




        private async Task ExecuteEditEmployeeShiftAsync(object parameter)
        {
            // 1. التحقق من السجل الممرر (سواء كان الكائن بالكامل أو المعرف ID)
            EmployeeShiftResponseModel? shiftData = null;
            if (parameter is EmployeeShiftResponseModel row)
            {
                shiftData = row;
            }
            else if (parameter != null && int.TryParse(parameter.ToString(), out int shiftId))
            {
                // جلب السجل من القائمة المحملة مسبقاً في الجدول
                shiftData = _allAssignments.FirstOrDefault(s => s.EmployeeShiftId == shiftId);
            }
            // في حال عدم وجود بيانات، نوقف التنفيذ
            if (shiftData == null)
                return;
            // 2. تجهيز ViewModel التعديل وتمرير بيانات المناوبة لتعبئة الحقول
            var editViewModel = new EditEmployeeShiftViewModel(shiftData);
            // 3. إنشاء نافذة التعديل وربطها بـ DataContext وتوسيطها فوق النافذة الرئيسية (نفس نمط كودك بالضبط)
            var editWindow = new EditEmployeeShiftView
            {
                DataContext = editViewModel,
                Owner = System.Windows.Application.Current.MainWindow
            };
            // 4. فتح النافذة كـ Dialog؛ وإذا أُغلقت بعد حفظ ناجح (DialogResult == true)، نحدّث جدول المناوبات فوراً
            if (editWindow.ShowDialog() == true)
            {
                await LoadAssignmentsAsync();
            }

        }



      
    }
}

