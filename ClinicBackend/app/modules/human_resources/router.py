from fastapi import APIRouter, Depends, status,Path,Body
from sqlalchemy.orm import Session
from typing import List
from app.modules.human_resources.models import Employee

from app.core.database import get_db

# استيراد المخططات (Schemas)
from app.modules.human_resources.schemas import (EmployeeShiftUpdate,
    EmployeeRegisterRequest,EmployeeDetailResponse,EmployeeUpdateRequest,EmployeeShiftCreate,ShiftUpdateRequest,
    EmployeeRegisterResponse,EmployeeListItemResponse,ShiftResponse,ShiftCreate,ShiftListItemResponse,EmployeeShiftResponse
)

# استيراد كلاس الخدمة
from app.modules.human_resources.services import EmployeeService,ShiftService,EmployeeShiftService

# استيراد التبعية الخاصة بفحص التوكن والمستخدم الحالي
from app.modules.auth.dependencies import get_current_user
from app.modules.users.models import User

# إنشاء الموجّه مع البادئة والوسوم لتوثيق Swagger
employees_router = APIRouter(
    prefix="/employees",
    tags=["الموارد البشرية والموظفون (Employees)"]
)

def get_employee_service(db: Session = Depends(get_db)) -> EmployeeService:
    return EmployeeService(db)

# ==============================================================================
# 1. مسار إضافة موظف أو طبيب جديد
# ==============================================================================
@employees_router.post(
    "/",
    response_model=EmployeeRegisterResponse,
    status_code=status.HTTP_201_CREATED,
    summary="تسجيل موظف أو طبيب جديد"
)
def register_new_employee(
    payload: EmployeeRegisterRequest,
    service: EmployeeService = Depends(get_employee_service),
    current_user: User = Depends(get_current_user)  # استخراج المستخدم والمنشأة من التوكن
):
    """
    تسجيل موظف جديد وربطه تلقائياً بمنشأة المدير المسجل دخوله حالياً.
    """
    return service.register_employee(
        data=payload,
        current_user_facility_id=current_user.FacilityId
    )

@employees_router.get(
    "/",
    response_model=List[EmployeeListItemResponse],
    status_code=status.HTTP_200_OK,
    summary="جلب قائمة موظفي العيادة"
)
def get_all_employees(
    service: EmployeeService = Depends(get_employee_service),
    current_user: User = Depends(get_current_user)
):

    """
    استرجاع موظفي منشأة المستخدم الحالي فقط عبر التوكن
    """
    return service.get_all_employees(facility_id=current_user.FacilityId)


@employees_router.get(
    "/{employee_id}",
    response_model=EmployeeDetailResponse,
    status_code=status.HTTP_200_OK,
    summary="جلب بيانات موظف واحد بالمعرف",
    description="يجلب كامل بيانات الموظف وحساب المستخدم المرتبط به لتعبئة نافذة التعديل."
)
def get_employee_by_id(
    employee_id: int = Path(..., ge=1, description="الرقم التعريفي للموظف"),
    current_user = Depends(get_current_user),
    db: Session = Depends(get_db)
):
    service = EmployeeService(db)
    return service.get_employee_by_id(employee_id=employee_id)


@employees_router.put(
    "/{employee_id}",
    response_model=EmployeeDetailResponse,
    status_code=status.HTTP_200_OK,
    summary="تحديث بيانات الموظف",
    description="يقوم بتعديل بيانات حساب المستخدم والبيانات المهنية للموظف المحدد في معاملة واحدة."
)
def update_employee(
    employee_id: int = Path(..., ge=1, description="الرقم التعريفي للموظف"),
    data: EmployeeUpdateRequest = Body(...),

    current_user = Depends(get_current_user),
    db: Session = Depends(get_db)
):
    service = EmployeeService(db)
    return service.update_employee(employee_id=employee_id, data=data)









#///////////////////////////////////////////////////
# 2. إنشاء موجّه الورديات ببادئة /shifts
shift_router = APIRouter(
    prefix="/shifts",
    tags=["إدارة فترات الدوام والورديات (Shifts)"]
)

def get_shift_service(db: Session = Depends(get_db)) -> ShiftService:
    return ShiftService(db)

# مسار إضافة وردية عمل جديدة
@shift_router.post(
    "/",
    response_model=ShiftResponse,
    status_code=status.HTTP_201_CREATED,
    summary="إنشاء وردية عمل جديدة"
)
def create_new_shift(
    payload: ShiftCreate,
    service: ShiftService = Depends(get_shift_service),
    current_user: User = Depends(get_current_user)
):
    return service.create_shift(
        data=payload,
        current_user_facility_id=current_user.FacilityId
    )

@shift_router.get(
    "/",
    response_model=List[ShiftListItemResponse],
    status_code=status.HTTP_200_OK,
    summary="جلب قائمة ورديه العيادة"
)
def get_all_shifts(
    service: ShiftService = Depends(get_shift_service),
    current_user: User = Depends(get_current_user)
):

    """
    استرجاع موظفي منشأة المستخدم الحالي فقط عبر التوكن
    """
    return service.get_all_shifts(facility_id=current_user.FacilityId)



@shift_router.get(
    "/{shift_id}",
    response_model=ShiftResponse,
    status_code=status.HTTP_200_OK,
    summary="جلب تفاصيل وردية محددة"
)
def get_shift_by_id(
    shift_id: int,
    db: Session = Depends(get_db),
    current_user: User = Depends(get_current_user)
):
    """
    جلب البيانات الكاملة للوردية مع التحقق من تبعيتها لمنشأة المستخدم الحالي
    """
    service = ShiftService(db)
    return service.get_shift_by_id(shift_id, current_user.FacilityId)


@shift_router.put(
    "/{shift_id}",
    response_model=ShiftResponse,
    status_code=status.HTTP_200_OK,
    summary="تعديل بيانات وردية"
)
def update_shift(
    shift_id: int,
    data: ShiftUpdateRequest,
    db: Session = Depends(get_db),
    current_user: User = Depends(get_current_user)
):
    """
    تحديث بيانات وردية موجودة مع التحقق من صلاحية الوصول للمنشأة
    """
    service = ShiftService(db)
    return service.update_shift(shift_id, data, current_user.FacilityId)













#\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\
employeeShift_router = APIRouter(
    prefix="/employee-shifts",
    tags=["جدولة مناوبات الموظفين (Employee Shifts)"]
)

@employeeShift_router.post(
    "/assign",
    response_model=EmployeeShiftResponse,
    status_code=status.HTTP_201_CREATED,
    summary="إسناد مناوبة لموظف"
)
def assign_shift_to_employee(
    data: EmployeeShiftCreate = Body(...),
    current_user = Depends(get_current_user),
    db: Session = Depends(get_db)
):
    service = EmployeeShiftService(db)
    return service.assign_employee_shift(data)


@employeeShift_router.get("/assignments", response_model=List[EmployeeShiftResponse])
def get_facility_assignments(
    db: Session = Depends(get_db),
    current_user = Depends(get_current_user)
):
    """
    جلب جميع المناوبات المسندة لموظفي منشأة المستخدم الحالي
    """
    service = EmployeeShiftService(db)
    return service.get_facility_assignments(current_user.FacilityId)





@employeeShift_router.put(
    "/{employee_shift_id}",
    response_model=EmployeeShiftResponse,
    summary="تعديل مناوبة موظف مسندة"
)
def update_employee_shift(
    employee_shift_id: int = Path(..., ge=1, description="رقم سجل مناوبة الموظف"),
    data: EmployeeShiftUpdate = Body(...),
    db: Session = Depends(get_db),
    current_user = Depends(get_current_user)
):
    """
    تعديل بيانات مناوبة موظف (الوردية، أيام العمل، الفترة، الملاحظات، الحالة)
    """
    service = EmployeeShiftService(db)
    return service.update_employee_shift(
        employee_shift_id=employee_shift_id,
        data=data
        
    )
    