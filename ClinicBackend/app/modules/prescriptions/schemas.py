from typing import List, Optional
from pydantic import BaseModel, ConfigDict
from datetime import datetime

class MedicineCreate(BaseModel):
    Name: str    ="midicen"                          # اسم الدواء (مثل: Panadol Extra)
    Strangth: Optional[str] = None         # التركيز (مثل: 500mg)
    Dosage_from: Optional[str] = None      # الشكل الصيدلاني (مثل: أقراص، شراب)



class MedicineUpdate(BaseModel):
    Name: Optional[str] = None
    Strangth: Optional[str] = None
    Dosage_from: Optional[str] = None




class MedicineResponse(MedicineCreate):
    Medicen_id: int

    model_config = ConfigDict(from_attributes=True)







class PrescriptionItemCreate(BaseModel):
    """بيانات إدخال بند دواء واحد داخل الوصفة الطبية"""
    Medicen_id: int                    # معرف الدواء من جدول tbMedicines
    Dosage: str                        # مقدار الجرعة (مثل: قرص واحد / 5 مل)
    Frequncy: str                      # عدد مرات التكرار (مثل: كل 8 ساعات)
    Duration: str                      # مدة الاستخدام (مثل: 5 أيام)
    Instruction: Optional[str] = None  # تعليمات خاصة (مثل: بعد الأكل)

class PrescriptionCreate(BaseModel):
    """بيانات إنشاء وصفة طبية كاملة مرتبطة بزيارة"""
    Visit_is: int                           # رقم الزيارة السريرية
    PrescriptionNote: Optional[str] = None  # ملاحظات الطبيب العامة على الوصفة
    items: List[PrescriptionItemCreate]     # قائمة الأدوية المضافة للوصفة

class PrescriptionItemResponse(PrescriptionItemCreate):
    """بيانات استجابة بند الدواء بعد الحفظ في قاعدة البيانات"""
    Prescription_item_id: int          # المعرف الأساسي للبند
    Prescription_id: int               # رقم الوصفة التابع لها البند

    model_config = ConfigDict(from_attributes=True)

class PrescriptionResponse(BaseModel):
    """بيانات استجابة الوصفة الطبية الكاملة مع قائمة أدويتها"""
    Prescription_id: int                        # رقم الوصفة
    Visit_is: int                               # رقم الزيارة
    PrescriptionNote: Optional[str] = None      # ملاحظات الطبيب
    items: List[PrescriptionItemResponse] = []  # بنود الأدوية المرتبطة بالوصفة

    model_config = ConfigDict(from_attributes=True)



class PrescriptionItemDetailResponse(BaseModel):
    """تفاصيل بند الدواء الواحد (تُعرض عند الضغط على زر التفاصيل)"""
    Prescription_item_id: int          # الرقم التعريفي للبند في الروشتة
    Medicen_id: int                    # رقم الدواء من جدول الأدوية
    MedicineName: str                  # اسم الدواء (من جدول tbMedicines)
    Strangth: Optional[str] = None     # تركيز الدواء (مثل: 500mg)
    Dosage: str                        # مقدار الجرعة (مثل: قرص واحد)
    Frequncy: str                      # عدد مرات التكرار (مثل: كل 8 ساعات)
    Duration: str                      # مدة الاستخدام (مثل: 5 أيام)
    Instruction: Optional[str] = None  # تعليمات الاستخدام (مثل: بعد الأكل)



class PrescriptionTableResponse(BaseModel):
    """بيانات صف الوصفة الكامل الجاهز للعرض في جدول الواجهة"""
    Prescription_id: int                         # رقم الوصفة الطبية
    Visit_is: int                                # رقم الزيارة المرتبطة بالوصفة
    PatientName: str                             # اسم المريض (من جدول Users)
    DoctorName: str                              # اسم الطبيب المعالج (من جدول Users)
    DoctorSpecialization: Optional[str] = None   # تخصص الطبيب (من جدول tbEmployees)
    PrescriptionNote: Optional[str] = None       # ملاحظات الطبيب على الوصفة
    VisitDate: datetime                          # تاريخ ووقت الزيارة
    MedicinesCount: int                          # إجمالي عدد الأدوية في هذه الوصفة
    items: List[PrescriptionItemDetailResponse] = []  # قائمة تفاصيل الأدوية