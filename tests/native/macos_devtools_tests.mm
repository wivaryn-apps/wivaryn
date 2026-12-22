// clang++ -std=c++17 -fobjc-arc -I native tests/native/macos_devtools_tests.mm -framework Cocoa -framework WebKit -o /tmp/wivaryn-devtools-tests
// Run in a graphical session with the inspector dylib path as the first argument.
#include "common.cpp"
#include "platforms/macos/macos.mm"
#include <cassert>
#include <iostream>

int main(int argc, char** argv) {
    assert(argc == 2);
    @autoreleasepool {
        unsetenv("WIVARYN_MACOS_DEVTOOLS_LIBRARY");
        assert(!wb_macos_set_developer_tools_library(nullptr));
        assert(!wb_macos_set_developer_tools_library(""));
        assert(wb_macos_set_developer_tools_library(argv[1]));
        auto callback = [](void*, int, const char*) {};
        void* value = wb_create(nullptr, "DevTools regression", 320, 240, 1, 1, "", callback, nullptr);
        if (!value) std::cerr << wb_last_error() << std::endl;
        assert(value);
        auto& state = browser(value);
        assert(state.developer_tools_library);
        assert(state.developer_tools_shortcut);
        assert(state.developer_tools_monitor);
        assert(!state.developer_tools_shortcut((__bridge void*)state.view));
        for (int i = 0; i < 120; ++i) wb_poll(value, 1);
        wb_close(value);
        wb_destroy(value);
        value = wb_create(nullptr, "Without DevTools", 320, 240, 0, 1, "", callback, nullptr);
        assert(value);
        assert(!browser(value).developer_tools_library);
        assert(!browser(value).developer_tools_monitor);
        wb_close(value);
        wb_destroy(value);
        std::cout << "DevTools path, inspector and shortcut registration passed" << std::endl;
    }
}
