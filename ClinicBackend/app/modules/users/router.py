from typing import List, Optional
from fastapi import APIRouter, Depends, status, Path, Body, Query
from sqlalchemy.orm import Session

from app.core.database import get_db
from app.modules.auth.dependencies import (
    get_current_user,
    require_permission,
)

from app.modules.permissions.services import PermissionAccessResult
from app.modules.users.models import User
from app.modules.users.schemas import (
    RoleCreate,
    RoleResponse,
    UserResponse,
    ManagerCreate,
    PatientListResponse,
    PatientCreate,
    PatientUpdateRequest,
    PatientDetailResponse,
    ResetPasswordRequest,
    UserAdminUpdate,
    UserManagementResponse,
)
from app.modules.users.services import RoleService, UserService, PatientService
from app.modules.permissions.services import PermissionAccessResult

# ==============================================================================
# 1. تهيئة موجهات المسارات (Routers)
# ==============================================================================
roles_router = APIRouter(
    prefix="/roles",
    tags=["إدارة الأدوار والصلاحيات (Roles)"]
)

user_router = APIRouter(
    prefix="/user",
    tags=["إدارة المستخدمين والصلاحيات (user)"]
)

patient_router = APIRouter(
    prefix="/patients",
    tags=["Patients"]
)




# ------------------------------------------------------------------------------
# 3. جلب الأدوار النشطة لاختيار دور الموظف عند الإضافة
# ------------------------------------------------------------------------------
@roles_router.get(
    "/active-for-employee",
    response_model=List[RoleResponse],
    status_code=status.HTTP_200_OK,
    summary="جلب الأدوار النشطة لاختيار دور الموظف",
)
def get_active_roles_for_employee(
    current_user: User = Depends(get_current_user),
    access: PermissionAccessResult = Depends(
        require_permission("employees.create")
    ),
    db: Session = Depends(get_db),
):
    """
    جلب الأدوار النشطة التابعة للمنشأة الحالية فقط،
    لاستخدامها في قائمة اختيار الدور عند إضافة موظف.
    """

    service = RoleService(db)

    return service.get_active_roles_by_facility(
        facility_id=current_user.FacilityId
    )
#\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\


























# ==============================================================================
# 2. مسارات الأدوار (Roles)
# ==============================================================================
@roles_router.post(
    "/",
    response_model=RoleResponse,
    status_code=status.HTTP_201_CREATED,
    summary="إنشاء دور جديد"
)
def create_new_role(
    data: RoleCreate,
    db: Session = Depends(get_db)
):
    """مسار استقبال طلب إضافة دور جديد من الواجهة وتمريره للـ Service"""
    service = RoleService(db)
    return service.create_new_role(data)




@roles_router.get(
    "/",
    response_model=List[RoleResponse],
    status_code=status.HTTP_200_OK,
    summary="عرض جميع الأدوار المتاحة في النظام",
)
def get_all_roles(db: Session = Depends(get_db)):
    """مسار إرجاع قائمة بجميع الأدوار لملء القوائم المنسدلة في شاشات الإدارة"""
    service = RoleService(db)
    return service.list_all_roles()














# ==============================================================================
# 3. مسارات المستخدمين (Users)
# ==============================================================================
@user_router.post(
    "/",
    response_model=UserResponse,
    status_code=status.HTTP_201_CREATED,
    summary="إنشاء مستخدم / مدير منشأة جديد"
)
def create_new_user(
    data: ManagerCreate,
    db: Session = Depends(get_db)
):
    """مسار استقبال طلب إضافة مستخدم جديد وتمريره للـ Service"""
    service = UserService(db)
    return service.create_new_user(data)


@user_router.get(
    "/",
    response_model=List[UserManagementResponse],
    status_code=status.HTTP_200_OK,
    summary="عرض المستخدمين مع عزل المنشآت"
)
def get_all_users_management(
    db: Session = Depends(get_db),
    current_user: User = Depends(get_current_user),
):
    """جلب المستخدمين: الكل لمدير المنصة، ومستخدمو المنشأة فقط لمدير المنشأة."""
    service = UserService(db)
    return service.get_all_users_management(current_user)




@user_router.put(
    "/{user_id}",
    response_model=UserManagementResponse,
    status_code=status.HTTP_200_OK,
    summary="تعديل بيانات مستخدم"
)
def update_user_admin(
    user_id: int = Path(..., ge=1, description="رقم المستخدم"),
    data: UserAdminUpdate = Body(...),
    db: Session = Depends(get_db),
    current_user: User = Depends(get_current_user),
):
    """
    تحديث بيانات مستخدم (الاسم، الهاتف، الصلاحية، المنشأة، الحالة) من شاشة إدارة المستخدمين.
    """
    service = UserService(db)                                 # تهيئة خدمة المستخدمين
    return service.update_user_admin(user_id, data)             # تنفيذ التحديث وإرجاع السجل المحدث



@user_router.put(
    "/{user_id}/reset-password",
    status_code=status.HTTP_200_OK,
    summary="إعادة تعيين كلمة مرور مستخدم"
)
def reset_password(
    user_id: int,
    data: ResetPasswordRequest,
    db: Session = Depends(get_db),
    current_user: User = Depends(get_current_user),
):
    """نقطة نهاية لإعادة تعيين كلمة مرور المستخدم من قِبل المدير."""
    service = UserService(db)
    return service.reset_user_password(user_id, data, current_user)


# ==============================================================================
# 4. مسارات المرضى (Patients)
# ==============================================================================
@patient_router.post(
    "/",
    status_code=status.HTTP_201_CREATED,
    summary="إضافة مريض جديد وإنشاء ملف طبي فارغ"
)
def create_patient(
    data: PatientCreate,
    db: Session = Depends(get_db),
    current_user: User = Depends(get_current_user)
):
    patient_service = PatientService(db)
    return patient_service.create_patient(data, current_user)


@patient_router.get("/", response_model=list[PatientListResponse])
def get_patients(
    db: Session = Depends(get_db),
    current_user: User = Depends(get_current_user)
):
    patient_service = PatientService(db)
    return patient_service.get_patients(current_user)


@patient_router.get(
    "/{user_id}",
    response_model=PatientDetailResponse,
    status_code=status.HTTP_200_OK,
    summary="جلب بيانات مريض محدد",
    description="يجلب بيانات المستخدم والملف الطبي المرتبط به لتعبئة نافذة تعديل المريض."
)
def get_patient_by_id(
    user_id: int = Path(..., ge=1, description="رقم المستخدم"),
    current_user: User = Depends(get_current_user),
    db: Session = Depends(get_db)
):
    service = PatientService(db)
    return service.get_patient_by_id(
        user_id=user_id,
        current_user=current_user
    )


@patient_router.put(
    "/{user_id}",
    response_model=PatientDetailResponse,
    status_code=status.HTTP_200_OK,
    summary="تعديل بيانات المريض",
    description="يحدث بيانات المستخدم والملف الطبي المرتبط به في معاملة واحدة."
)
def update_patient(
    user_id: int = Path(..., ge=1, description="رقم المستخدم"),
    data: PatientUpdateRequest = Body(...),
    current_user: User = Depends(get_current_user),
    db: Session = Depends(get_db)
):
    service = PatientService(db)
    return service.update_patient(
        user_id=user_id,
        data=data,
        current_user=current_user
    )