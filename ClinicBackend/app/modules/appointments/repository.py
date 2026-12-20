from sqlalchemy import func, select
from sqlalchemy.orm import Session

from app.core.BaseRepository import BaseRepository
from app.modules.appointments.models import Appointment
from app.modules.human_resources.models import Employee
from app.modules.medical_records.models import MedicalFile
from app.modules.users.models import Role, User

# مستودع بيانات المواعيد
class AppointmentRepository(BaseRepository[Appointment]):

    def __init__(self, db: Session):
        # ربط المودل Appointment بجلسة قاعدة البيانات الحالية
        super().__init__(Appointment, db)

    def medical_file_belongs_to_facility(
        self, medical_file_id: int, facility_id: int
    ) -> bool:
        statement = (
            select(MedicalFile.medical_file_id)
            .join(User, User.UserId == MedicalFile.user_id)
            .where(
                MedicalFile.medical_file_id == medical_file_id,
                User.FacilityId == facility_id,
                User.FacilityId.is_not(None),
            )
        )
        return self.db.scalar(statement) is not None


    def doctor_belongs_to_facility(
        self, employee_id: int, facility_id: int
    ) -> bool:
        statement = (
            select(Employee.EmployeeId)
            .join(User, User.UserId == Employee.UserId)
            .join(Role, Role.RoleId == User.RoleId)
            .where(
                Employee.EmployeeId == employee_id,
                User.FacilityId == facility_id,
                func.lower(func.trim(Role.RoleName)).in_(["طبيب", "doctor"]),
            )
        )

        return self.db.scalar(statement) is not None