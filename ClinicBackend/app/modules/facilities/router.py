# from fastapi import APIRouter, Depends, HTTPException, status, Path
# from sqlalchemy.orm import Session
# from typing import List, Optional

# from app.core.database import get_db
# from app.modules.facilities.schemas import (
#     FacilityRegisterRequest,
#     FacilityRegisterResponse,
#     FacilityListItemResponse,
#     FacilityUpdateRequest,
#     FacilityBase,FacilityResponse
# )
# from app.modules.facilities.services import FacilityService,get_facility_service
# from app.modules.auth.dependencies import get_current_user
# from app.modules.facilities.repository import FacilityRepository
from app.modules.permissions.services import PermissionAccessResult





from fastapi import APIRouter, Depends, HTTPException, status, Path
from sqlalchemy.orm import Session
from typing import List, Optional

from app.core.database import get_db

from app.modules.auth.dependencies import (
    get_current_user,    require_update_access,require_permission
)

from app.modules.facilities.schemas import (
    FacilityRegisterRequest,
    FacilityRegisterResponse,
    FacilityListItemResponse,
    FacilityUpdateRequest,
    FacilityBase,
    FacilityResponse,
)

from app.modules.facilities.services import (
    FacilityService,
    get_facility_service,
)

from app.modules.facilities.repository import FacilityRepository
from app.modules.users.models import User




# ==============================================================================
# 1. تهيئة موجه مسارات المنشآت الطبية
# ==============================================================================
router = APIRouter(
    prefix="/facilities",
    tags=["المنشآت الطبية (Facilities)"]
)
# تحديد البادئة /facilities لجميع المسارات في هذا الموديول


# ==============================================================================
# 2. مسار تسجيل منشأة جديدة مع حساب مديرها الإداري
# ==============================================================================
@router.post(
    "/register",
    response_model=FacilityRegisterResponse,
    status_code=status.HTTP_201_CREATED,
    summary="تسجيل منشأة جديدة مع حساب المدير في عملية واحدة"
)
def register_facility(
    data: FacilityRegisterRequest,
    service: FacilityService = Depends(get_facility_service),
):
    """
    مسار عام للتسجيل الذاتي للمنشآت الطبية الجديدة مع إنشاء حساب مديرها
    وربطه تلقائياً بدور FacilityManager.
    """
    return service.register_facility_with_manager(data)



@router.get(
    "/",
    response_model=List[FacilityListItemResponse],
    summary="جلب قائمة المنشآت الطبية مع مدرائها",
)
def get_facilities_list(
    current_user: User = Depends(get_current_user),
    access: PermissionAccessResult = Depends(require_permission("facilities.view_list")),
    service: FacilityService = Depends(get_facility_service),
):
    
    return service.get_facilities_with_manager_list(
        current_facility_id=current_user.FacilityId,
        data_scope=access.data_scope,
    )




@router.get(
    "/{facility_id}",
    response_model=FacilityResponse,
    summary="جلب التفاصيل الكاملة لمنشأة طبية محددة",
)
def get_facility_details(
    facility_id: int = Path(..., gt=0, description="معرف المنشأة المطلوبة"),
    current_user: User = Depends(get_current_user),
    access: PermissionAccessResult = Depends(
        require_permission("facilities.view_details")
    ),
    service: FacilityService = Depends(get_facility_service),
):
    """
    عرض التفاصيل الكاملة لمنشأة محددة بعد التحقق من صلاحية facilities.view_details
    وتطبيق عزل المنشآت حسب النطاق (ALL أو ASSIGNED).
    """
    return service.get_facility_details(
        facility_id=facility_id,
        current_facility_id=current_user.FacilityId,
        data_scope=access.data_scope,
    )







@router.put("/{facility_id}", response_model=FacilityResponse)
def update_facility(
    facility_id: int,
    data: FacilityUpdateRequest,
    update_access: dict = Depends(require_update_access("facilities.update")),
    service: FacilityService = Depends(get_facility_service),
):
    """تحديث بيانات المنشأة مع فحص الصلاحية والنطاق والحقول تلقائياً."""
    return service.update_facility(facility_id, data, update_access)









@router.get(
    "/admin/search",
    summary="بحث واستعراض المنشآت لمدير المنصة",
    description="يتيح لمدير المنصة البحث بالاسم، الكود، الفلترة بالحالة، والترقيم."
)
def search_facilities_endpoint(
    search: Optional[str] = None,
    facility_type: Optional[str] = None,
    status: Optional[str] = None,
    city: Optional[str] = None,
    page: int = 1,
    page_size: int = 20,
    current_user = Depends(get_current_user),  # التوكن الحالي
    service: FacilityService = Depends(get_facility_service)
):
    return service.search_facilities_as_super_admin(
        current_user=current_user,
        search=search,
        facility_type=facility_type,
        status=status,
        city=city,
        page=page,
        page_size=page_size
    )


# @router.get(
#     "/{facility_id}",
#     response_model=FacilityResponse,
#     summary="جلب بيانات منشأة واحدة بالمعرف"
# )
# def get_facility_by_id(
#     facility_id: int = Path(..., ge=1, description="رقم المنشأة"),
#     db: Session = Depends(get_db)
# ):
#     facility = FacilityRepository(db).get_by_id(facility_id)
#     if not facility:
#         raise HTTPException(
#             status_code=status.HTTP_404_NOT_FOUND,
#             detail=f"المنشأة برقم '{facility_id}' غير موجودة."
#         )
#     return FacilityResponse.model_validate(facility)





# #\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\
# @router.get("/_test/permissions/facilities-update")
# def test_facility_update_permission(
#     update_access: dict = Depends(
#         require_update_access("facilities.update")
#     ),
# ):
#     return {
#         "allowed": True,
#         "facility_id": update_access["facility_id"],
#         "role_id": update_access["role_id"],
#         "data_scope": update_access["data_scope"],
#         "allowed_fields": update_access["allowed_fields"],
#     }