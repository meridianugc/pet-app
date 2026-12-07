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
