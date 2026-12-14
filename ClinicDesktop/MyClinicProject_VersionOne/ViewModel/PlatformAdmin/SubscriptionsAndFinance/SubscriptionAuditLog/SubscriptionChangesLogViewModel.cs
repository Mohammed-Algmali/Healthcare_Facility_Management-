using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
namespace MyClinicProject_VersionOne.ViewModel.PlatformAdmin.SubscriptionsAndFinance.SubscriptionAuditLog
{
    /// <summary>
    /// نموذج العرض (ViewModel) الخاص بشاشة سجل تغييرات حالات الاشتراكات (SubscriptionChangesLogView).
    /// يتولى جلب جميع حركات التفعيل والتجديد والإيقاف والإلغاء من الخادم، وتطبيق البحث السريع والفلترة في الذاكرة.
    /// </summary>
    public class SubscriptionChangesLogViewModel : ViewModelBase
    {
        #region الحقول والخدمات

        private readonly SubscriptionService _subscriptionService;                 // خدمة الاتصال بنقاط نهاية الاشتراكات
        private List<SubscriptionHistoryResponseModel> _allLogs = new();           // القائمة الكاملة المخفية للبحث والفلترة السريعة

        #endregion

        #region القوائم المرتبطة بالواجهة

        /// <summary>
        /// قائمة السجلات المفلترة المعروضة مباشرة في جدول الواجهة (DataGrid).
        /// </summary>
        public ObservableCollection<SubscriptionHistoryResponseModel> Logs { get; } = new();

        /// <summary>
        /// خيارات تصفية الحالة الجديدة في القائمة المنسدلة.
        /// </summary>
        public ObservableCollection<string> StatusFilters { get; } = new()
        {
            "الكل",
            "Active",
            "Suspended",
            "Cancelled",
            "Expired"
        };

        #endregion

        #region خصائص البحث والفلترة والإحصائيات

        private string _searchText = string.Empty;
        /// <summary>
        /// نص البحث السريع باسم المنشأة أو اسم المسؤول أو سبب التغيير (يعيد التصفية فور كل حرف).
        /// </summary>
        public string SearchText
        {
            get => _searchText;
            set
            {
                if (_searchText == value) return;
                _searchText = value;
                OnPropertyChanged();
                ApplyFilter();
            }
        }

        private string _selectedStatus = "الكل";
        /// <summary>
        /// الحالة المختارة للتصفية (يعيد التصفية تلقائياً عند تغييرها).
        /// </summary>
        public string SelectedStatus
        {
            get => _selectedStatus;
            set
            {
                if (_selectedStatus == value) return;
                _selectedStatus = value;
                OnPropertyChanged();
                ApplyFilter();
            }
        }

        private int _totalCount;
        /// <summary>
        /// إجمالي عدد الحركات الظاهرة حالياً في الجدول.
        /// </summary>
        public int TotalCount
        {
            get => _totalCount;
            private set { _totalCount = value; OnPropertyChanged(); }
        }

        private bool _isLoading;
        /// <summary>
        /// مؤشر حالة جلب البيانات من الخادم.
        /// </summary>
        public bool IsLoading
        {
            get => _isLoading;
            private set { _isLoading = value; OnPropertyChanged(); }
        }

        #endregion

        #region الأوامر (Commands)

        /// <summary>
        /// أمر إعادة تحميل سجلات التغييرات من الخادم.
        /// </summary>
        public RelayCommand RefreshCommand { get; }

        #endregion

        /// <summary>
        /// المُنشئ الأساسي: يهيئ الخدمة وأمر التحديث ويجلب السجلات تلقائياً عند فتح الشاشة.
        /// </summary>
        public SubscriptionChangesLogViewModel()
        {
            _subscriptionService = new SubscriptionService();
            RefreshCommand = new RelayCommand(async _ => await LoadLogsAsync(), _ => !IsLoading);

            // تحميل السجلات تلقائياً بمجرد تهيئة الشاشة
            _ = LoadLogsAsync();
        }

        /// <summary>
        /// جلب جميع سجلات تغييرات حالات الاشتراكات من خادم FastAPI.
        /// </summary>
        public async Task LoadLogsAsync()
        {
            IsLoading = true;
            try
            {
                var (success, data, error) = await _subscriptionService.GetAllHistoryAsync();
                if (success && data != null)
                {
                    _allLogs = data;
                    ApplyFilter();
                }
                else
                {
                    MessageBox.Show(error ?? "تعذر جلب سجل تغييرات الاشتراكات.", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// تصفية السجلات في الذاكرة حسب نص البحث (المنشأة / المسؤول / السبب) وحالة الاشتراك الجديدة.
        /// </summary>
        private void ApplyFilter()
        {
            Logs.Clear();
            var query = (SearchText ?? string.Empty).Trim();

            var filtered = _allLogs.Where(l =>
            {
                bool matchesSearch = string.IsNullOrWhiteSpace(query) ||
                    (!string.IsNullOrEmpty(l.FacilityName) && l.FacilityName.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(l.ChangedByName) && l.ChangedByName.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(l.SubHChangeReason) && l.SubHChangeReason.Contains(query, StringComparison.OrdinalIgnoreCase));

                bool matchesStatus = SelectedStatus == "الكل" ||
                    string.Equals(l.SubHNewStatus, SelectedStatus, StringComparison.OrdinalIgnoreCase);

                return matchesSearch && matchesStatus;
            });

            foreach (var item in filtered)
            {
                Logs.Add(item);
            }

            TotalCount = Logs.Count;
        }
    }
}