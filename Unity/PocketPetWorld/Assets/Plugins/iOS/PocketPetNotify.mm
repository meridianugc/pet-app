// Gentle local reminders for Pocket Pet. Nothing is sent over the network.
#import <Foundation/Foundation.h>
#import <UserNotifications/UserNotifications.h>

extern "C" void PocketPetNotifyAsk()
{
    UNUserNotificationCenter* center = [UNUserNotificationCenter currentNotificationCenter];
    [center requestAuthorizationWithOptions:(UNAuthorizationOptionAlert | UNAuthorizationOptionSound | UNAuthorizationOptionBadge)
                          completionHandler:^(BOOL granted, NSError* _Nullable error) {}];
}

extern "C" void PocketPetNotifyClear()
{
    UNUserNotificationCenter* center = [UNUserNotificationCenter currentNotificationCenter];
    [center removeAllPendingNotificationRequests];
    [center removeAllDeliveredNotifications];
}

extern "C" void PocketPetNotifySchedule(const char* ident, const char* title, const char* body, double seconds)
{
    if (seconds < 5) seconds = 5;
    UNMutableNotificationContent* content = [[UNMutableNotificationContent alloc] init];
    content.title = [NSString stringWithUTF8String:title ? title : ""];
    content.body = [NSString stringWithUTF8String:body ? body : ""];
    content.sound = [UNNotificationSound defaultSound];
    UNTimeIntervalNotificationTrigger* trigger = [UNTimeIntervalNotificationTrigger triggerWithTimeInterval:seconds repeats:NO];
    NSString* identifier = [NSString stringWithUTF8String:ident ? ident : "pocketpet"];
    UNNotificationRequest* request = [UNNotificationRequest requestWithIdentifier:identifier content:content trigger:trigger];
    [[UNUserNotificationCenter currentNotificationCenter] addNotificationRequest:request withCompletionHandler:nil];
}

// Shares a few numbers with the home screen widget through the App Group.
extern "C" void PocketPetWidgetSave(const char* name, int level, double hunger, double fun, double energy, const char* kid, const char* fur, const char* sky)
{
    NSUserDefaults* d = [[NSUserDefaults alloc] initWithSuiteName:@"group.com.meridianugc.pocketpet"];
    if (d == nil) return;
    [d setObject:[NSString stringWithUTF8String:name ? name : ""] forKey:@"name"];
    [d setInteger:level forKey:@"level"];
    [d setDouble:hunger forKey:@"hunger"];
    [d setDouble:fun forKey:@"fun"];
    [d setDouble:energy forKey:@"energy"];
    [d setObject:[NSString stringWithUTF8String:kid ? kid : ""] forKey:@"kid"];
    [d setObject:[NSString stringWithUTF8String:fur ? fur : "F2B57A"] forKey:@"fur"];
    [d setObject:[NSString stringWithUTF8String:sky ? sky : "BFE3F5"] forKey:@"sky"];
    [d setDouble:[[NSDate date] timeIntervalSince1970] forKey:@"savedAt"];
}
