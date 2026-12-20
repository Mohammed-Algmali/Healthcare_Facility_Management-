# ==============================================================================
# استيرادات موجّه الموارد البشرية (app/modules/human_resources/router.py)
# ==============================================================================
from typing import List                                              # استيراد List لقوائم الاستجابة في المسارات
from fastapi import APIRouter, Depends, status, Path, Body           # استيراد أدوات FastAPI والمعاملات
from sqlalchemy.orm import Session                                   # استيراد جلسة قاعدة البيانات

from app.core.database import get_db                                 # دالة توفير جلسة قاعدة البيانات
from app.modules.auth.dependencies import (                          # اعتمادات التحقق من الهوية والصلاحيات
    get_current_user,
    require_permission, require_update_access,

)
from app.modules.permissions.services import PermissionAccessResult    # كائن نتيجة فحص الصلاحية ونطاق البيانات
from app.modules.users.models import User                            # موديل المستخدم الحالي
from app.modules.human_resources.models import Employee              # موديل الموظف

# استيراد جميع مخططات الموظفين والورديات والمناوبات الموجودة في الملف
from app.modules.human_resources.schemas import (
    EmployeeRegisterRequest,
    EmployeeRegisterResponse,
    EmployeeDetailResponse,
    EmployeeUpdateRequest,
    EmployeeListItemResponse,
    ShiftCreate,
    ShiftUpdateRequest,
    ShiftResponse,
    ShiftListItemResponse,
    EmployeeShiftCreate,
    EmployeeShiftUpdate,
    EmployeeShiftResponse,
)

# استيراد خدمات الموظفين والورديات والمناوبات
from app.modules.human_resources.services import (
    EmployeeService,
    ShiftService,
    EmployeeShiftService,
)

# إنشاء موجّه (Router) خاص بالموظفين مع البادئة الموحدة ووسم التوثيق في Swagger
employees_router = APIRouter(
    prefix="/employees",
    tags=["الموارد البشرية والموظفون (Employees)"],
)


def get_employee_service(db: Session = Depends(get_db)) -> EmployeeService:
    """دالة اعتماد (Dependency) لإنشاء نسخة من خدمة الموظفين مرتبطة بجلسة الطلب الحالية."""
    return EmployeeService(db)


# ==============================================================================
# 1. مسار تسجيل موظف أو طبيب جديد (محمي بصلاحية employees.create)
# ==============================================================================
@employees_router.post(
    "/",
    response_model=EmployeeRegisterResponse,
    status_code=status.HTTP_201_CREATED,
    summary="تسجيل موظف أو طبيب جديد",
)
def register_new_employee(
    # استقبال بيانات الحساب والبيانات المهنية للموظف والتحقق من صيغتها عبر Pydantic
    payload: EmployeeRegisterRequest,
    # حقن خدمة الموظفين المتصلة بقاعدة البيانات
    service: EmployeeService = Depends(get_employee_service),
    # التحقق من صحة التوكن واستخراج بيانات المستخدم الحالي ومنشأته
    current_user: User = Depends(get_current_user),
    # فرض امتلاك صلاحية (employees.create) ورفع 403 عند المنع، مع جلب نطاق البيانات المعتمد
    access: PermissionAccessResult = Depends(require_permission("employees.create")),
):
    """
    تسجيل موظف جديد وربطه بالمنشأة والدور الوظيفي
    وفق نطاق صلاحية المستخدم الحالي (ALL لمنشأة المنصة، أو ASSIGNED للمنشأة الطبية).
    """
    # استدعاء الخدمة لتنفيذ فحوصات التكرار والوجود والحفظ داخل معاملة ذرية واحدة
    return service.register_employee(
        data=payload,
        current_user_facility_id=current_user.FacilityId,
        data_scope=access.data_scope,
    )


# ==============================================================================
# جلب قائمة الموظفين
# ==============================================================================
@employees_router.get(
    "/",
    response_model=List[EmployeeListItemResponse],
)
def get_all_employees(
    current_user: User = Depends(get_current_user),
    access: PermissionAccessResult = Depends(
        require_permission("employees.view_list")
    ),
    service: EmployeeService = Depends(get_employee_service),
):
    """
    جلب قائمة الموظفين التابعين للمنشأة الحالية للمستخدم.
    يتم التحقق من صلاحية عرض القائمة قبل تنفيذ الخدمة.
    """

    # جلب قائمة الموظفين باستخدام رقم المنشأة من المستخدم الحالي
    return service.get_all_employees(
        current_user_facility_id=current_user.FacilityId,
    )



# ==============================================================================
# جلب تفاصيل موظف محدد
# ==============================================================================
@employees_router.get(
    "/{employee_id}",
    response_model=EmployeeDetailResponse,
    status_code=status.HTTP_200_OK,
    summary="جلب تفاصيل موظف"
)
def get_employee_by_id(
    employee_id: int = Path(
        ...,
        ge=1,
        description="الرقم التعريفي للموظف",
    ),
    current_user: User = Depends(get_current_user),
    access: PermissionAccessResult = Depends(
        require_permission("employees.view_details")
    ),
    service: EmployeeService = Depends(get_employee_service),
):
    """
    جلب تفاصيل الموظف بعد التحقق من صلاحية العرض،
    وحصر البيانات في المنشأة الحالية للمستخدم.
    """

    # جلب تفاصيل الموظف من المنشأة الحالية فقط
    return service.get_employee_by_id(
        employee_id=employee_id,
        current_user_facility_id=current_user.FacilityId,
    )



# ==============================================================================
# تعديل بيانات الموظف وحسابه
# ==============================================================================
@employees_router.put(
    "/{employee_id}",
    response_model=EmployeeDetailResponse,
    status_code=status.HTTP_200_OK,
    summary="تعديل بيانات الموظف",
)
def update_employee(
    employee_id: int = Path(
        ...,
        ge=1,
        description="الرقم التعريفي للموظف",
    ),
    data: EmployeeUpdateRequest = Body(...),
    update_access: dict = Depends(
        require_update_access("employees.update")
    ),
    service: EmployeeService = Depends(get_employee_service),
):
    """
    تعديل بيانات حساب الموظف وبياناته المهنية.

    يتم التحقق من صلاحية التعديل ونطاق البيانات والحقول المسموح بها
    قبل تنفيذ التغييرات داخل خدمة الموظفين.
    """

    # تمرير بيانات الموظف وسياق الصلاحيات إلى الخدمة
    return service.update_employee(
        employee_id=employee_id,
        data=data,
        update_access=update_access,
    )


















# ==============================================================================
# 2. موجّه إدارة الورديات (Shifts Router)
# ==============================================================================

shift_router = APIRouter(
    prefix="/shifts",
    tags=["إدارة فترات الدوام والورديات (Shifts)"],
)


# ------------------------------------------------------------------------------
# اعتماد إنشاء خدمة الورديات
# ------------------------------------------------------------------------------

def get_shift_service(
    db: Session = Depends(get_db),
) -> ShiftService:
    # إنشاء خدمة الورديات المرتبطة بجلسة قاعدة البيانات الحالية
    return ShiftService(db)


# ==============================================================================
# 1. إنشاء وردية جديدة (Create Shift)
# ==============================================================================

@shift_router.post(
    "/",
    response_model=ShiftResponse,
    status_code=status.HTTP_201_CREATED,
    summary="إنشاء وردية جديدة",
)
def create_new_shift(
    # بيانات الوردية المطلوب إنشاؤها
    payload: ShiftCreate = Body(...),

    # التحقق من هوية المستخدم والمنشأة الحالية
    current_user: User = Depends(get_current_user),

    # فرض امتلاك صلاحية إنشاء وردية
    access: PermissionAccessResult = Depends(
        require_permission("shifts.create")
    ),

    # خدمة الورديات
    service: ShiftService = Depends(get_shift_service),
):
    """
    إنشاء وردية جديدة داخل المنشأة المسموح بها.

    يتم تمرير نطاق الصلاحية إلى الخدمة لتحديد
    المنشأة المستهدفة والتحقق من صلاحية الوصول إليها.
    """

    return service.create_shift(
        data=payload,
        current_user_facility_id=current_user.FacilityId,
        data_scope=access.data_scope,
    )


# ==============================================================================
# 2. جلب قائمة الورديات (Get All Shifts)
# ==============================================================================

@shift_router.get(
    "/",
    response_model=List[ShiftListItemResponse],
    status_code=status.HTTP_200_OK,
    summary="جلب قائمة ورديات المنشأة",
)
def get_all_shifts(
    # التحقق من هوية المستخدم
    current_user: User = Depends(get_current_user),

    # فرض صلاحية عرض قائمة الورديات
    access: PermissionAccessResult = Depends(
        require_permission("shifts.view_list")
    ),

    # خدمة الورديات
    service: ShiftService = Depends(get_shift_service),
):
    """
    جلب الورديات التابعة لمنشأة المستخدم الحالية.

    يتم حصر النتائج داخل المنشأة في طبقة الخدمة والمستودع.
    """

    return service.get_all_shifts(
        facility_id=current_user.FacilityId,
    )


# ==============================================================================
# 3. جلب تفاصيل وردية محددة (Get Shift Details)
# ==============================================================================

@shift_router.get(
    "/{shift_id}",
    response_model=ShiftResponse,
    status_code=status.HTTP_200_OK,
    summary="جلب تفاصيل وردية محددة",
)
def get_shift_by_id(
    # رقم الوردية المطلوب جلب تفاصيلها
    shift_id: int = Path(
        ...,
        ge=1,
        description="الرقم التعريفي للوردية",
    ),

    # التحقق من هوية المستخدم
    current_user: User = Depends(get_current_user),

    # فرض صلاحية عرض تفاصيل الوردية
    access: PermissionAccessResult = Depends(
        require_permission("shifts.view_details")
    ),

    # خدمة الورديات
    service: ShiftService = Depends(get_shift_service),
):
    """
    جلب تفاصيل وردية محددة.

    لا يكفي معرفة رقم الوردية للوصول إليها؛
    بل تتحقق الخدمة من تبعيتها لمنشأة المستخدم الحالية.
    """

    return service.get_shift_by_id(
        shift_id=shift_id,
        facility_id=current_user.FacilityId,
    )


# ==============================================================================
# 4. تعديل بيانات وردية (Update Shift)
# ==============================================================================

@shift_router.put(
    "/{shift_id}",
    response_model=ShiftResponse,
    status_code=status.HTTP_200_OK,
    summary="تعديل بيانات وردية",
)
def update_shift(
    # رقم الوردية المطلوب تعديلها
    shift_id: int = Path(
        ...,
        ge=1,
        description="الرقم التعريفي للوردية",
    ),

    # استقبال الحقول التي يريد المستخدم تعديلها فقط
    data: ShiftUpdateRequest = Body(...),

    # استخراج سياق صلاحية التعديل والحقول المسموحة
    update_access: dict = Depends(
        require_update_access("shifts.update")
    ),

    # خدمة الورديات
    service: ShiftService = Depends(get_shift_service),
):
    """
    تعديل وردية وفق صلاحيات المستخدم.

    يتم تمرير سياق الصلاحيات كاملاً إلى الخدمة،
    لتحديد المنشأة والحقول المسموح تعديلها.
    """

    return service.update_shift(
        shift_id=shift_id,
        data=data,
        update_access=update_access,
    )














#\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\# ==============================================================================
# 3. موجّه إسناد وإدارة مناوبات الموظفين (Employee Shifts Router)
# ==============================================================================

employeeShift_router = APIRouter(
    prefix="/employee-shifts",
    tags=["جدولة مناوبات الموظفين (Employee Shifts)"],
)


# ------------------------------------------------------------------------------
# اعتماد إنشاء خدمة إسناد المناوبات
# ------------------------------------------------------------------------------

def get_employee_shift_service(
    db: Session = Depends(get_db),
) -> EmployeeShiftService:
    # إنشاء خدمة المناوبات المرتبطة بجلسة قاعدة البيانات الحالية
    return EmployeeShiftService(db)


# ==============================================================================
# 1. إسناد وردية لموظف (Assign Employee Shift)
# ==============================================================================

@employeeShift_router.post(
    "/assign",
    response_model=EmployeeShiftResponse,
    status_code=status.HTTP_201_CREATED,
    summary="إسناد مناوبة لموظف",
)
def assign_shift_to_employee(
    # بيانات إسناد الوردية للموظف
    data: EmployeeShiftCreate = Body(...),

    # التحقق من هوية المستخدم والمنشأة الحالية
    current_user: User = Depends(get_current_user),

    # فرض امتلاك صلاحية إنشاء إسناد مناوبة
    access: PermissionAccessResult = Depends(
        require_permission("employee_shifts.assign")
    ),

    # خدمة إسناد المناوبات
    service: EmployeeShiftService = Depends(get_employee_shift_service),
):
    """
    إسناد وردية إلى عضوية موظف داخل المنشأة المسموح بها.

    يتم التحقق من صلاحية الإنشاء ونطاق البيانات قبل تنفيذ العملية.
    """

    return service.assign_employee_shift(
        data=data,
        current_facility_id=current_user.FacilityId,
        data_scope=access.data_scope,
    )


# ==============================================================================
# 2. عرض إسنادات المناوبات (Get Facility Assignments)
# ==============================================================================

@employeeShift_router.get(
    "/assignments",
    response_model=List[EmployeeShiftResponse],
    status_code=status.HTTP_200_OK,
    summary="عرض إسنادات المناوبات",
)
def get_facility_assignments(
    # التحقق من هوية المستخدم والمنشأة الحالية
    current_user: User = Depends(get_current_user),

    # فرض صلاحية عرض قائمة إسنادات المناوبات
    access: PermissionAccessResult = Depends(
        require_permission("employee_shifts.view_assignments")
    ),

    # خدمة إسناد المناوبات
    service: EmployeeShiftService = Depends(get_employee_shift_service),
):
    """
    جلب إسنادات المناوبات التابعة للمنشأة الحالية.

    يتم تطبيق صلاحية العرض ونطاق البيانات قبل إرجاع النتائج.
    """

    return service.get_facility_assignments(
        facility_id=current_user.FacilityId,
        current_facility_id=current_user.FacilityId,
        data_scope=access.data_scope,
    )


# ==============================================================================
# 3. تعديل إسناد مناوبة (Update Employee Shift)
# ==============================================================================

@employeeShift_router.put(
    "/{employee_shift_id}",
    response_model=EmployeeShiftResponse,
    status_code=status.HTTP_200_OK,
    summary="تعديل إسناد مناوبة موظف",
)
def update_employee_shift(
    # رقم سجل إسناد المناوبة
    employee_shift_id: int = Path(
        ...,
        ge=1,
        description="رقم سجل إسناد مناوبة الموظف",
    ),

    # بيانات التعديل
    data: EmployeeShiftUpdate = Body(...),

    # استخراج صلاحية التعديل ونطاق البيانات والحقول المسموحة
    update_access: dict = Depends(
        require_update_access("employee_shifts.update")
    ),

    # خدمة إسناد المناوبات
    service: EmployeeShiftService = Depends(get_employee_shift_service),
):
    """
    تعديل إسناد مناوبة الموظف.

    يتم التحقق من:
    - صلاحية التعديل.
    - نطاق المنشأة.
    - الحقول التي يسمح للمستخدم بتعديلها.
    - قواعد العمل ومنع تداخل المناوبات.
    """

    return service.update_employee_shift(
        employee_shift_id=employee_shift_id,
        data=data,
        update_access=update_access,
    )