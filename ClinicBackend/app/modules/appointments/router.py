# from fastapi import APIRouter, Depends, HTTPException, status
# from sqlalchemy.orm import Session

# from app.core.database import get_db
# from app.modules.auth.dependencies import get_current_user
# from app.modules.users.models import User
# from app.modules.appointments.schemas import (
#     AppointmentCreate,
#     AppointmentCreateResponse,
# )
# from app.modules.appointments.services import AppointmentService
# from app.modules.medical_records.repository import MedicalFileRepository


# appointments_router = APIRouter(
#     prefix="/appointments",
#     tags=["المواعيد"]
# )


# # حجز موعد للمريض وإنشاء الزيارة المرتبطة به
# @appointments_router.post(
#     "/",
#     response_model=AppointmentCreateResponse,
#     status_code=status.HTTP_201_CREATED,
#     summary="حجز موعد للمريض"
# )
# def create_appointment(
#     data: AppointmentCreate,
#     db: Session = Depends(get_db),
#     current_user: User = Depends(get_current_user)
# ):
#     # تحديد العيادة من حساب المستخدم الذي ينفذ الحجز
#     facility_id = current_user.FacilityId

#     if facility_id is None:
#         raise HTTPException(
#             status_code=status.HTTP_403_FORBIDDEN,
#             detail="حسابك غير مرتبط بمنشأة."
#         )

#     # جلب ملف المريض المحدد من داخل العيادة الحالية
#     medical_file_repo = MedicalFileRepository(db)
#     medical_file = medical_file_repo.get_medical_file_by_facility(
#         medical_file_id=data.medical_file_id,
#         facility_id=facility_id
#     )

#     if medical_file is None:
#         raise HTTPException(
#             status_code=status.HTTP_404_NOT_FOUND,
#             detail="الملف الطبي للمريض غير موجود في هذه العيادة."
#         )

#     # حفظ الموعد والزيارة من خلال السيرفس
#     service = AppointmentService(db)
#     return service.create_appointment(data)

from fastapi import APIRouter, Depends, status
from sqlalchemy.orm import Session

from app.core.database import get_db
from app.modules.appointments.schemas import (
    AppointmentCreate,
    AppointmentCreateResponse,
)
from app.modules.appointments.services import AppointmentService
from app.modules.auth.dependencies import get_current_user
from app.modules.users.models import User


appointments_router = APIRouter(
    prefix="/appointments",
    tags=["المواعيد"],
)


# حجز موعد للمريض وإنشاء الزيارة المرتبطة به
@appointments_router.post(
    "/",
    response_model=AppointmentCreateResponse,
    status_code=status.HTTP_201_CREATED,
    summary="حجز موعد للمريض",
)
def create_appointment(
    data: AppointmentCreate,
    db: Session = Depends(get_db),
    current_user: User = Depends(get_current_user),
):
    # السيرفس يتحقق من أن ملف المريض يتبع عيادة الموظف قبل الحفظ
    service = AppointmentService(db)
    return service.create_appointment(data, current_user=current_user)