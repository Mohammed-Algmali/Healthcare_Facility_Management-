# from sqlalchemy.orm import Session

# from app.modules.appointments.repository import AppointmentRepository
# from app.modules.appointments.schemas import (
#     AppointmentCreate,
#     AppointmentCreateResponse,
# )
# from app.modules.medical_records.repository import VisitRepository

# from fastapi import HTTPException
# from app.modules.users.models import User

# from datetime import date
# from sqlalchemy import func

# from app.modules.appointments.enums import VisitStatus, VisitType

# # حجز موعد للمريض وإنشاء الزيارة المرتبطة به
# class AppointmentService:

#     def __init__(self, db: Session):
#         self.appointment_repo = AppointmentRepository(db)
#         self.visit_repo = VisitRepository(db)

#     def create_appointment(
#         self, data: AppointmentCreate, current_user: User
#     ) -> AppointmentCreateResponse:
#         facility_id = current_user.FacilityId
#         if facility_id is None:
#             raise HTTPException(
#                 status_code=403,
#                 detail="حساب الموظف غير مرتبط بعيادة.",
#             )

#         try:
#             # التحقق أن الملف الطبي يخص مريضًا مسجلًا في عيادة الموظف
#             if not self.appointment_repo.medical_file_belongs_to_facility(
#                 data.medical_file_id, facility_id
#             ):
#                 raise HTTPException(
#                     status_code=404,
#                     detail="الملف الطبي غير موجود في عيادتك.",
#                 )
#             if not self.appointment_repo.doctor_belongs_to_facility(
#                 employee_id=data.Employee_id,
#                 facility_id=facility_id,
#             ):
#                 raise HTTPException(
#                     status_code=404,
#                     detail="الطبيب المحدد غير موجود في عيادتك.",
#                 )

#             # حفظ بيانات الموعد مع المبلغ، ونقل نوع الزيارة إلى سجل الزيارة
#             appointment_data = data.model_dump(exclude={"visit_type"})
#             appointment = self.appointment_repo.create_without_commit(
#                 appointment_data
#             )

#             self.visit_repo.create_without_commit({
#                 "appointment_id": appointment.appointment_id,
#                 "Employee_id": appointment.Employee_id,
#                 "visit_type": data.visit_type.value,
#             })

#             response = AppointmentCreateResponse.model_validate(appointment)
#             self.appointment_repo.commit()
#             return response

#         except Exception:
#             self.appointment_repo.rollback()
#             raise

from datetime import date

from fastapi import HTTPException
from sqlalchemy import func
from sqlalchemy.orm import Session

from app.modules.appointments.enums import VisitStatus, VisitType
from app.modules.appointments.repository import AppointmentRepository
from app.modules.appointments.schemas import (
    AppointmentCreate,
    AppointmentCreateResponse,
)
from app.modules.medical_records.repository import VisitRepository
from app.modules.users.models import User


class AppointmentService:
    """خدمة حجز الموعد وإنشاء الزيارة المرتبطة به."""

    def __init__(self, db: Session):
        # نستخدم نفس جلسة قاعدة البيانات حتى يُحفظ الموعد والزيارة معًا.
        self.appointment_repo = AppointmentRepository(db)
        self.visit_repo = VisitRepository(db)

    def create_appointment(
        self,
        data: AppointmentCreate,
        current_user: User,
    ) -> AppointmentCreateResponse:
        """يحجز موعدًا لمريض في عيادة المستخدم وينشئ زيارة للطبيب المختار."""

        # نأخذ رقم العيادة من حساب الموظف المسجّل دخوله.
        facility_id = current_user.FacilityId
        if facility_id is None:
            raise HTTPException(
                status_code=403,
                detail="حساب الموظف غير مرتبط بعيادة.",
            )

        try:
            # 1. التأكد أن الملف الطبي يخص مريضًا مسجلًا في عيادة الموظف.
            if not self.appointment_repo.medical_file_belongs_to_facility(
                data.medical_file_id,
                facility_id,
            ):
                raise HTTPException(
                    status_code=404,
                    detail="الملف الطبي غير موجود في عيادتك.",
                )

            # 2. التأكد أن الموظف المختار طبيب تابع لنفس العيادة.
            if not self.appointment_repo.doctor_belongs_to_facility(
                employee_id=data.Employee_id,
                facility_id=facility_id,
            ):
                raise HTTPException(
                    status_code=404,
                    detail="الطبيب المحدد غير موجود في عيادتك.",
                )

            # 3. إنشاء الموعد والحصول على رقمه.
            # نستبعد نوع الزيارة هنا لأنه يُحفظ في سجل الزيارة.
            appointment_data = data.model_dump(exclude={"visit_type"})
            appointment = self.appointment_repo.create_without_commit(
                appointment_data
            )

            # 4. ربط الزيارة بالموعد الجديد وبالطبيب الذي اختاره الاستقبال.
            visit_data = {
                "appointment_id": appointment.appointment_id,
                "Employee_id": appointment.Employee_id,
                "visit_type": data.visit_type.value,
            }

            # 5. الطوارئ المحجوزة لليوم تدخل قائمة الانتظار فورًا.
            # قائمة الطبيب تعتمد على حالة الانتظار ووجود وقت تسجيل الحضور.
            if (
                data.visit_type == VisitType.EMERGENCY
                and data.appointment_datetime.date() == date.today()
            ):
                visit_data["visit_status"] = VisitStatus.WAITING.value
                visit_data["visit_checkintime"] = func.now()

            # 6. إنشاء زيارة واحدة فقط بعد تحديد حالتها.
            # الزيارات الأخرى تستخدم الحالة الافتراضية الموجودة في مودل Visit.
            self.visit_repo.create_without_commit(visit_data)

            # 7. تجهيز الرد ثم تثبيت الموعد والزيارة في عملية حفظ واحدة.
            response = AppointmentCreateResponse.model_validate(appointment)
            self.appointment_repo.commit()
            return response

        except Exception:
            # إذا فشل إنشاء الزيارة، نتراجع أيضًا عن إنشاء الموعد المرتبط بها.
            self.appointment_repo.rollback()
            raise