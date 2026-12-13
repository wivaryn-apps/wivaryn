#import <Cocoa/Cocoa.h>
#import <WebKit/WebKit.h>

@interface WKWebView (WivarynDevelopmentInspector)
- (id)_inspector;
@end

@interface NSObject (WivarynDevelopmentInspector)
- (BOOL)isVisible;
- (void)show;
- (void)close;
@end

extern "C" __attribute__((visibility("default")))
const char* wb_macos_toggle_developer_tools(void* webview) {
    WKWebView* view = (__bridge WKWebView*)webview;
    if (![view respondsToSelector:@selector(_inspector)])
        return "WebKit does not provide the development inspector.";
    id inspector = [view _inspector];
    if (!inspector || ![inspector respondsToSelector:@selector(isVisible)] ||
        ![inspector respondsToSelector:@selector(show)] ||
        ![inspector respondsToSelector:@selector(close)])
        return "WebKit's development inspector is unavailable.";
    if ([inspector isVisible])
        [inspector close];
    else
        [inspector show];
    return nullptr;
}
