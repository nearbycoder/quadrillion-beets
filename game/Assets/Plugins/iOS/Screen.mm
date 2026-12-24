#import <UIKit/UIKit.h>

extern "C" UIViewController *UnityGetGLViewController();

/// Where an iPhone Duo's camera sits in a corner of the screen (kind 0), or where the screen is folded (kind 1).
/// Writes left, top, width and height as shares of the screen.
extern "C" bool BeetsRegion(int kind, float *out)
{
    if (@available(iOS 27.1, *))
    {
        if (![NSThread isMainThread]) return false;
        UIView *v = UnityGetGLViewController().viewIfLoaded;
        if (!v.window || ![v respondsToSelector:@selector(reservedRegionsOfKind:)]) return false;
        CGSize s = v.bounds.size;
        if (s.width < 1 || s.height < 1) return false;
        CGRect best = CGRectZero;
        for (UIViewReservedRegion *r in
             [v reservedRegionsOfKind:kind ? UIViewReservedRegionKind.divisionRegionKind : UIViewReservedRegionKind.occlusionRegionKind])
        {
            CGRect f = r.frame;
            bool side = f.origin.x < 1 || CGRectGetMaxX(f) > s.width - 1, end = f.origin.y < 1 || CGRectGetMaxY(f) > s.height - 1;
            bool small = f.size.width < s.width * .3 && f.size.height < s.height * .3; // not a status bar
            if ((kind || (side && end && small)) && f.size.width * f.size.height >= best.size.width * best.size.height) best = f;
        }
        if (CGRectIsEmpty(best)) return false;
        out[0] = best.origin.x / s.width;
        out[1] = best.origin.y / s.height;
        out[2] = best.size.width / s.width;
        out[3] = best.size.height / s.height;
        return true;
    }
    return false;
}
