from typing import List, Optional                                    # استخدام List و Optional للمعاملات والاستجابات
from fastapi import APIRouter, Depends, Path, Query, Body, status    # استيراد أدوات FastAPI لبناء المسارات
from sqlalchemy.orm import Session                                   # استخدام جلسة قاعدة البيانات

from app.core.database import get_db                                 # دالة فتح وإغلاق جلسة قاعدة البيانات
from app.modules.auth.dependencies import get_current_user           # التحقق من تسجيل الدخول عبر JWT
from app.modules.users.models import User                            # موديل المستخدم الحالي
from app.modules.laboratories.services import LabTestService, LabOrderService # استيراد خدمات المختبر
from app.modules.laboratories.schemas import (
    LabTestCreate,
    LabTestResponse,
    LabOrderCreate,
    LabOrderStatusUpdate,
    LabOrderResultsSubmit,
    LabOrderResponse,
)

lab_router = APIRouter(
    prefix="/lab",                                                   # البادئة الموحدة لجميع مسارات المختبر
    tags=["إدارة المختبرات والفحوصات (Laboratories)"],              # اسم المجموعة في Swagger
)


# ==============================================================================
# 1. مسارات كتالوج الفحوصات (tbLabTests)
# ==============================================================================

@lab_router.get(
    "/tests",
    response_model=List[LabTestResponse],
    status_code=status.HTTP_200_OK,
    summary="جلب جميع الفحوصات المخبرية مع مكوناتها",
)
def get_all_lab_tests(
    db: Session = Depends(get_db),                                   # فتح جلسة قاعدة البيانات
    current_user: User = Depends(get_current_user),                  # التحقق من التوكن
):
    """جلب دليل الفحوصات المخبرية ومؤشراتها لعرضها للطبيب أو المخبري"""
    service = LabTestService(db)                                     # تهيئة خدمة الفحوصات
    return service.get_all_tests()                                   # إرجاع القائمة الكاملة


@lab_router.post(
    "/tests",
    response_model=LabTestResponse,
    status_code=status.HTTP_201_CREATED,
    summary="إضافة فحص مخبري جديد للكتالوج",
)
def create_lab_test(
    data: LabTestCreate = Body(...),                                 # بيانات الفحص ومكوناته
    db: Session = Depends(get_db),                                   # فتح جلسة قاعدة البيانات
    current_user: User = Depends(get_current_user),                  # التحقق من التوكن
):
    """إضافة فحص مخبري جديد مع مكوناته ومعدلاته الطبيعية"""
    service = LabTestService(db)                                     # تهيئة خدمة الفحوصات
    return service.create_test(data)                                 # تنفيذ الإنشاء وإرجاع الفحص


# ==============================================================================
# 2. مسارات طلبات المختبر (tbLabOrders)
# ==============================================================================

@lab_router.get(
    "/orders",
    response_model=List[LabOrderResponse],
    status_code=status.HTTP_200_OK,
    summary="عرض طلبات المختبر (للمخبري أو لملف المريض)",
)
def get_lab_orders(
    order_status: Optional[str] = Query(None, alias="status", description="فلتر الحالة: Pending / SampleCollected / Completed"),
    medical_file_id: Optional[int] = Query(None, description="فلتر برقم الملف الطبي للمريض"),
    db: Session = Depends(get_db),                                   # فتح جلسة قاعدة البيانات
    current_user: User = Depends(get_current_user),                  # المستخدم الحالي لعزل المنشآت
):
    """جلب طلبات المختبر الخاصة بعيادة المستخدم الحالي مع تفاصيل المريض والنتائج"""
    service = LabOrderService(db)                                    # تهيئة خدمة الطلبات
    return service.get_orders(
        current_user=current_user,
        order_status=order_status,
        medical_file_id=medical_file_id,
    )


@lab_router.post(
    "/orders",
    response_model=LabOrderResponse,
    status_code=status.HTTP_201_CREATED,
    summary="إنشاء طلب فحص مخبري جديد من شاشة الطبيب",
)
def create_lab_order(
    data: LabOrderCreate = Body(...),                                # رقم الزيارة وقائمة أرقام التحاليل
    db: Session = Depends(get_db),                                   # فتح جلسة قاعدة البيانات
    current_user: User = Depends(get_current_user),                  # التحقق من التوكن
):
    """إرسال طلب فحوصات مخبرية من الطبيب وربطه بالزيارة الطبية"""
    service = LabOrderService(db)                                    # تهيئة خدمة الطلبات
    return service.create_lab_order(data)                            # حفظ الطلب وبنوده


@lab_router.put(
    "/orders/{lab_order_id}/status",
    response_model=LabOrderResponse,
    status_code=status.HTTP_200_OK,
    summary="تحديث حالة طلب المختبر (مثلاً: سحب العينة)",
)
def update_lab_order_status(
    lab_order_id: int = Path(..., ge=1, description="رقم طلب المختبر"),
    data: LabOrderStatusUpdate = Body(...),                          # الحالة الجديدة للطلب
    db: Session = Depends(get_db),                                   # فتح جلسة قاعدة البيانات
    current_user: User = Depends(get_current_user),                  # التحقق من التوكن
):
    """تحديث حالة طلب المختبر من قِبل فني المختبر"""
    service = LabOrderService(db)                                    # تهيئة خدمة الطلبات
    return service.update_order_status(lab_order_id, data)           # تحديث الحالة وإرجاع الطلب


# ==============================================================================
# 3. مسار إدخال واعتماد النتائج (tbLabResults)
# ==============================================================================

@lab_router.post(
    "/orders/{lab_order_id}/results",
    response_model=LabOrderResponse,
    status_code=status.HTTP_200_OK,
    summary="إدخال واعتماد نتائج طلب المختبر",
)
def submit_lab_order_results(
    lab_order_id: int = Path(..., ge=1, description="رقم طلب المختبر"),
    data: LabOrderResultsSubmit = Body(...),                         # قائمة النتائج المدخلة
    db: Session = Depends(get_db),                                   # فتح جلسة قاعدة البيانات
    current_user: User = Depends(get_current_user),                  # التحقق من التوكن
):
    """حفظ نتائج التحاليل في tbLabResults وإكمال الطلب ليظهر للطبيب"""
    service = LabOrderService(db)                                    # تهيئة خدمة الطلبات
    return service.submit_order_results(lab_order_id, data, current_user) # تمرير المخبري لحفظ رقمه في verified_by