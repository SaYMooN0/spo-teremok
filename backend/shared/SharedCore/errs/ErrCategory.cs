namespace Teremok.SharedCore.errs;

public enum ErrCategory
{
    Validation, 
    Unauthorized, 
    Forbidden, 
    NotFound, 
    Conflict,
    UnsupportedMediaType, 
    PayloadTooLarge, 
    RateLimited, 
    Unexpected
}
