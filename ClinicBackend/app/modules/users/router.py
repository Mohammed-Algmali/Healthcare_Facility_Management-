
from typing import Any, Dict, List, Optional

from fastapi import (
    APIRouter,
    Depends,
    status,
    Path,
    Body,
    Query,
)

from sqlalchemy.orm import Session

# ==============================================================================
# 1. استيرادات قاعدة البيانات والمصادقة والصلاحيات
# ==============================================================================

from app.core.database import get_db

from app.modules.auth.dependencies import (
    get_current_user,
    require_permission,
    require_update_access,
)

from app.modules.permissions.services import PermissionAccessResult

# ==============================================================================
# 2. استيراد الموديلات
# ==============================================================================

from app.modules.users.models import User

# ==============================================================================
# 3. استيراد المخططات
# ==============================================================================

from app.modules.users.schemas import (
    # مخططات الأدوار
    RoleCreate,
    RoleUpdate,
    RoleResponse,

    # مخططات المستخدمين
    UserResponse,
    ManagerCreate,
    ResetPasswordRequest,
    UserAdminUpdate,
    UserManagementResponse,

    # مخططات المرضى
    PatientListResponse,
    PatientCreate,
    PatientUpdateRequest,
    PatientDetailResponse,
)

# ==============================================================================
# 4. استيراد الخدمات
# ==============================================================================

from app.modules.users.services import (
    RoleService,
    UserService,
    PatientService,
)


# ==============================================================================
# 5. تهيئة موجهات المسارات (Routers)
# ==============================================================================

roles_router = APIRouter(
    prefix="/roles",
    tags=["إدارة الأدوار والصلاحيات (Roles)"],
)

user_router = APIRouter(
    prefix="/user",
    tags=["إدارة المستخدمين والصلاحيات (Users)"],
)

patient_router = APIRouter(
    prefix="/patients",
    tags=["Patients"],
)


# ==============================================================================
# 6. اعتمادات إنشاء الخدمات (Service Dependencies)
# ==============================================================================

def get_role_service(
    db: Session = Depends(get_db),
) -> RoleService:
    """
    إنشاء خدمة الأدوار المرتبطة بجلسة قاعدة البيانات الحالية.
    """
    return RoleService(db)


def get_user_service(
    db: Session = Depends(get_db),
) -> UserService:
    """
    إنشاء خدمة المستخدمين المرتبطة بجلسة قاعدة البيانات الحالية.
    """
    return UserService(db)


def get_patient_service(
    db: Session = Depends(get_db),
) -> PatientService:
    """
    إنشاء خدمة المرضى المرتبطة بجلسة قاعدة البيانات الحالية.
    """
    return PatientService(db)


# ==============================================================================
# 7. مسارات إدارة الأدوار (Roles)
# ==============================================================================


# ------------------------------------------------------------------------------
# 7.1 جلب الأدوار النشطة لاختيار دور الموظف عند الإضافة
# ------------------------------------------------------------------------------

@roles_router.get(
    "/active-for-employee",
    response_model=List[RoleResponse],
    status_code=status.HTTP_200_OK,
    summary="جلب الأدوار النشطة لاختيار دور الموظف",
)
def get_active_roles_for_employee(
    # التحقق من هوية المستخدم والمنشأة الحالية
    current_user: User = Depends(get_current_user),

    # يشترط امتلاك صلاحية إضافة موظف
    access: PermissionAccessResult = Depends(
        require_permission("employees.create")
    ),

    # حقن خدمة الأدوار
    service: RoleService = Depends(get_role_service),
):
    """
    جلب الأدوار النشطة التابعة للمنشأة الحالية فقط،
    لاستخدامها في قائمة اختيار الدور عند إضافة موظف.
    """

    return service.get_active_roles_by_facility(
        facility_id=current_user.FacilityId,
    )


# ------------------------------------------------------------------------------
# 7.2 إنشاء دور جديد داخل المنشأة الحالية
# ------------------------------------------------------------------------------

@roles_router.post(
    "/",
    response_model=RoleResponse,
    status_code=status.HTTP_201_CREATED,
    summary="إنشاء دور جديد",
)
def create_new_role(
    # استقبال بيانات الدور والتحقق منها عبر Pydantic
    payload: RoleCreate = Body(...),

    # حقن خدمة الأدوار
    service: RoleService = Depends(get_role_service),

    # التحقق من هوية المستخدم والمنشأة الحالية
    current_user: User = Depends(get_current_user),

    # فرض امتلاك صلاحية إنشاء الأدوار
    access: PermissionAccessResult = Depends(
        require_permission("roles.create")
    ),
):
    """
    إنشاء دور جديد داخل المنشأة الحالية.

    يتم:
    1. التحقق من صلاحية إنشاء الدور.
    2. تحديد المنشأة من المستخدم الحالي.
    3. تمرير نطاق البيانات إلى الخدمة.
    4. التحقق من عدم تكرار اسم الدور.
    5. تنفيذ الإنشاء داخل معاملة واحدة.
    """

    return service.create_new_role(
        data=payload,
        current_user_facility_id=current_user.FacilityId,
        data_scope=access.data_scope,
    )


# ------------------------------------------------------------------------------
# 7.3 جلب جميع أدوار المنشأة الحالية
# ------------------------------------------------------------------------------

@roles_router.get(
    "/",
    response_model=List[RoleResponse],
    status_code=status.HTTP_200_OK,
    summary="جلب جميع أدوار المنشأة الحالية",
)
def get_all_roles(
    # التحقق من هوية المستخدم والمنشأة الحالية
    current_user: User = Depends(get_current_user),

    # فرض صلاحية عرض قائمة الأدوار
    access: PermissionAccessResult = Depends(
        require_permission("roles.view_list")
    ),

    # حقن خدمة الأدوار
    service: RoleService = Depends(get_role_service),
):
    """
    جلب جميع أدوار المنشأة الحالية،
    سواء كانت نشطة أو متوقفة.

    لا يتم جلب أدوار المنشآت الأخرى.
    """

    return service.list_all_roles(
        facility_id=current_user.FacilityId,
    )


# ------------------------------------------------------------------------------
# 7.4 تعديل بيانات دور موجود
# ------------------------------------------------------------------------------

@roles_router.put(
    "/{role_id}",
    response_model=RoleResponse,
    status_code=status.HTTP_200_OK,
    summary="تعديل بيانات دور",
)
def update_role(
    # معرف الدور المطلوب تعديله
    role_id: int = Path(
        ...,
        ge=1,
        description="المعرف التعريفي للدور",
    ),

    # الحقول المطلوب تعديلها
    data: RoleUpdate = Body(...),

    # استخراج سياق صلاحية التعديل والحقول المسموحة
    update_access: dict = Depends(
        require_update_access("roles.update")
    ),

    # حقن خدمة الأدوار
    service: RoleService = Depends(get_role_service),
):
    """
    تعديل بيانات الدور وفق صلاحيات المستخدم.

    يتم التحقق من:
    1. امتلاك صلاحية roles.update.
    2. نطاق المنشأة.
    3. الحقول المسموح تعديلها من FIELD.
    4. الحقول التي تغيرت فعلياً.
    5. عدم تكرار اسم الدور.

    يتم تمرير سياق الصلاحيات كاملاً إلى الخدمة.
    """

    return service.update_role(
        role_id=role_id,
        data=data,
        update_access=update_access,
    )


# ------------------------------------------------------------------------------
# 7.5 جلب الصلاحيات المسندة إلى دور
# ------------------------------------------------------------------------------

@roles_router.get(
    "/{role_id}/permissions",
    response_model=List[Dict[str, Any]],
    status_code=status.HTTP_200_OK,
    summary="جلب الصلاحيات المسندة إلى دور",
)
def get_role_permissions(
    # معرف الدور المطلوب
    role_id: int = Path(
        ...,
        ge=1,
        description="المعرف التعريفي للدور",
    ),

    # التحقق من هوية المستخدم والمنشأة الحالية
    current_user: User = Depends(get_current_user),

    # فرض صلاحية عرض صلاحيات الدور
    access: PermissionAccessResult = Depends(
        require_permission("roles.view_permissions")
    ),

    # حقن خدمة الأدوار
    service: RoleService = Depends(get_role_service),
):
    """
    جلب الصلاحيات المسندة إلى دور داخل المنشأة الحالية.

    لا يكفي معرفة RoleId للوصول إلى إسنادات الدور،
    بل يجب أن يكون الدور تابعاً للمنشأة الحالية.
    """

    role_permissions = service.get_role_permissions(
        role_id=role_id,
        facility_id=current_user.FacilityId,
    )

    # تجهيز بيانات الاستجابة
    return [
        {
            "RolePermissionId": item.RolePermissionId,
            "RoleId": item.RoleId,
            "PermissionId": item.PermissionId,
            "DataScope": item.DataScope,
            "CreatedAt": item.CreatedAt,
            "CreatedBy": item.CreatedBy,
        }
        for item in role_permissions
    ]


# ------------------------------------------------------------------------------
# 7.6 إسناد الصلاحيات إلى دور أو استبدال إسناداته الحالية
# ------------------------------------------------------------------------------

@roles_router.put(
    "/{role_id}/permissions",
    response_model=List[Dict[str, Any]],
    status_code=status.HTTP_200_OK,
    summary="إسناد الصلاحيات إلى دور",
)
def assign_permissions_to_role(
    # معرف الدور المطلوب إسناد الصلاحيات إليه
    role_id: int = Path(
        ...,
        ge=1,
        description="المعرف التعريفي للدور",
    ),

    # استقبال قائمة الصلاحيات ونطاقاتها
    permissions: List[Dict[str, Any]] = Body(
        ...,
        embed=True,
        description="قائمة الصلاحيات المطلوب إسنادها للدور",
    ),

    # التحقق من هوية المستخدم والمنشأة الحالية
    current_user: User = Depends(get_current_user),

    # فرض صلاحية إسناد الصلاحيات
    access: PermissionAccessResult = Depends(
        require_permission("roles.assign_permissions")
    ),

    # حقن خدمة الأدوار
    service: RoleService = Depends(get_role_service),
):
    """
    إسناد الصلاحيات إلى دور داخل المنشأة الحالية.

    تقوم الخدمة بالتحقق من:
    1. ملكية الدور للمنشأة الحالية.
    2. وجود الصلاحيات في الكتالوج.
    3. نشاط الصلاحيات.
    4. عدم تكرار معرفات الصلاحيات.
    5. التسلسل الهرمي للصلاحيات.
    6. نطاق البيانات لكل صلاحية.
    7. مزامنة الإسنادات داخل معاملة واحدة.
    """

    role_permissions = service.assign_permissions_to_role(
        role_id=role_id,
        permissions=permissions,
        current_user_facility_id=current_user.FacilityId,
        created_by=current_user.UserId,
        data_scope=access.data_scope,
    )

    # تجهيز بيانات الاستجابة
    return [
        {
            "RolePermissionId": item.RolePermissionId,
            "RoleId": item.RoleId,
            "PermissionId": item.PermissionId,
            "DataScope": item.DataScope,
            "CreatedAt": item.CreatedAt,
            "CreatedBy": item.CreatedBy,
        }
        for item in role_permissions
    ]


# ==============================================================================
# 8. مسارات إدارة المستخدمين (Users)
# ==============================================================================


# ------------------------------------------------------------------------------
# 8.1 إنشاء مستخدم أو مدير منشأة جديد
# ------------------------------------------------------------------------------

@user_router.post(
    "/",
    response_model=UserResponse,
    status_code=status.HTTP_201_CREATED,
    summary="إنشاء مستخدم أو مدير منشأة جديد",
)
def create_new_user(
    # بيانات المستخدم
    data: ManagerCreate = Body(...),

    # حقن خدمة المستخدمين
    service: UserService = Depends(get_user_service),
):
    """
    استقبال طلب إضافة مستخدم جديد وتمريره إلى خدمة المستخدمين.
    """

    return service.create_new_user(data)


# ------------------------------------------------------------------------------
# 8.2 جلب المستخدمين مع عزل المنشآت
# ------------------------------------------------------------------------------

@user_router.get(
    "/",
    response_model=List[UserManagementResponse],
    status_code=status.HTTP_200_OK,
    summary="عرض المستخدمين مع عزل المنشآت",
)
def get_all_users_management(
    # التحقق من هوية المستخدم الحالي
    current_user: User = Depends(get_current_user),

    # حقن خدمة المستخدمين
    service: UserService = Depends(get_user_service),
):
    """
    جلب المستخدمين:
    مدير المنصة وفق منطق الخدمة،
    ومستخدمو المنشأة الحالية وفق عزل المنشآت.
    """

    return service.get_all_users_management(
        current_user
    )


# ------------------------------------------------------------------------------
# 8.3 تعديل بيانات مستخدم
# ------------------------------------------------------------------------------

@user_router.put(
    "/{user_id}",
    response_model=UserManagementResponse,
    status_code=status.HTTP_200_OK,
    summary="تعديل بيانات مستخدم",
)
def update_user_admin(
    # رقم المستخدم
    user_id: int = Path(
        ...,
        ge=1,
        description="رقم المستخدم",
    ),

    # بيانات التعديل
    data: UserAdminUpdate = Body(...),

    # التحقق من هوية المستخدم الحالي
    current_user: User = Depends(get_current_user),

    # حقن خدمة المستخدمين
    service: UserService = Depends(get_user_service),
):
    """
    تحديث بيانات مستخدم من شاشة إدارة المستخدمين.
    """

    return service.update_user_admin(
        user_id,
        data,
    )


# ------------------------------------------------------------------------------
# 8.4 إعادة تعيين كلمة مرور مستخدم
# ------------------------------------------------------------------------------

@user_router.put(
    "/{user_id}/reset-password",
    status_code=status.HTTP_200_OK,
    summary="إعادة تعيين كلمة مرور مستخدم",
)
def reset_password(
    # رقم المستخدم
    user_id: int = Path(
        ...,
        ge=1,
        description="رقم المستخدم",
    ),

    # كلمة المرور الجديدة وتأكيدها
    data: ResetPasswordRequest = Body(...),

    # التحقق من هوية المستخدم الحالي
    current_user: User = Depends(get_current_user),

    # حقن خدمة المستخدمين
    service: UserService = Depends(get_user_service),
):
    """
    إعادة تعيين كلمة مرور المستخدم من قِبل المدير.
    """

    return service.reset_user_password(
        user_id,
        data,
        current_user,
    )


# ==============================================================================
# 9. مسارات إدارة المرضى (Patients)
# ==============================================================================


# ------------------------------------------------------------------------------
# 9.1 إنشاء مريض جديد
# ------------------------------------------------------------------------------

@patient_router.post(
    "/",
    status_code=status.HTTP_201_CREATED,
    summary="إضافة مريض جديد وإنشاء ملف طبي",
)
def create_patient(
    # بيانات المريض
    data: PatientCreate = Body(...),

    # التحقق من هوية المستخدم الحالي
    current_user: User = Depends(get_current_user),

    # حقن خدمة المرضى
    service: PatientService = Depends(get_patient_service),
):
    """
    إضافة مريض جديد وإنشاء ملفه الطبي.
    """

    return service.create_patient(
        data,
        current_user,
    )


# ------------------------------------------------------------------------------
# 9.2 جلب قائمة المرضى
# ------------------------------------------------------------------------------

@patient_router.get(
    "/",
    response_model=List[PatientListResponse],
    status_code=status.HTTP_200_OK,
    summary="جلب قائمة المرضى",
)
def get_patients(
    # التحقق من هوية المستخدم الحالي
    current_user: User = Depends(get_current_user),

    # حقن خدمة المرضى
    service: PatientService = Depends(get_patient_service),
):
    """
    جلب المرضى وفق نطاق المنشأة الذي تطبقه خدمة المرضى.
    """

    return service.get_patients(
        current_user
    )


# ------------------------------------------------------------------------------
# 9.3 جلب بيانات مريض محدد
# ------------------------------------------------------------------------------

@patient_router.get(
    "/{user_id}",
    response_model=PatientDetailResponse,
    status_code=status.HTTP_200_OK,
    summary="جلب بيانات مريض محدد",
    description=(
        "يجلب بيانات المستخدم والملف الطبي المرتبط به "
        "لتعبئة نافذة تعديل المريض."
    ),
)
def get_patient_by_id(
    # رقم المستخدم المرتبط بالمريض
    user_id: int = Path(
        ...,
        ge=1,
        description="رقم المستخدم",
    ),

    # التحقق من هوية المستخدم الحالي
    current_user: User = Depends(get_current_user),

    # حقن خدمة المرضى
    service: PatientService = Depends(get_patient_service),
):
    """
    جلب بيانات المريض وتفاصيل ملفه الطبي.
    """

    return service.get_patient_by_id(
        user_id=user_id,
        current_user=current_user,
    )


# ------------------------------------------------------------------------------
# 9.4 تعديل بيانات مريض
# ------------------------------------------------------------------------------

@patient_router.put(
    "/{user_id}",
    response_model=PatientDetailResponse,
    status_code=status.HTTP_200_OK,
    summary="تعديل بيانات المريض",
    description=(
        "يحدث بيانات المستخدم والملف الطبي المرتبط به "
        "داخل معاملة واحدة."
    ),
)
def update_patient(
    # رقم المستخدم المرتبط بالمريض
    user_id: int = Path(
        ...,
        ge=1,
        description="رقم المستخدم",
    ),

    # بيانات التعديل
    data: PatientUpdateRequest = Body(...),

    # التحقق من هوية المستخدم الحالي
    current_user: User = Depends(get_current_user),

    # حقن خدمة المرضى
    service: PatientService = Depends(get_patient_service),
):
    """
    تعديل بيانات المريض والملف الطبي المرتبط به.
    """

    return service.update_patient(
        user_id=user_id,
        data=data,
        current_user=current_user,
    )
