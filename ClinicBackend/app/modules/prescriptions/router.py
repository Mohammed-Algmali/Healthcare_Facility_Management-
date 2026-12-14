from typing import List
from fastapi import APIRouter, Depends, Body, status,Path
from app.core.database import get_db
from sqlalchemy.orm import Session
from app.modules.auth.dependencies import get_current_user
from app.modules.prescriptions.schemas import MedicineResponse,MedicineCreate,MedicineUpdate,PrescriptionResponse,PrescriptionCreate,PrescriptionTableResponse
from app.modules.prescriptions.services import MedicineService,PrescriptionService


medicines_router = APIRouter(
    prefix="/medicines",
    tags=["Medicines"]
)

@medicines_router.post(
    "/",
    response_model=MedicineResponse,
    status_code=status.HTTP_201_CREATED,
    summary="إضافة دواء جديد"
)
def create_medicine(
    data: MedicineCreate = Body(...),
    db: Session = Depends(get_db),
    current_user = Depends(get_current_user)
):
    service = MedicineService(db)
    return service.create_medicine(data)

@medicines_router.put("/{medicine_id}", response_model=MedicineResponse, summary="تعديل بيانات دواء")
def update_medicine(
    medicine_id: int = Path(..., ge=1, description="الرقم التعريفي للدواء"),
    data: MedicineUpdate = Body(...),
    db: Session = Depends(get_db),
    current_user = Depends(get_current_user)
):
    return MedicineService(db).update_medicine(medicine_id=medicine_id, data=data)



@medicines_router.get("/", response_model=List[MedicineResponse], summary="جلب جميع الأدوية")
def get_all_medicines(
    db: Session = Depends(get_db),
    current_user = Depends(get_current_user)
):
    return MedicineService(db).get_all_medicines()





prescriptions_router = APIRouter(prefix="/prescriptions", tags=["Prescriptions"])

@prescriptions_router.post(
    "/",
    response_model=PrescriptionResponse,
    status_code=status.HTTP_201_CREATED,
    summary="إنشاء وصفة طبية"
)
def create_prescription(
    data: PrescriptionCreate = Body(...),
    db: Session = Depends(get_db),
    current_user = Depends(get_current_user)  # حماية المسار بالتوكن
):
    """استقبال طلب إنشاء وصفة طبية مع أدويتها وحفظها في قاعدة البيانات"""
    return PrescriptionService(db).create_prescription(data)






@prescriptions_router.get(
    "/",                                           # رابط المسار: GET /prescriptions/
    response_model=List[PrescriptionTableResponse], # نوع البيانات المُرجعة للواجهة (قائمة صفوف الجدول)
    summary="جلب جميع الوصفات للجدول"               # عنوان المسار في صفحة التوثيق (Swagger)
)
def get_all_prescriptions(
    db: Session = Depends(get_db),                 # فتح جلسة اتصال بقاعدة البيانات تلقائياً
    current_user = Depends(get_current_user)       # التحقق من صلاحية التوكن (JWT) قبل السماح بالوصول
):
    """
    نقطة النهاية المسؤولة عن جلب جميع الوصفات الطبية في العيادة
    مع أسماء المرضى والأطباء وتفاصيل الأدوية لعرضها في الجدول الرئيسي.
    """
    # استدعاء دالة السيرفس بدون تمرير medical_file_id لإرجاع جميع الوصفات
    return PrescriptionService(db).get_prescriptions_table()





@prescriptions_router.get(
    "/patient/{medical_file_id}",                  # رابط المسار: GET /prescriptions/patient/{medical_file_id}
    response_model=List[PrescriptionTableResponse], # نوع البيانات المُرجعة (قائمة وصفات المريض المحدد)
    summary="جلب جميع وصفات مريض محدد"            # عنوان المسار في صفحة التوثيق (Swagger)
)
def get_patient_prescriptions(
    medical_file_id: int = Path(..., ge=1, description="رقم الملف الطبي للمريض"), # استخراج رقم الملف الطبي والتأكد أنه >= 1
    db: Session = Depends(get_db),                 # فتح جلسة اتصال بقاعدة البيانات تلقائياً
    current_user = Depends(get_current_user)       # التحقق من صلاحية التوكن (JWT) قبل السماح بالوصول
):
    """
    نقطة النهاية المسؤولة عن جلب جميع الوصفات الطبية الخاصة بمريض محدد
    (تُستخدم عند فتح تبويب الوصفات داخل الملف الطبي للمريض).
    """
    # استدعاء دالة السيرفس مع تمرير رقم الملف الطبي لفلترة الوصفات لهذا المريض فقط
    return PrescriptionService(db).get_prescriptions_table(medical_file_id=medical_file_id)