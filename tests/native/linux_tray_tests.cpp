// Run in a Linux desktop session with a StatusNotifier host, from the repository root:
// g++ -std=c++17 -I native tests/native/linux_tray_tests.cpp -o /tmp/wivaryn-linux-tray-tests $(pkg-config --cflags --libs gtk+-3.0 ayatana-appindicator3-0.1 dbusmenu-gtk3-0.4)
// /tmp/wivaryn-linux-tray-tests
#include "platforms/linux/tray_linux.cpp"
#include <cassert>
#include <cstdio>

struct Reply {
    bool done = false;
    GVariant* value = nullptr;
    GError* error = nullptr;
};

int main() {
    int selected = 0;
    void* value = wb_tray_create("test", "", 0,
        [](void* context, int id, const char*) { *static_cast<int*>(context) = id; }, &selected);
    if (!value) {
        std::fprintf(stderr, "Tray creation failed: %s\n", wb_error.c_str());
        return 1;
    }
    wb_tray_menu_item items[] = {{1, 0, 2, "Open"}, {2, 0, 2, "Quit"}};
    assert(wb_tray_set_menu(value, items, 2));
    assert(wb_tray_set_click(value, 1));
    auto& tray = *static_cast<Tray*>(value);
    assert(!tray.indicator && tray.menu_server && tray.registration);

    Reply reply;
    g_dbus_connection_call(tray.connection, g_dbus_connection_get_unique_name(tray.connection),
        tray.item_path.c_str(), item_interface, "Activate", g_variant_new("(ii)", 0, 0),
        nullptr, G_DBUS_CALL_FLAGS_NONE, 3000, nullptr,
        [](GObject* object, GAsyncResult* result, gpointer data) {
            auto& reply = *static_cast<Reply*>(data);
            reply.value = g_dbus_connection_call_finish(G_DBUS_CONNECTION(object), result, &reply.error);
            reply.done = true;
        }, &reply);
    while (!reply.done) g_main_context_iteration(nullptr, TRUE);
    if (reply.error) {
        std::fprintf(stderr, "Activation failed: %s\n", reply.error->message);
        g_error_free(reply.error);
        return 1;
    }
    g_variant_unref(reply.value);
    assert(selected == -2);
    wb_tray_menu_item replacement[] = {{3, 0, 2, "Updated"}};
    assert(wb_tray_set_menu(value, replacement, 1));
    GList* children = gtk_container_get_children(GTK_CONTAINER(tray.menu));
    assert(children && !children->next);
    gtk_menu_item_activate(GTK_MENU_ITEM(children->data));
    g_list_free(children);
    assert(selected == 3);
    assert(wb_tray_set_click(value, 0));
    assert(tray.indicator && !tray.registration && !tray.menu_server);
    wb_tray_destroy(value);
    std::puts("PASS: activation, menu replacement, and AppIndicator fallback.");
}
