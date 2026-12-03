#import <UIKit/UIKit.h>

extern "C" int RogueTacticsReduceMotionEnabled()
{
    return UIAccessibilityIsReduceMotionEnabled() ? 1 : 0;
}

extern "C" void RogueTacticsPlayHaptic(int impact)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        if (UIApplication.sharedApplication.applicationState != UIApplicationStateActive) return;
        static UISelectionFeedbackGenerator *selection;
        static UIImpactFeedbackGenerator *collision;
        if (impact) {
            if (!collision) collision = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleMedium];
            [collision impactOccurred];
        } else {
            if (!selection) selection = [[UISelectionFeedbackGenerator alloc] init];
            [selection selectionChanged];
        }
    });
}
