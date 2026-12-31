#import <UIKit/UIKit.h>

extern "C" {
    /// Opens DesignLens's page inside iOS Settings so the user can grant Camera permission.
    void _DesignLensOpenAppSettings() {
        dispatch_async(dispatch_get_main_queue(), ^{
            NSURL *settingsUrl = [NSURL URLWithString:UIApplicationOpenSettingsURLString];
            if (settingsUrl != nil && [[UIApplication sharedApplication] canOpenURL:settingsUrl]) {
                [[UIApplication sharedApplication] openURL:settingsUrl options:@{} completionHandler:nil];
            }
        });
    }
}
