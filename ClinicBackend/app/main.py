
import app.modules.biometrics.models

from app.modules.facilities import models
from app.modules.human_resources import models
from app.modules.subscriptions import models

from app.modules.system_core import models
from app.modules.users import models
from fastapi import FastAPI
from app.core.database import engine, Base



from app.modules.appointments import models
from app.modules.billing import models

from app.modules.laboratories import models
from app.modules.medical_records import models
from app.modules.prescriptions import models
from app.modules.biometrics import models
from app.modules.permissions import models


# # # أمر إنشاء جميع الجداول تلقائياً في قاعدة البيانات
# Base.metadata.create_all(bind=engine)
# print("All tables created successfully !")

# Base.metadata.drop_all(bind=engine)
# print("All tables drop successfully !")





from fastapi import FastAPI
from app.core.database import engine, Base
from app.modules.auth import router as auth_router
from app.modules.users.router import roles_router , user_router,patient_router 
from app.modules.facilities.router import router as facility_router
from app.modules.human_resources.router import  employees_router,shift_router,employeeShift_router
from app.modules.medical_records.router import router_surger, chronic_router, allergies_router, medical_history_router, visits_router
from app.modules.prescriptions.router import   medicines_router,prescriptions_router
from app.modules.subscriptions.router import router as subscriptions_router
from app.modules.laboratories.router import lab_router               # استيراد موجه المختبرات
from app.modules.appointments.router import appointments_router
from app.modules.permissions.router import router as permissions_router


# # إضافة الراوتر مع بقية الراوترات

# أضف هذا الجزء في main.py
from app.core.exceptions import AppException
from fastapi import Request
from fastapi.exceptions import RequestValidationError
from fastapi.responses import JSONResponse





app = FastAPI(title="نظام إدارة المنشآت الطبية", version="1.0.0")

# ربط موجه المصادقة بالتطبيق#
app.include_router(auth_router.router)
app.include_router(roles_router)
app.include_router(user_router)
app.include_router(facility_router)
app.include_router(subscriptions_router)
app.include_router(permissions_router)

app.include_router(employees_router)
app.include_router(employeeShift_router)

app.include_router(shift_router)
app.include_router(patient_router)
app.include_router(router_surger)

app.include_router(chronic_router)
app.include_router(allergies_router)
app.include_router(medical_history_router)
app.include_router(visits_router)
app.include_router(medicines_router)
app.include_router(prescriptions_router)
app.include_router(lab_router)                                       # تسجيل مسارات /lab في التطبيق
app.include_router(appointments_router)




@app.exception_handler(AppException)
async def custom_app_exception_handler(request: Request, exc: AppException):
    """يلتقط أي خطأ يخرج من طبقة الـ Service ويصيغه للفرونت إند بشكل موحد وأنيق"""
    return JSONResponse(
        status_code=exc.status_code,
        content={
            "success": False,
            "error_code": exc.error_code,
            "message": exc.message,
            "detail": exc.message,
        },
    )


@app.exception_handler(RequestValidationError)
async def validation_exception_handler(request: Request, exc: RequestValidationError):
    """صياغة أخطاء التحقق في Pydantic برسالة نصية واضحة متوافقة مع BaseService في WPF."""
    messages = []
    for err in exc.errors():
        msg = err.get("msg", "قيمة غير صالحة")
        if msg.startswith("Value error, "):
            msg = msg.replace("Value error, ", "", 1)
        messages.append(msg)

    combined_message = " | ".join(dict.fromkeys(messages))
    return JSONResponse(
        status_code=422,
        content={
            "success": False,
            "error_code": "VALIDATION_ERROR",
            "message": combined_message,
            "detail": combined_message,
        },
    )


@app.get("/")
def root():
  return {"message": "النظام الطبي يعمل بنجاح"}