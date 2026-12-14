# app/modules/subscriptions/router.py
from typing import List, Optional
from fastapi import APIRouter, Depends, status
from sqlalchemy.orm import Session

from app.core.database import get_db
from app.modules.auth.dependencies import get_current_user  # تأكد من مطابقة مسار دالة المستخدم الحالي في مشروعك
from app.modules.subscriptions.services import PlanService, SubscriptionService
from app.modules.subscriptions.schemas import (
    PlanCreate,
    PlanUpdate,
    PlanResponse,
    PlanPriceCreate,
    PlanPriceUpdate,
    PlanPriceResponse,
    SubscriptionCreate,
    SubscriptionStatusUpdate,
    SubscriptionRenewRequest,
    SubscriptionResponse,
    SubscriptionHistoryResponse,
)

router = APIRouter(
    prefix="/subscriptions",
    tags=["الباقات والاشتراكات (Plans & Subscriptions)"],
)


# ==============================================================================
# 1. نقاط نهاية الباقات (Plans)
# ==============================================================================
@router.post("/plans", response_model=PlanResponse, status_code=status.HTTP_201_CREATED)
def create_plan(
    data: PlanCreate,
    db: Session = Depends(get_db),
    current_user=Depends(get_current_user),
):
    """إنشاء باقة جديدة مع أسعارها (شهري/سنوي) في عملية واحدة."""
    return PlanService(db).create_plan_with_prices(data)


@router.get("/plans", response_model=List[PlanResponse])
def list_plans(
    db: Session = Depends(get_db),
    current_user=Depends(get_current_user),
):
    """عرض جميع الباقات المتاحة مع قائمة أسعار كل باقة."""
    return PlanService(db).get_all_plans()


@router.put("/plans/{plan_id}", response_model=PlanResponse)
def update_plan(
    plan_id: int,
    data: PlanUpdate,
    db: Session = Depends(get_db),
    current_user=Depends(get_current_user),
):
    """تعديل البيانات الأساسية لباقة موجودة."""
    return PlanService(db).update_plan(plan_id, data)


# ==============================================================================
# 2. نقاط نهاية أسعار الباقات (Plan Prices)
# ==============================================================================
@router.get("/plan-prices", response_model=List[PlanPriceResponse])
def list_plan_prices(
    plan_id: Optional[int] = None,
    db: Session = Depends(get_db),
    current_user=Depends(get_current_user),
):
    """عرض أسعار الباقات (مع إمكانية التصفية لباقة محددة)."""
    return PlanService(db).get_prices(plan_id)


@router.post("/plan-prices", response_model=PlanPriceResponse, status_code=status.HTTP_201_CREATED)
def add_plan_price(
    data: PlanPriceCreate,
    db: Session = Depends(get_db),
    current_user=Depends(get_current_user),
):
    """إضافة سعر جديد لباقة موجودة مسبقاً."""
    return PlanService(db).add_price_to_plan(data)


@router.put("/plan-prices/{price_id}", response_model=PlanPriceResponse)
def update_plan_price(
    price_id: int,
    data: PlanPriceUpdate,
    db: Session = Depends(get_db),
    current_user=Depends(get_current_user),
):
    """تعديل سعر باقة موجود."""
    return PlanService(db).update_plan_price(price_id, data)


# ==============================================================================
# 3. نقاط نهاية اشتراكات المنشآت وسجل التغييرات (Subscriptions & History)
# ==============================================================================
@router.post("/", response_model=SubscriptionResponse, status_code=status.HTTP_201_CREATED)
def create_subscription(
    data: SubscriptionCreate,
    db: Session = Depends(get_db),
    current_user=Depends(get_current_user),
):
    """تفعيل اشتراك جديد لمنشأة طبية وتسجيل أول حركة في السجل التاريخي."""
    return SubscriptionService(db).create_subscription(data, current_user)


@router.get("/", response_model=List[SubscriptionResponse])
def list_subscriptions(
    facility_id: Optional[int] = None,
    status: Optional[str] = None,
    db: Session = Depends(get_db),
    current_user=Depends(get_current_user),
):
    """عرض جميع اشتراكات المنشآت مع إمكانية التصفية حسب المنشأة أو الحالة."""
    return SubscriptionService(db).get_all_subscriptions(facility_id, status)


@router.put("/{subscription_id}/status", response_model=SubscriptionResponse)
def update_subscription_status(
    subscription_id: int,
    data: SubscriptionStatusUpdate,
    db: Session = Depends(get_db),
    current_user=Depends(get_current_user),
):
    """تغيير حالة الاشتراك (Active / Suspended / Cancelled) وتوثيق السبب في السجل."""
    return SubscriptionService(db).change_subscription_status(subscription_id, data, current_user)


@router.put("/{subscription_id}/renew", response_model=SubscriptionResponse)
def renew_subscription(
    subscription_id: int,
    data: SubscriptionRenewRequest,
    db: Session = Depends(get_db),
    current_user=Depends(get_current_user),
):
    """تجديد اشتراك منشأة (وتمديد تاريخ الانتهاء) مع التوثيق في السجل."""
    return SubscriptionService(db).renew_subscription(subscription_id, data, current_user)


@router.get("/{subscription_id}/history", response_model=List[SubscriptionHistoryResponse])
def get_subscription_history(
    subscription_id: int,
    db: Session = Depends(get_db),
    current_user=Depends(get_current_user),
):
    """عرض السجل التاريخي الكامل للتغييرات التي تمت على اشتراك محدد."""
    return SubscriptionService(db).get_subscription_history(subscription_id)


@router.get("/history/all", response_model=List[SubscriptionHistoryResponse])
def list_all_subscription_history(
    db: Session = Depends(get_db),                                            # حقن جلسة قاعدة البيانات
    current_user=Depends(get_current_user),                                   # التحقق من تسجيل دخول المستخدم وصحة التوكن
):
    """
    نقطة نهاية لعرض سجل جميع تغييرات حالات الاشتراكات في النظام (التفعيل، التجديد، الإيقاف، الإلغاء).
    """
    return SubscriptionService(db).get_all_history()                          # تمرير الجلسة للخدمة وإرجاع القائمة كـ JSON