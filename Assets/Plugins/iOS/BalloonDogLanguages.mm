#import <Foundation/Foundation.h>
#include <string.h>

extern "C" char *BalloonDogPreferredLanguages(void)
{
    @autoreleasepool {
        NSString *tags = [[NSLocale preferredLanguages] componentsJoinedByString:@","];
        // Unity marshals the UTF-8 string and frees this copy.
        return strdup(tags.UTF8String ?: "");
    }
}

extern "C" char *BalloonDogRegionCode(void)
{
    @autoreleasepool {
        NSString *region = [[NSLocale currentLocale] objectForKey:NSLocaleCountryCode];
        return strdup(region.UTF8String ?: "");
    }
}
