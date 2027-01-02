
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

using MyClinicProject_VersionOne.Helpers;
using MyClinicProject_VersionOne.Model.PlatformAdmin.UserAndPermissions.RoleAndPermissios;
using MyClinicProject_VersionOne.Services;

namespace MyClinicProject_VersionOne.ViewModel.PlatformAdmin.UserAndPermissions.RoleAndPermissios
{
    public class CreateRoleViewModel : ViewModelBase
    {
        private readonly RoleService _roleService;

        // =====================================================================
        // 1. خصائص الربط مع قائمة الأدوار والنافذة
        // =====================================================================

        /// <summary>
        /// الدور المنشأ لإضافته إلى قائمة الأدوار بعد نجاح الحفظ.
        /// </summary>
        public RoleListModel? CreatedRole { get; private set; }

        /// <summary>
        /// دالة إغلاق النافذة وإرجاع نتيجة نجاح العملية.
        /// </summary>
        public Action? CloseWithSuccess { get; set; }

        // =====================================================================
        // 2. المتغيرات الخاصة ببيانات الدور
        // =====================================================================

        private string _roleName = string.Empty;
        private string _description = string.Empty;
        private string _levelText = "1";

        private bool _isLoading;
        private string _statusMessage = string.Empty;
        private bool _isSuccess;

        // =====================================================================
        // 3. المتغيرات الخاصة بكتالوج الصلاحيات
        // =====================================================================

        private bool _isPermissionsLoading;
        private string _permissionsStatusMessage = string.Empty;

        /// <summary>
        /// مجموعات الصلاحيات مرتبة حسب الوحدة.
        /// </summary>
        public ObservableCollection<PermissionModuleViewModel> PermissionModules
        {
            get;
        } = new ObservableCollection<PermissionModuleViewModel>();

        /// <summary>
        /// حالة تحميل كتالوج الصلاحيات.
        /// </summary>
        public bool IsPermissionsLoading
        {
            get => _isPermissionsLoading;
            set
            {
                _isPermissionsLoading = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// رسالة حالة تحميل الصلاحيات.
        /// </summary>
        public string PermissionsStatusMessage
        {
            get => _permissionsStatusMessage;
            set
            {
                _permissionsStatusMessage = value;
                OnPropertyChanged();
            }
        }

        // =====================================================================
        // 4. الخصائص العامة لبيانات الدور
        // =====================================================================

        /// <summary>
        /// اسم الدور الوظيفي.
        /// </summary>
        public string RoleName
        {
            get => _roleName;
            set
            {
                _roleName = value ?? string.Empty;
                OnPropertyChanged();

                ValidateProperty(
                    nameof(RoleName),
                    Validations.ValidateTextField(_roleName, "اسم الدور")
                );

                SaveRoleCommand?.RaiseCanExecuteChanged();
            }
        }

        /// <summary>
        /// وصف الدور والمسؤوليات الموكلة إليه.
        /// </summary>
        public string Description
        {
            get => _description;
            set
            {
                _description = value ?? string.Empty;
                OnPropertyChanged();

                ValidateProperty(
                    nameof(Description),
                    Validations.ValidateRoleDescription(_description, isRequired: false)
                );

                SaveRoleCommand?.RaiseCanExecuteChanged();
            }
        }

        /// <summary>
        /// مستوى الدور، ويستقبل كنص لتسهيل التحقق.
        /// </summary>
        public string LevelText
        {
            get => _levelText;
            set
            {
                _levelText = value ?? string.Empty;
                OnPropertyChanged();

                ValidateProperty(
                    nameof(LevelText),
                    Validations.ValidateRoleLevel(_levelText, min: 1, max: 10)
                );

                SaveRoleCommand?.RaiseCanExecuteChanged();
            }
        }

        // =====================================================================
        // 5. خصائص حالة الحفظ
        // =====================================================================

        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                _isLoading = value;
                OnPropertyChanged();

                SaveRoleCommand?.RaiseCanExecuteChanged();
            }
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set
            {
                _statusMessage = value;
                OnPropertyChanged();
            }
        }

        public bool IsSuccess
        {
            get => _isSuccess;
            set
            {
                _isSuccess = value;
                OnPropertyChanged();
            }
        }

        // =====================================================================
        // 6. أوامر الواجهة
        // =====================================================================

        public RelayCommand SaveRoleCommand { get; }
        public RelayCommand ResetFormCommand { get; }
        public RelayCommand CancelCommand { get; }

        // =====================================================================
        // 7. المشيد
        // =====================================================================

        public CreateRoleViewModel()
        {
            _roleService = new RoleService();

            // أمر حفظ الدور
            SaveRoleCommand = new RelayCommand(
                executeAsync: async (param) => await ExecuteSaveRoleAsync(),
                canExecute: (param) => CanSaveRole()
            );

            // أمر تفريغ الحقول
            ResetFormCommand = new RelayCommand(
                execute: (param) => ResetForm()
            );

            // أمر إلغاء العملية وإغلاق النافذة
            CancelCommand = new RelayCommand((param) =>
            {
                ResetForm();

                if (param is Window window)
                {
                    window.Close();
                }
            });

            // تحميل كتالوج الصلاحيات عند إنشاء ViewModel
            _ = LoadPermissionsCatalogAsync();
        }

        // =====================================================================
        // 8. تحميل كتالوج الصلاحيات
        // =====================================================================

        /// <summary>
        /// جلب الصلاحيات النشطة من FastAPI.
        /// </summary>
        public async Task LoadPermissionsCatalogAsync()
        {
            IsPermissionsLoading = true;
            PermissionsStatusMessage = string.Empty;

            try
            {
                var (success, data, error) =
                    await _roleService.GetPermissionsCatalogAsync();

                if (!success || data == null)
                {
                    PermissionsStatusMessage =
                        string.IsNullOrWhiteSpace(error)
                            ? "تعذر تحميل كتالوج الصلاحيات."
                            : error;

                    ToastNotificationWindow.ShowToast(
                        PermissionsStatusMessage,
                        true
                    );

                    return;
                }

                BuildPermissionsTree(data);

                PermissionsStatusMessage = data.Count == 0
                    ? "لا توجد صلاحيات متاحة حالياً."
                    : $"تم تحميل {data.Count} صلاحية بنجاح.";
            }
            catch (Exception ex)
            {
                PermissionsStatusMessage =
                    $"حدث خطأ أثناء تحميل الصلاحيات: {ex.Message}";

                ToastNotificationWindow.ShowToast(
                    PermissionsStatusMessage,
                    true
                );
            }
            finally
            {
                IsPermissionsLoading = false;
            }
        }

        // =====================================================================
        // 9. بناء شجرة الصلاحيات وتقسيم الحقول إلى عمودين
        // =====================================================================

        /// <summary>
        /// تجميع الصلاحيات حسب الوحدة،
        /// وربط PAGE مع ACTION و ACTION مع FIELD،
        /// وتقسيم حقول كل ACTION إلى عمودين.
        /// </summary>
        private void BuildPermissionsTree(
            List<PermissionCatalogItemModel> permissions)
        {
            PermissionModules.Clear();

            // تجميع الصلاحيات حسب الوحدة
            var moduleGroups = permissions
                .GroupBy(p => p.ModuleCode)
                .OrderBy(
                    g => g.Key,
                    StringComparer.OrdinalIgnoreCase
                );

            foreach (var group in moduleGroups)
            {
                var modulePermissions = group
                    .OrderBy(p => p.PermissionId)
                    .ToList();

                // إنشاء عقدة لكل صلاحية
                var nodes = modulePermissions.ToDictionary(
                    p => p.PermissionId,
                    p => new PermissionTreeNodeViewModel(p)
                );

                var rootPermissions =
                    new ObservableCollection<PermissionTreeNodeViewModel>();

                // بناء العلاقات بين الصلاحيات الأب والابن
                foreach (var permission in modulePermissions)
                {
                    var currentNode = nodes[permission.PermissionId];

                    if (permission.ParentPermissionId.HasValue &&
                        nodes.TryGetValue(
                            permission.ParentPermissionId.Value,
                            out var parentNode))
                    {
                        parentNode.Children.Add(currentNode);
                    }
                    else
                    {
                        rootPermissions.Add(currentNode);
                    }
                }

                // تقسيم حقول FIELD التابعة لكل ACTION
                foreach (var actionNode in nodes.Values
                    .Where(node => node.IsAction)
                    .OrderBy(node => node.PermissionId))
                {
                    actionNode.RightColumnFields.Clear();
                    actionNode.LeftColumnFields.Clear();

                    var fieldNodes = actionNode.Children
                        .Where(child => child.IsField)
                        .OrderBy(child => child.PermissionId)
                        .ToList();

                    // العمود الأيمن يأخذ النصف الأول
                    int rightColumnCount = (fieldNodes.Count + 1) / 2;

                    for (int i = 0; i < fieldNodes.Count; i++)
                    {
                        var fieldNode = fieldNodes[i];

                        if (i < rightColumnCount)
                        {
                            actionNode.RightColumnFields.Add(fieldNode);
                        }
                        else
                        {
                            actionNode.LeftColumnFields.Add(fieldNode);
                        }
                    }
                }

                // إضافة مجموعة الوحدة
                PermissionModules.Add(
                    new PermissionModuleViewModel(
                        group.Key,
                        GetModuleDisplayName(group.Key),
                        rootPermissions
                    )
                );
            }
        }

        // =====================================================================
        // 10. أسماء الوحدات
        // =====================================================================

        private static string GetModuleDisplayName(string moduleCode)
        {
            return moduleCode switch
            {
                "facilities" => "إدارة المنشأة والفروع",
                "human_resources" => "الموارد البشرية",
                "users" => "إدارة المستخدمين والأدوار",
                _ => moduleCode
            };
        }

        // =====================================================================
        // 11. استخراج الصلاحيات المحددة مع نطاق البيانات
        // =====================================================================

        /// <summary>
        /// جمع الصلاحيات المحددة وتجهيزها للإرسال إلى FastAPI.
        /// PAGE و FIELD ترسل بنطاق null.
        /// ACTION ترسل بالنطاق الذي اختاره المستخدم.
        /// </summary>
        public List<CreateRolePermissionModel> GetSelectedRolePermissions()
        {
            var selectedPermissions = new List<CreateRolePermissionModel>();

            foreach (var module in PermissionModules)
            {
                foreach (var permission in module.Permissions)
                {
                    CollectSelectedRolePermissions(
                        permission,
                        selectedPermissions
                    );
                }
            }

            return selectedPermissions
                .OrderBy(p => p.PermissionId)
                .ToList();
        }

        /// <summary>
        /// المرور على الصلاحية وأبنائها وجمع الصلاحيات المحددة.
        /// </summary>
        private static void CollectSelectedRolePermissions(
            PermissionTreeNodeViewModel node,
            List<CreateRolePermissionModel> selectedPermissions)
        {
            if (node.IsSelected)
            {
                selectedPermissions.Add(
                    new CreateRolePermissionModel
                    {
                        PermissionId = node.PermissionId,

                        // نطاق البيانات يخص ACTION فقط
                        DataScope = node.IsAction
                            ? node.DataScope
                            : null
                    }
                );
            }

            foreach (var child in node.Children)
            {
                CollectSelectedRolePermissions(
                    child,
                    selectedPermissions
                );
            }
        }

        // =====================================================================
        // 12. شرط تفعيل زر الحفظ
        // =====================================================================

        private bool CanSaveRole()
        {
            return !HasErrors &&
                   !IsLoading &&
                   !string.IsNullOrWhiteSpace(RoleName) &&
                   !string.IsNullOrWhiteSpace(LevelText);
        }

        // =====================================================================
        // 13. تنفيذ إنشاء الدور مع الصلاحيات
        // =====================================================================

        private async Task ExecuteSaveRoleAsync()
        {
            StatusMessage = string.Empty;
            IsLoading = true;

            try
            {
                // تجهيز بيانات الدور والصلاحيات المحددة
                var newRole = new CreateRoleModel
                {
                    RoleName = RoleName.Trim(),

                    RoleDescription =
                        string.IsNullOrWhiteSpace(Description)
                            ? null
                            : Description.Trim(),

                    RoleLevel =
                        int.TryParse(LevelText, out int level)
                            ? level
                            : 1,

                    // إضافة الصلاحيات ونطاقاتها إلى طلب الإنشاء
                    RolePermissions = GetSelectedRolePermissions()
                };

                // إرسال طلب إنشاء الدور مع صلاحياته
                var (success, data, error) =
                    await _roleService.CreateRoleAsync(newRole);

                if (success && data != null)
                {
                    CreatedRole = data;
                    IsSuccess = true;

                    StatusMessage =
                        $"تم إنشاء الدور ({data.RoleName}) بنجاح.";

                    ToastNotificationWindow.ShowToast(StatusMessage);

                    ResetForm();

                    // إغلاق النافذة وإرجاع نتيجة النجاح
                    CloseWithSuccess?.Invoke();
                }
                else
                {
                    IsSuccess = false;

                    StatusMessage = string.IsNullOrWhiteSpace(error)
                        ? "تعذر إنشاء الدور."
                        : error;

                    ToastNotificationWindow.ShowToast(
                        StatusMessage,
                        true
                    );
                }
            }
            catch (Exception ex)
            {
                IsSuccess = false;

                StatusMessage =
                    $"حدث خطأ أثناء إنشاء الدور: {ex.Message}";

                ToastNotificationWindow.ShowToast(
                    StatusMessage,
                    true
                );
            }
            finally
            {
                IsLoading = false;
            }
        }

        // =====================================================================
        // 14. تفريغ النموذج وإلغاء اختيارات الصلاحيات
        // =====================================================================

        public void ResetForm()
        {
            RoleName = string.Empty;
            Description = string.Empty;
            LevelText = "1";

            foreach (var module in PermissionModules)
            {
                foreach (var permission in module.Permissions)
                {
                    ClearPermissionSelection(permission);
                }
            }

            ClearErrors(nameof(RoleName));
            ClearErrors(nameof(Description));
            ClearErrors(nameof(LevelText));

            StatusMessage = string.Empty;
            IsSuccess = false;
        }

        /// <summary>
        /// إلغاء تحديد الصلاحية وأبنائها وإعادة النطاق الافتراضي.
        /// </summary>
        private static void ClearPermissionSelection(
            PermissionTreeNodeViewModel node)
        {
            node.IsSelected = false;

            if (node.IsAction)
            {
                node.DataScope = "ASSIGNED";
            }

            foreach (var child in node.Children)
            {
                ClearPermissionSelection(child);
            }
        }

        // =====================================================================
        // 15. نموذج مجموعة الصلاحيات حسب الوحدة
        // =====================================================================

        public class PermissionModuleViewModel
        {
            public string ModuleCode { get; }

            public string ModuleName { get; }

            public ObservableCollection<PermissionTreeNodeViewModel> Permissions
            {
                get;
            }

            // عدد PAGE و ACTION دون احتساب FIELD
            public int PermissionCount { get; }

            public string PermissionCountText =>
                $"{PermissionCount} صلاحيات";

            public PermissionModuleViewModel(
                string moduleCode,
                string moduleName,
                ObservableCollection<PermissionTreeNodeViewModel> permissions)
            {
                ModuleCode = moduleCode;
                ModuleName = moduleName;
                Permissions = permissions;

                PermissionCount = CountMainPermissions(Permissions);
            }

            private static int CountMainPermissions(
                IEnumerable<PermissionTreeNodeViewModel> nodes)
            {
                int count = 0;

                foreach (var node in nodes)
                {
                    if (node.IsPage || node.IsAction)
                    {
                        count++;
                    }

                    count += CountMainPermissions(node.Children);
                }

                return count;
            }
        }

        // =====================================================================
        // 16. نموذج عقدة الصلاحية
        // =====================================================================

        public class PermissionTreeNodeViewModel : INotifyPropertyChanged
        {
            public PermissionCatalogItemModel Permission { get; }

            public int PermissionId => Permission.PermissionId;

            public string PermissionCode => Permission.PermissionCode;

            public string PermissionName => Permission.PermissionName;

            public string PermissionType => Permission.PermissionType;

            // -------------------------------------------------------------
            // تحديد نوع الصلاحية
            // -------------------------------------------------------------

            public bool IsPage =>
                string.Equals(
                    PermissionType,
                    "PAGE",
                    StringComparison.OrdinalIgnoreCase
                );

            public bool IsAction =>
                string.Equals(
                    PermissionType,
                    "ACTION",
                    StringComparison.OrdinalIgnoreCase
                );

            public bool IsField =>
                string.Equals(
                    PermissionType,
                    "FIELD",
                    StringComparison.OrdinalIgnoreCase
                );

            public bool HasFieldChildren =>
                Children.Any(child => child.IsField);

            // -------------------------------------------------------------
            // الأبناء
            // -------------------------------------------------------------

            public ObservableCollection<PermissionTreeNodeViewModel> Children
            {
                get;
            } = new ObservableCollection<PermissionTreeNodeViewModel>();

            // -------------------------------------------------------------
            // الحقول في العمودين
            // -------------------------------------------------------------

            public ObservableCollection<PermissionTreeNodeViewModel> RightColumnFields
            {
                get;
            } = new ObservableCollection<PermissionTreeNodeViewModel>();

            public ObservableCollection<PermissionTreeNodeViewModel> LeftColumnFields
            {
                get;
            } = new ObservableCollection<PermissionTreeNodeViewModel>();

            // -------------------------------------------------------------
            // حالة تحديد الصلاحية
            // -------------------------------------------------------------

            private bool _isSelected;

            public bool IsSelected
            {
                get => _isSelected;
                set
                {
                    if (_isSelected == value)
                        return;

                    _isSelected = value;

                    OnPropertyChanged(nameof(IsSelected));
                    OnPropertyChanged(nameof(IsDataScopeVisible));
                    OnPropertyChanged(nameof(IsFieldsVisible));

                    // عند إلغاء ACTION يتم إلغاء جميع الحقول التابعة
                    if (!value && IsAction)
                    {
                        foreach (var child in Children)
                        {
                            ClearDescendantSelections(child);
                        }

                        // إعادة نطاق البيانات إلى القيمة الافتراضية
                        DataScope = "ASSIGNED";
                    }
                }
            }

            // -------------------------------------------------------------
            // إظهار نطاق البيانات
            // -------------------------------------------------------------

            public bool IsDataScopeVisible =>
                IsSelected && IsAction;

            // -------------------------------------------------------------
            // إظهار حقول التعديل
            // -------------------------------------------------------------

            public bool IsFieldsVisible =>
                IsSelected && IsAction && HasFieldChildren;

            // -------------------------------------------------------------
            // تنظيف الاختيارات التابعة
            // -------------------------------------------------------------

            private static void ClearDescendantSelections(
                PermissionTreeNodeViewModel node)
            {
                node.IsSelected = false;

                if (node.IsAction)
                {
                    node.DataScope = "ASSIGNED";
                }

                foreach (var child in node.Children)
                {
                    ClearDescendantSelections(child);
                }
            }

            // -------------------------------------------------------------
            // نطاق البيانات
            // -------------------------------------------------------------

            public ObservableCollection<string> DataScopeOptions { get; } =
                new ObservableCollection<string>
                {
                    "ASSIGNED",
                    "ALL"
                };

            private string _dataScope = "ASSIGNED";

            public string DataScope
            {
                get => _dataScope;
                set
                {
                    if (_dataScope == value)
                        return;

                    _dataScope = value;
                    OnPropertyChanged(nameof(DataScope));
                }
            }

            // -------------------------------------------------------------
            // المشيد
            // -------------------------------------------------------------

            public PermissionTreeNodeViewModel(
                PermissionCatalogItemModel permission)
            {
                Permission = permission;
            }

            // -------------------------------------------------------------
            // إشعارات تغيير الخصائص
            // -------------------------------------------------------------

            public event PropertyChangedEventHandler? PropertyChanged;

            protected void OnPropertyChanged(string propertyName)
            {
                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(propertyName)
                );
            }
        }
    }
}
