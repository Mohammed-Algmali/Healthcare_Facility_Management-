from fastapi import HTTPException, status
from sqlalchemy.orm import Session
from app.modules.prescriptions.schemas import (MedicineResponse,MedicineCreate,MedicineUpdate,
PrescriptionCreate,PrescriptionResponse,PrescriptionItemCreate,PrescriptionTableResponse,PrescriptionItemDetailResponse,
PrescriptionItemResponse)
from app.modules.prescriptions.repository import MedicineRepository,PrescriptionRepository
from app.modules.prescriptions.models import Medicine,Prescription, PrescriptionItem


from typing import List, Optional




class MedicineService:
    def __init__(self, db: Session):
        self.db = db
        self.medicine_repo = MedicineRepository(db)

    
        
    def create_medicine(self, data: MedicineCreate) -> MedicineResponse:
        """
        إضافة دواء جديد إلى الدليل الدوائي.

        Workflow:
            1. إنشاء كائن جديد من موديل Medicine باستخدام البيانات المدخلة.
            2. إزالة المسافات الزائدة من بداية ونهاية اسم الدواء.
            3. تمرير كائن الدواء إلى Repository لحفظه في قاعدة البيانات.
            4. استقبال كائن الدواء المحفوظ بعد إتمام عملية الحفظ.
            5. تحويل كائن SQLAlchemy إلى MedicineResponse باستخدام model_validate.
        """
        medicine_dict=data.model_dump()


        saved_medicine = self.medicine_repo.create(medicine_dict)
    
        # 3. تحويل كائن SQLAlchemy المحفوظ إلى نموذج الاستجابة Pydantic.
        #    model_validate تتحقق من توافق البيانات مع MedicineResponse
        #    وتقرأ خصائص الكائن مباشرة عند تفعيل from_attributes=True.
        return MedicineResponse.model_validate(saved_medicine)



    def update_medicine(self, medicine_id: int, data: MedicineUpdate) -> MedicineResponse:
        """تعديل بيانات دواء موجود في الدليل الدوائي"""
        # 1. التحقق من وجود الدواء
        medicine = self.medicine_repo.get_by_id(medicine_id)
        if not medicine:
            raise HTTPException(status_code=404, detail="الدواء غير موجود في النظام.")

        # 2. تطبيق التعديلات تلقائياً (بدون commit)
        self.medicine_repo.apply_updates(medicine, data)
       

        # 3. تثبيت الحفظ في قاعدة البيانات
        try:
            self.db.commit()
            self.db.refresh(medicine)
        except Exception as error:
            self.db.rollback()
            raise InternalServerException("تعديل بيانات الدواء", error)

        return MedicineResponse.model_validate(medicine)

    

    def get_all_medicines(self) -> List[MedicineResponse]:
        """جلب جميع الأدوية من قاعدة البيانات"""
        items = self.medicine_repo.get_all()
        return [MedicineResponse.model_validate(item) for item in items]



class PrescriptionService:
    def __init__(self, db: Session):
        self.db = db
        self.prescription_repo = PrescriptionRepository(db)

    def create_prescription(self, data: PrescriptionCreate) -> PrescriptionResponse:
        if not data.items:
            raise HTTPException(status_code=400, detail="يجب إضافة دواء واحد على الأقل للوصفة.")

        # 1. إنشاء رأس الوصفة عبر BaseRepository بدون commit
        prescription = self.prescription_repo.create_without_commit({
            "Visit_is": data.Visit_is,
            "PrescriptionNote": data.PrescriptionNote
        })
        self.db.flush()

        # 2. إضافة بنود الأدوية
        for item in data.items:
            self.db.add(PrescriptionItem(
                Prescription_id=prescription.Prescription_id,
                Medicen_id=item.Medicen_id,
                Dosage=item.Dosage,
                Frequncy=item.Frequncy,
                Duration=item.Duration,
                Instruction=item.Instruction

            ))

        # 3. تثبيت الحفظ
        try:
            self.db.commit()
            self.db.refresh(prescription)
        except Exception as error:
            self.db.rollback()
            raise InternalServerException("إنشاء الوصفة الطبية", error)

        return PrescriptionResponse.model_validate(prescription)
    


  
    


    def get_prescriptions_table(self, medical_file_id: Optional[int] = None) -> List[PrescriptionTableResponse]:
        """
        تحويل بيانات الوصفات الخام إلى قائمة منظمة جاهزة للعرض في جدول الواجهة:
        - إذا مُرّر medical_file_id: ترجع وصفات ذلك المريض فقط.
        - إذا لم يُمرّر (None): ترجع جميع وصفات العيادة.
        """
        # 1. استدعاء الاستعلام من الـ Repository لجلب الوصفات مع أسماء المريض والطبيب وتاريخ الزيارة
        rows = self.prescription_repo.get_prescriptions_table_rows(medical_file_id)

        # 2. تهيئة القائمة النهائية التي ستُرسل إلى واجهة C#
        result: List[PrescriptionTableResponse] = []

        # 3. المرور على كل وصفة عائدة من الاستعلام وتفكيك عناصر الصف
        for prescription, visit_date, patient_name, doctor_name, doc_spec in rows:

            # 4. تحويل بنود الأدوية التابعة لهذه الوصفة إلى قائمة فيها اسم الدواء وتركيزه وجرعاته
            items_list = [
                PrescriptionItemDetailResponse(
                    Prescription_item_id=item.Prescription_item_id,   # رقم البند
                    Medicen_id=item.Medicen_id,                       # رقم الدواء
                    MedicineName=item.medicine.Name if item.medicine else "",       # اسم الدواء (من جدول الأدوية)
                    Strangth=item.medicine.Strangth if item.medicine else None,     # تركيز الدواء
                    Dosage=item.Dosage,                               # مقدار الجرعة
                    Frequncy=item.Frequncy,                           # عدد مرات التكرار
                    Duration=item.Duration,                           # مدة الاستخدام
                    Instruction=item.Instruction,                     # التعليمات الإضافية
                )
                for item in prescription.items
            ]

            # 5. تجميع صف الوصفة الكامل وإضافته إلى القائمة النهائية
            result.append(
                PrescriptionTableResponse(
                    Prescription_id=prescription.Prescription_id,     # رقم الوصفة
                    Visit_is=prescription.Visit_is,                   # رقم الزيارة
                    PatientName=patient_name,                         # اسم المريض
                    DoctorName=doctor_name,                           # اسم الطبيب المعالج
                    DoctorSpecialization=doc_spec,                    # تخصص الطبيب
                    PrescriptionNote=prescription.PrescriptionNote,   # ملاحظات الطبيب العامة
                    VisitDate=visit_date,                             # تاريخ الزيارة
                    MedicinesCount=len(items_list),                   # إجمالي عدد الأدوية في الوصفة
                    items=items_list,                                 # تفاصيل الأدوية (تُعرض عند الضغط على التفاصيل)
                )
            )

        # 6. إرجاع القائمة الجاهزة للـ Router
        return result