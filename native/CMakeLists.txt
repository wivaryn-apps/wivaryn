cmake_minimum_required(VERSION 3.21)
project(Wivaryn LANGUAGES CXX)
set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)

if(WIN32)
    if(NOT DEFINED WEBVIEW2_SDK_DIR)
        message(FATAL_ERROR "Set WEBVIEW2_SDK_DIR to the restored WebView2 package's build/native directory.")
    endif()
    add_library(wivaryn_native SHARED
        common.cpp
        platforms/windows/windows.cpp
        platforms/windows/application_windows.cpp
        platforms/windows/tray_windows.cpp)
    target_include_directories(wivaryn_native PRIVATE "${WEBVIEW2_SDK_DIR}/include")
    if(DEFINED WB_TARGET_ARCHITECTURE)
        if(NOT WB_TARGET_ARCHITECTURE MATCHES "^(x64|arm64|x86)$")
            message(FATAL_ERROR "Unsupported Windows target architecture: ${WB_TARGET_ARCHITECTURE}")
        endif()
        set(WV2_ARCH "${WB_TARGET_ARCHITECTURE}")
    elseif(CMAKE_SYSTEM_PROCESSOR MATCHES "ARM64|aarch64" OR CMAKE_GENERATOR_PLATFORM STREQUAL "ARM64")
        set(WV2_ARCH arm64)
    elseif(CMAKE_SIZEOF_VOID_P EQUAL 8)
        set(WV2_ARCH x64)
    else()
        set(WV2_ARCH x86)
    endif()
    target_link_libraries(wivaryn_native PRIVATE
        "${WEBVIEW2_SDK_DIR}/${WV2_ARCH}/WebView2LoaderStatic.lib"
        user32 ole32 oleaut32 shlwapi version shell32 gdi32 gdiplus dwmapi)
    target_compile_definitions(wivaryn_native PRIVATE UNICODE _UNICODE NOMINMAX)
    set_target_properties(wivaryn_native PROPERTIES
        MSVC_RUNTIME_LIBRARY "MultiThreaded$<$<CONFIG:Debug>:Debug>")
elseif(APPLE)
    enable_language(OBJCXX)
    add_library(wivaryn_native SHARED
        common.cpp
        platforms/macos/macos.mm
        platforms/macos/tray_macos.mm)
    target_compile_options(wivaryn_native PRIVATE $<$<COMPILE_LANGUAGE:OBJCXX>:-fobjc-arc>)
    target_link_libraries(wivaryn_native PRIVATE "-framework Cocoa" "-framework WebKit")
    set_target_properties(wivaryn_native PROPERTIES OBJCXX_STANDARD 17)
    if(WIVARYN_BUILD_MACOS_DEVTOOLS)
        if(NOT DEFINED WB_DEVTOOLS_OUTPUT_DIR)
            message(FATAL_ERROR "Set WB_DEVTOOLS_OUTPUT_DIR for the development-only inspector.")
        endif()
        add_library(wivaryn_macos_devtools MODULE platforms/macos/devtools_macos.mm)
        target_compile_options(wivaryn_macos_devtools PRIVATE -fobjc-arc)
        target_link_libraries(wivaryn_macos_devtools PRIVATE "-framework Cocoa" "-framework WebKit")
        set_target_properties(wivaryn_macos_devtools PROPERTIES
            OBJCXX_STANDARD 17
            CXX_VISIBILITY_PRESET hidden
            SUFFIX ".dylib"
            LIBRARY_OUTPUT_DIRECTORY "${WB_DEVTOOLS_OUTPUT_DIR}"
            LIBRARY_OUTPUT_DIRECTORY_RELEASE "${WB_DEVTOOLS_OUTPUT_DIR}")
    endif()
else()
    find_package(PkgConfig REQUIRED)
    pkg_check_modules(WEBKIT REQUIRED IMPORTED_TARGET webkit2gtk-4.1 gtk+-x11-3.0)
    pkg_check_modules(APPINDICATOR REQUIRED IMPORTED_TARGET ayatana-appindicator3-0.1)
    pkg_check_modules(DBUSMENU REQUIRED IMPORTED_TARGET dbusmenu-gtk3-0.4)
    add_library(wivaryn_native SHARED
        common.cpp
        platforms/linux/linux.cpp
        platforms/linux/tray_linux.cpp)
    target_link_libraries(wivaryn_native PRIVATE PkgConfig::WEBKIT PkgConfig::APPINDICATOR PkgConfig::DBUSMENU)
endif()

target_include_directories(wivaryn_native PRIVATE "${CMAKE_CURRENT_SOURCE_DIR}")
set_target_properties(wivaryn_native PROPERTIES
    CXX_VISIBILITY_PRESET hidden
    VISIBILITY_INLINES_HIDDEN YES)
if(DEFINED WB_OUTPUT_DIR)
    set_target_properties(wivaryn_native PROPERTIES
        RUNTIME_OUTPUT_DIRECTORY "${WB_OUTPUT_DIR}"
        LIBRARY_OUTPUT_DIRECTORY "${WB_OUTPUT_DIR}"
        RUNTIME_OUTPUT_DIRECTORY_RELEASE "${WB_OUTPUT_DIR}"
        LIBRARY_OUTPUT_DIRECTORY_RELEASE "${WB_OUTPUT_DIR}")
endif()
