from sqlalchemy import select
from sqlalchemy.orm import Session, joinedload,aliased
from typing import Optional, List
from app.core.BaseRepository import BaseRepository
from app.modules.prescriptions.models import Medicine,Prescription,PrescriptionItem
from app.modules.users.models import User
from app.modules.medical_records.models import Visit,MedicalFile
from app.modules.human_resources.models import Employee

class MedicineRepository(BaseRepository[Medicine]):
    def __init__(self, db: Session):
        super().__init__(Medicine, db)






class PrescriptionRepository(BaseRepository[Prescription]):
    def __init__(self, db: Session):
        super().__init__(Prescription, db)

    

    


    def get_prescriptions_table_rows(self, medical_file_id: Optional[int] = None):
        """
        هذه الدالة تجلب كل بيانات جدول الوصفات في استعلام واحد من قاعدة البيانات:
        - بيانات الوصفة (رقمها وملاحظاتها)
        - تاريخ الزيارة
        - اسم المريض
        - اسم الطبيب وتخصصه
        - قائمة الأدوية الموجودة داخل كل وصفة
        """

        # جدول المستخدمين (Users) فيه أسماء المرضى والأطباء معاً،
        # لذلك نعمل منه نسختين مؤقتتين: نسخة للمريض ونسخة للطبيب حتى لا يحدث تعارض
        PatientUser = aliased(User)
        DoctorUser = aliased(User)

        stmt = (
            # نحدد الأعمدة التي نريد استخراجها من الجداول المرتبطة
            select(
                Prescription,                                          # جدول الوصفات
                Visit.visit_checkintime,                               # تاريخ الزيارة
                PatientUser.UserFullName.label("PatientName"),         # اسم المريض الكامل
                DoctorUser.UserFullName.label("DoctorName"),           # اسم الطبيب الكامل
                Employee.Specialization.label("DoctorSpecialization"), # تخصص الطبيب
            )
            # ربط الوصفة -> بالزيارة -> بالملف الطبي -> باسم المريض
            .join(Visit, Prescription.Visit_is == Visit.visit_id)
            .join(MedicalFile, Visit.medical_file_id == MedicalFile.medical_file_id)
            .join(PatientUser, MedicalFile.user_id == PatientUser.UserId)

            # ربط الزيارة -> بالطبيب -> باسم الطبيب
            .join(Employee, Visit.Employee_id == Employee.EmployeeId)
            .join(DoctorUser, Employee.UserId == DoctorUser.UserId)

            # تحميل الأدوية الموجودة داخل كل وصفة (مع اسم كل دواء وتركيزه) تلقائياً
            .options(joinedload(Prescription.items).joinedload(PrescriptionItem.medicine))

            # ترتيب الوصفات من الأحدث إلى الأقدم
            .order_by(Prescription.Prescription_id.desc())
        )

        # إذا أرسلت الواجهة رقم ملف مريض محدد، نفلتر النتائج لهذا المريض فقط
        # وإذا لم ترسله (None)، يرجع وصفات جميع المرضى
        if medical_file_id is not None:
            stmt = stmt.where(Visit.medical_file_id == medical_file_id)

        # تنفيذ الاستعلام مع unique() لمنع تكرار الوصفة إذا كان بداخلها أكثر من دواء
        return self.db.execute(stmt).unique().all()