from fastapi import APIRouter, Depends, Path                         # استيراد أدوات FastAPI لبناء المسارات
from fastapi.security import OAuth2PasswordRequestForm               # استيراد نموذج OAuth2 لـ Swagger
from sqlalchemy.orm import Session                                   # استيراد جلسة SQLAlchemy

from app.core.database import get_db                                 # دالة فتح جلسة قاعدة البيانات
from app.modules.users.models import User                            # استيراد موديل المستخدم
from app.modules.auth.dependencies import get_current_user           # استيراد دالة التحقق من المستخدم الحالي
from app.modules.auth.schemas import Token, LoginRequest             # استيراد مخططات الدخول والتوكن
from app.modules.auth.services import AuthService                    # استيراد خدمة المصادقة الجديدة

router = APIRouter(
    prefix="/auth",                                                  # البادئة الموحدة لمسارات المصادقة
    tags=["المصادقة والتوثيق (Authentication)"]                      # اسم المجموعة في Swagger
)


@router.post(
    "/token",
    response_model=Token,
    summary="تسجيل الدخول لتوثيق Swagger UI"
)
def login_for_swagger_token(
    form_data: OAuth2PasswordRequestForm = Depends(),                # بيانات نموذج OAuth2 من Swagger
    db: Session = Depends(get_db),                                   # فتح جلسة قاعدة البيانات
):
    """مسار مخصص لزر Authorize في Swagger UI"""
    return AuthService(db).login_for_token(form_data.username, form_data.password) # تنفيذ الدخول وإصدار التوكن


@router.post(
    "/login",
    response_model=Token,
    summary="تسجيل الدخول القياسي عبر JSON"
)
def login(
    login_data: LoginRequest,                                        # بيانات الدخول المرسلة بصيغة JSON
    db: Session = Depends(get_db),                                   # فتح جلسة قاعدة البيانات
):
    """مسار تسجيل الدخول المباشر المخصص لتطبيق WPF والموبايل"""
    return AuthService(db).login_for_token(login_data.username, login_data.password) # تنفيذ الدخول وإرجاع التوكن والمنشأة


@router.post(
    "/switch-facility/{facility_id}",
    response_model=Token,
    summary="التبديل إلى منشأة طبية أخرى وإصدار توكن جديد"
)
def switch_facility(
    facility_id: int = Path(..., ge=1, description="معرف المنشأة المطلوب الانتقال إليها"), # رقم المنشأة المستهدفة
    current_user: User = Depends(get_current_user),                  # التحقق من المستخدم الحالي عبر التوكن
    db: Session = Depends(get_db),                                   # فتح جلسة قاعدة البيانات
):
    """إصدار توكن جديد للمستخدم للعمل ضمن منشأة أخرى مرتبط بها"""
    return AuthService(db).switch_facility(current_user, facility_id) # تنفيذ التبديل وإرجاع التوكن الجديد