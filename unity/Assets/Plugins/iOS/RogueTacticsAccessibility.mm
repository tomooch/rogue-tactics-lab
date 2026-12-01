#import <UIKit/UIKit.h>

extern "C" int RogueTacticsReduceMotionEnabled()
{
    return UIAccessibilityIsReduceMotionEnabled() ? 1 : 0;
}
