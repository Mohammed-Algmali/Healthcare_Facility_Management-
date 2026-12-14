using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace MyClinicProject_VersionOne.ViewModel.PlatformAdmin.SubscriptionsAndFinance.Subscription
{
    /// <summary>
    /// نموذج العرض (ViewModel) الخاص بشاشة إدارة اشتراكات المنشآت الطبية (SubscriptionListView).
    /// يتولى جلب الاشتراكات، البحث والفلترة، تحديث بطاقات الإحصائيات، وتفعيل/تجديد/تغيير حالة الاشتراكات.
    /// </summary>
    public class SubscriptionListViewModel : ViewModelBase
    {
        private readonly SubscriptionService _subscriptionService;      // خدمة الاتصال بـ FastAPI
        private List<SubscriptionResponseModel> _allSubscriptions = new(); // القائمة الكاملة المخفية للبحث السريع

        #region القوائم والإحصائيات

        /// <summary>قائمة الاشتراكات المفلترة المعروضة في الجدول.</summary>
        public ObservableCollection<SubscriptionResponseModel> Subscriptions { get; } = new();

        /// <summary>خيارات فلترة حالة الاشتراك في القائمة المنسدلة.</summary>
        public ObservableCollection<string> StatusFilters { get; } = new()
        {
            "الكل",
            "Active",
            "Suspended",
            "Cancelled",
            "Expired"
        };

        private int _totalCount;
        /// <summary>إجمالي عدد الاشتراكات.</summary>
        public int TotalCount
        {
            get => _totalCount;
            private set { _totalCount = value; OnPropertyChanged(); }
        }

        private int _activeCount;
        /// <summary>عدد الاشتراكات النشطة حالياً.</summary>
        public int ActiveCount
        {
            get => _activeCount;
            private set { _activeCount = value; OnPropertyChanged(); }
        }

        private int _suspendedCount;
        /// <summary>عدد الاشتراكات الموقوفة أو الملغاة.</summary>
        public int SuspendedCount
        {
            get => _suspendedCount;
            private set { _suspendedCount = value; OnPropertyChanged(); }
        }

        private int _expiredCount;
        /// <summary>عدد الاشتراكات المنتهية.</summary>
        public int ExpiredCount
        {
            get => _expiredCount;
            private set { _expiredCount = value; OnPropertyChanged(); }
        }

        #endregion

        #region خصائص البحث والتحميل

        private string _searchText = string.Empty;
        /// <summary>نص البحث السريع باسم المنشأة أو الباقة.</summary>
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
        /// <summary>فلتر الحالة المختار (يعيد تصفية الجدول تلقائياً).</summary>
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

        private bool _isLoading;
        /// <summary>مؤشر حالة التحميل من الخادم.</summary>
        public bool IsLoading
        {
            get => _isLoading;
            private set { _isLoading = value; OnPropertyChanged(); }
        }

        #endregion

        #region الأوامر (Commands)

        /// <summary>أمر تحديث البيانات من الخادم.</summary>
        public RelayCommand RefreshCommand { get; }

        /// <summary>أمر فتح نافذة تفعيل اشتراك جديد لمنشأة.</summary>
        public RelayCommand OpenCreateSubscriptionCommand { get; }

        /// <summary>أمر فتح نافذة تجديد أو ترقية اشتراك محدد.</summary>
        public RelayCommand RenewCommand { get; }

        /// <summary>أمر تغيير حالة الاشتراك (تفعيل / إيقاف مؤقت / إلغاء).</summary>
        public RelayCommand ChangeStatusCommand { get; }

        /// <summary>أمر عرض سجل التغييرات التاريخي لاشتراك محدد.</summary>
        public RelayCommand ViewHistoryCommand { get; }

        #endregion

        /// <summary>
        /// المُنشئ الأساسي لتهيئة الخدمة والأوامر وتحميل الاشتراكات تلقائياً.
        /// </summary>
        public SubscriptionListViewModel()
        {
            _subscriptionService = new SubscriptionService();

            RefreshCommand = new RelayCommand(async _ => await LoadSubscriptionsAsync(), _ => !IsLoading);
            OpenCreateSubscriptionCommand = new RelayCommand(_ => ExecuteOpenCreateSubscription());
            RenewCommand = new RelayCommand(param => ExecuteOpenRenew(param));
            ChangeStatusCommand = new RelayCommand(async param => await ExecuteToggleStatusAsync(param));
            ViewHistoryCommand = new RelayCommand(param => ExecuteViewHistory(param));

            _ = LoadSubscriptionsAsync();
        }

        /// <summary>
        /// جلب جميع اشتراكات المنشآت من خادم FastAPI.
        /// </summary>
        public async Task LoadSubscriptionsAsync()
        {
            IsLoading = true;
            try
            {
                var (success, data, error) = await _subscriptionService.GetAllSubscriptionsAsync();
                if (success && data != null)
                {
                    _allSubscriptions = data;
                    ApplyFilter();
                    UpdateStatistics();
                }
                else
                {
                    MessageBox.Show(error ?? "تعذر جلب قائمة الاشتراكات.", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// تصفية الاشتراكات في الذاكرة حسب نص البحث وفلتر الحالة.
        /// </summary>
        private void ApplyFilter()
        {
            Subscriptions.Clear();
            var query = (SearchText ?? string.Empty).Trim();

            var filtered = _allSubscriptions.Where(s =>
            {
                bool matchesSearch = string.IsNullOrWhiteSpace(query) ||
                    (!string.IsNullOrEmpty(s.FacilityName) && s.FacilityName.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(s.PlanName) && s.PlanName.Contains(query, StringComparison.OrdinalIgnoreCase));

                bool matchesStatus = SelectedStatus == "الكل" ||
                    string.Equals(s.SubscriptionStatus, SelectedStatus, StringComparison.OrdinalIgnoreCase);

                return matchesSearch && matchesStatus;
            });

            foreach (var sub in filtered)
            {
                Subscriptions.Add(sub);
            }
        }

        /// <summary>
        /// تحديث بطاقات الإحصائيات الأربع من القائمة الكاملة.
        /// </summary>
        private void UpdateStatistics()
        {
            TotalCount = _allSubscriptions.Count;
            ActiveCount = _allSubscriptions.Count(s => string.Equals(s.SubscriptionStatus, "Active", StringComparison.OrdinalIgnoreCase));
            SuspendedCount = _allSubscriptions.Count(s =>
                string.Equals(s.SubscriptionStatus, "Suspended", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(s.SubscriptionStatus, "Cancelled", StringComparison.OrdinalIgnoreCase));
            ExpiredCount = _allSubscriptions.Count(s => string.Equals(s.SubscriptionStatus, "Expired", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// تحديث صف اشتراك محدد محلياً في القائمة بعد التجديد أو تغيير الحالة.
        /// </summary>
        private void UpdateSubscriptionLocally(SubscriptionResponseModel updated)
        {
            int idx = _allSubscriptions.FindIndex(s => s.SubscriptionId == updated.SubscriptionId);
            if (idx >= 0) _allSubscriptions[idx] = updated;
            ApplyFilter();
            UpdateStatistics();
        }

        /// <summary>
        /// فتح نافذة تفعيل اشتراك جديد لمنشأة وإضافته محلياً عند النجاح.
        /// </summary>
        private void ExecuteOpenCreateSubscription()
        {
            // سنربط هنا CreateSubscriptionViewModel مع CreateSubscriptionView في الخطوة التالية
             var vm = new CreateSubscriptionViewModel(_subscriptionService);
             var win = new CreateSubscriptionView { Owner = Application.Current.MainWindow, DataContext = vm };
             if (win.ShowDialog() == true && vm.CreatedSubscription != null)
             {
                 _allSubscriptions.Insert(0, vm.CreatedSubscription);
                ApplyFilter();
                 UpdateStatistics();
             }
        }

        /// <summary>
        /// فتح نافذة تجديد أو ترقية الاشتراك المحدد.
        /// </summary>
        private void ExecuteOpenRenew(object? parameter)
        {
            if (parameter is not SubscriptionResponseModel selected) return;

            // سنربط هنا RenewSubscriptionViewModel مع RenewSubscriptionView في الخطوة التالية
            // var vm = new RenewSubscriptionViewModel(_subscriptionService, selected);
            // var win = new RenewSubscriptionView { Owner = Application.Current.MainWindow, DataContext = vm };
            // if (win.ShowDialog() == true && vm.UpdatedSubscription != null)
            // {
            //     UpdateSubscriptionLocally(vm.UpdatedSubscription);
            // }
        }

        /// <summary>
        /// تبديل سريع لحالة الاشتراك بين Active و Suspended مع التوثيق في السجل.
        /// </summary>
        private async Task ExecuteToggleStatusAsync(object? parameter)
        {
            if (parameter is not SubscriptionResponseModel selected) return;

            string nextStatus = selected.SubscriptionStatus == "Active" ? "Suspended" : "Active";
            string actionArabic = nextStatus == "Suspended" ? "إيقاف" : "تفعيل";

            var confirm = MessageBox.Show(
                $"هل تريد {actionArabic} اشتراك منشأة \"{selected.FacilityName}\"؟",
                "تأكيد تغيير الحالة",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes) return;

            var model = new SubscriptionStatusUpdateModel
            {
                NewStatus = nextStatus,
                ChangeReason = $"{actionArabic} الاشتراك من لوحة التحكم"
            };

            var (success, updated, error) = await _subscriptionService.UpdateSubscriptionStatusAsync(selected.SubscriptionId, model);
            if (success && updated != null)
            {
                UpdateSubscriptionLocally(updated);
                MessageBox.Show($"تم {actionArabic} الاشتراك بنجاح.", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show(error ?? "تعذر تغيير حالة الاشتراك.", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// فتح نافذة سجل تغييرات الاشتراك (SubscriptionChangesLogView).
        /// </summary>
        private void ExecuteViewHistory(object? parameter)
        {
            if (parameter is not SubscriptionResponseModel selected) return;
            MessageBox.Show($"عرض سجل تغييرات الاشتراك رقم #{selected.SubscriptionId} لمنشأة {selected.FacilityName}.", "سجل التغييرات", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
