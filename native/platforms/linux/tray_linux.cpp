#include "tray_menu.h"
#include <gtk/gtk.h>
#include <libayatana-appindicator/app-indicator.h>
#include <libdbusmenu-glib/server.h>
#include <libdbusmenu-gtk/parser.h>
#include <memory>
#include <unordered_map>

namespace {
struct Tray {
    AppIndicator* indicator = nullptr;
    GtkWidget* menu = nullptr;
    wb_callback callback;
    void* context;
    std::string id;
    std::string tooltip;
    std::string icon;
    std::string item_path;
    std::string menu_path;
    GDBusConnection* connection = nullptr;
    DbusmenuServer* menu_server = nullptr;
    guint registration = 0;
    guint watch = 0;
    bool needs_registration = false;
};

struct Command {
    Tray* tray;
    int id;
    bool checked;
};

constexpr const char* item_interface = "org.kde.StatusNotifierItem";
constexpr const char* watcher_name = "org.kde.StatusNotifierWatcher";
constexpr const char* watcher_path = "/StatusNotifierWatcher";
constexpr const char* item_xml = R"xml(
<node><interface name="org.kde.StatusNotifierItem">
 <method name="Activate"><arg type="i" direction="in"/><arg type="i" direction="in"/></method>
 <method name="ContextMenu"><arg type="i" direction="in"/><arg type="i" direction="in"/></method>
 <method name="SecondaryActivate"><arg type="i" direction="in"/><arg type="i" direction="in"/></method>
 <method name="Scroll"><arg type="i" direction="in"/><arg type="s" direction="in"/></method>
 <property name="Category" type="s" access="read"/><property name="Id" type="s" access="read"/>
 <property name="Title" type="s" access="read"/><property name="Status" type="s" access="read"/>
 <property name="WindowId" type="u" access="read"/><property name="ItemIsMenu" type="b" access="read"/>
 <property name="IconName" type="s" access="read"/><property name="IconPixmap" type="a(iiay)" access="read"/>
 <property name="OverlayIconName" type="s" access="read"/><property name="OverlayIconPixmap" type="a(iiay)" access="read"/>
 <property name="AttentionIconName" type="s" access="read"/><property name="AttentionIconPixmap" type="a(iiay)" access="read"/>
 <property name="AttentionMovieName" type="s" access="read"/><property name="ToolTip" type="(sa(iiay)ss)" access="read"/>
 <property name="Menu" type="o" access="read"/>
 <signal name="NewIcon"/><signal name="NewTitle"/><signal name="NewToolTip"/>
</interface></node>)xml";

GVariant* empty_pixmaps() {
    return g_variant_new_array(G_VARIANT_TYPE("(iiay)"), nullptr, 0);
}

GVariant* item_property(GDBusConnection*, const gchar*, const gchar*, const gchar*,
    const gchar* property, GError**, gpointer data) {
    auto& tray = *static_cast<Tray*>(data);
    if (g_str_equal(property, "Category")) return g_variant_new_string("ApplicationStatus");
    if (g_str_equal(property, "Id")) return g_variant_new_string(tray.id.c_str());
    if (g_str_equal(property, "Title")) return g_variant_new_string(tray.tooltip.c_str());
    if (g_str_equal(property, "Status")) return g_variant_new_string("Active");
    if (g_str_equal(property, "WindowId")) return g_variant_new_uint32(0);
    if (g_str_equal(property, "ItemIsMenu")) return g_variant_new_boolean(FALSE);
    if (g_str_equal(property, "IconName")) return g_variant_new_string(tray.icon.c_str());
    if (g_str_equal(property, "Menu")) return g_variant_new_object_path(tray.menu_path.c_str());
    if (g_str_equal(property, "ToolTip"))
        return g_variant_new("(s@a(iiay)ss)", "", empty_pixmaps(), tray.tooltip.c_str(), "");
    if (g_str_has_suffix(property, "Pixmap")) return empty_pixmaps();
    return g_variant_new_string("");
}

void item_method(GDBusConnection*, const gchar*, const gchar*, const gchar*, const gchar* method,
    GVariant*, GDBusMethodInvocation* invocation, gpointer data) {
    auto& tray = *static_cast<Tray*>(data);
    if (g_str_equal(method, "Activate"))
        tray.callback(tray.context, -2, "");
    else if (g_str_equal(method, "ContextMenu"))
        gtk_menu_popup_at_pointer(GTK_MENU(tray.menu), nullptr);
    g_dbus_method_invocation_return_value(invocation, nullptr);
}

const GDBusInterfaceVTable item_vtable = {item_method, item_property, nullptr, {nullptr}};

bool register_item(Tray& tray) {
    GError* error = nullptr;
    auto* reply = g_dbus_connection_call_sync(tray.connection, watcher_name, watcher_path,
        watcher_name, "RegisterStatusNotifierItem", g_variant_new("(s)", tray.item_path.c_str()),
        nullptr, G_DBUS_CALL_FLAGS_NONE, 3000, nullptr, &error);
    if (!reply) {
        fail(error ? error->message : "Could not register the tray item.");
        if (error) g_error_free(error);
        return false;
    }
    g_variant_unref(reply);
    return true;
}

void watcher_appeared(GDBusConnection*, const gchar*, const gchar*, gpointer data) {
    auto& tray = *static_cast<Tray*>(data);
    if (!tray.needs_registration) return;
    tray.needs_registration = false;
    if (!register_item(tray)) tray.callback(tray.context, 0, wb_error.c_str());
}

void watcher_vanished(GDBusConnection*, const gchar*, gpointer data) {
    static_cast<Tray*>(data)->needs_registration = true;
}

void stop_item(Tray& tray) {
    if (tray.watch) g_bus_unwatch_name(tray.watch);
    tray.watch = 0;
    if (tray.registration) g_dbus_connection_unregister_object(tray.connection, tray.registration);
    tray.registration = 0;
    if (tray.menu_server) g_object_unref(tray.menu_server);
    tray.menu_server = nullptr;
    if (tray.connection) g_object_unref(tray.connection);
    tray.connection = nullptr;
}

bool start_item(Tray& tray) {
    GError* error = nullptr;
    tray.connection = g_bus_get_sync(G_BUS_TYPE_SESSION, nullptr, &error);
    if (!tray.connection) {
        fail(error ? error->message : "No D-Bus session bus is available.");
        if (error) g_error_free(error);
        return false;
    }
    auto* info = g_dbus_node_info_new_for_xml(item_xml, &error);
    if (!info) {
        fail(error ? error->message : "Could not create the tray D-Bus interface.");
        if (error) g_error_free(error);
        stop_item(tray);
        return false;
    }
    tray.registration = g_dbus_connection_register_object(tray.connection, tray.item_path.c_str(),
        info->interfaces[0], &item_vtable, &tray, nullptr, &error);
    g_dbus_node_info_unref(info);
    if (!tray.registration) {
        fail(error ? error->message : "Could not export the tray D-Bus interface.");
        if (error) g_error_free(error);
        stop_item(tray);
        return false;
    }
    tray.menu_server = dbusmenu_server_new(tray.menu_path.c_str());
    if (!tray.menu_server) {
        fail("Could not create the tray D-Bus menu.");
        stop_item(tray);
        return false;
    }
    auto* root = dbusmenu_gtk_parse_menu_structure(tray.menu);
    if (!root) {
        fail("Could not export the tray menu.");
        stop_item(tray);
        return false;
    }
    dbusmenu_server_set_root(tray.menu_server, root);
    g_object_unref(root);
    if (!register_item(tray)) {
        stop_item(tray);
        return false;
    }
    tray.needs_registration = false;
    tray.watch = g_bus_watch_name_on_connection(tray.connection, watcher_name,
        G_BUS_NAME_WATCHER_FLAGS_NONE, watcher_appeared, watcher_vanished, &tray, nullptr);
    return true;
}

bool start_indicator(Tray& tray) {
    tray.indicator = app_indicator_new(tray.id.c_str(), tray.icon.c_str(),
        APP_INDICATOR_CATEGORY_APPLICATION_STATUS);
    if (!tray.indicator) {
        fail("Could not create an Ayatana AppIndicator.");
        return false;
    }
    app_indicator_set_menu(tray.indicator, GTK_MENU(tray.menu));
    app_indicator_set_title(tray.indicator, tray.tooltip.c_str());
    app_indicator_set_icon_full(tray.indicator, tray.icon.c_str(), tray.tooltip.c_str());
    app_indicator_set_status(tray.indicator, APP_INDICATOR_STATUS_ACTIVE);
    return true;
}

void notify_item(Tray& tray, const char* signal) {
    GError* error = nullptr;
    if (!g_dbus_connection_emit_signal(tray.connection, nullptr, tray.item_path.c_str(),
            item_interface, signal, nullptr, &error)) {
        tray.callback(tray.context, 0, error ? error->message : "Could not update the tray item.");
        if (error) g_error_free(error);
    }
}

bool validate_image(const char* path) {
    if (!*path) return true;
    GError* error = nullptr;
    auto* image = gdk_pixbuf_new_from_file(path, &error);
    if (!image) {
        fail(error ? error->message : "Could not decode the tray image.");
        if (error) g_error_free(error);
        return false;
    }
    g_object_unref(image);
    return true;
}

bool has_tray_host() {
    GError* error = nullptr;
    auto* connection = g_bus_get_sync(G_BUS_TYPE_SESSION, nullptr, &error);
    if (!connection) {
        fail(error ? error->message : "No D-Bus session bus is available.");
        if (error) g_error_free(error);
        return false;
    }
    auto* result = g_dbus_connection_call_sync(connection, "org.freedesktop.DBus",
        "/org/freedesktop/DBus", "org.freedesktop.DBus", "NameHasOwner",
        g_variant_new("(s)", "org.kde.StatusNotifierWatcher"), G_VARIANT_TYPE("(b)"),
        G_DBUS_CALL_FLAGS_NONE, 3000, nullptr, &error);
    g_object_unref(connection);
    if (!result) {
        fail(error ? error->message : "Could not query the StatusNotifier host.");
        if (error) g_error_free(error);
        return false;
    }
    gboolean present = FALSE;
    g_variant_get(result, "(b)", &present);
    g_variant_unref(result);
    if (!present) {
        fail("No StatusNotifierWatcher is available. Enable an AppIndicator/StatusNotifier desktop tray host.");
        return false;
    }
    return true;
}

void activate(GtkMenuItem* item, gpointer data) {
    auto& command = *static_cast<Command*>(data);
    if (!gtk_widget_is_sensitive(GTK_WIDGET(item))) return;
    if (GTK_IS_CHECK_MENU_ITEM(item))
        gtk_check_menu_item_set_active(GTK_CHECK_MENU_ITEM(item), command.checked);
    command.tray->callback(command.tray->context, command.id, "");
}
}

WB_EXPORT void* WB_CALL wb_tray_create(const char* tooltip, const char* icon_path,
    int, wb_callback callback, void* context) {
    if (!gdk_display_get_default()) gdk_set_allowed_backends("x11,*");
    if (!gtk_init_check(nullptr, nullptr)) { fail("GTK tray initialization requires a graphical display."); return nullptr; }
    if (!has_tray_host()) return nullptr;
    if (!validate_image(icon_path)) return nullptr;
    static unsigned long next_id = 0;
    auto tray = std::make_unique<Tray>();
    auto sequence = std::to_string(++next_id);
    tray->id = "wpfdevelopers-tray-" + sequence;
    tray->tooltip = tooltip;
    tray->icon = *icon_path ? icon_path : "applications-internet";
    tray->item_path = "/org/wivaryn/Tray" + sequence;
    tray->menu_path = tray->item_path + "/Menu";
    tray->callback = callback;
    tray->context = context;
    tray->menu = gtk_menu_new();
    g_object_ref_sink(tray->menu);
    if (!start_indicator(*tray)) {
        gtk_widget_destroy(tray->menu);
        g_object_unref(tray->menu);
        return nullptr;
    }
    return tray.release();
}

WB_EXPORT int WB_CALL wb_tray_set_menu(void* value, const wb_tray_menu_item* items, int count) {
    if (!validate_tray_menu(items, count)) return 0;
    auto& tray = *static_cast<Tray*>(value);
    GtkWidget* root = gtk_menu_new();
    g_object_ref_sink(root);
    std::unordered_map<int, GtkWidget*> parents{{0, root}};
    for (int i = 0; i < count; ++i) {
        const auto& item = items[i];
        auto parent = parents.find(item.parent_id);
        if (parent == parents.end()) {
            gtk_widget_destroy(root);
            g_object_unref(root);
            return fail("Invalid tray submenu parent.");
        }
        GtkWidget* entry;
        if (item.flags & 1) entry = gtk_separator_menu_item_new();
        else if (item.flags & 4) {
            entry = gtk_check_menu_item_new_with_label(item.text);
            gtk_check_menu_item_set_active(GTK_CHECK_MENU_ITEM(entry), (item.flags & 8) != 0);
        } else entry = gtk_menu_item_new_with_label(item.text);
        gtk_widget_set_sensitive(entry, (item.flags & 2) != 0);
        gtk_menu_shell_append(GTK_MENU_SHELL(parent->second), entry);
        if (i + 1 < count && items[i + 1].parent_id == item.id) {
            GtkWidget* submenu = gtk_menu_new();
            gtk_menu_item_set_submenu(GTK_MENU_ITEM(entry), submenu);
            parents.emplace(item.id, submenu);
        } else if (!(item.flags & 1) && (item.flags & 2)) {
            auto* command = new Command{&tray, item.id, (item.flags & 8) != 0};
            g_signal_connect_data(entry, "activate", G_CALLBACK(activate), command,
                +[](gpointer data, GClosure*) { delete static_cast<Command*>(data); }, GConnectFlags(0));
        }
    }
    gtk_widget_show_all(root);
    if (tray.indicator) app_indicator_set_menu(tray.indicator, GTK_MENU(root));
    else {
        auto* menu_root = dbusmenu_gtk_parse_menu_structure(root);
        if (!menu_root) {
            gtk_widget_destroy(root);
            g_object_unref(root);
            return fail("Could not export the tray menu.");
        }
        dbusmenu_server_set_root(tray.menu_server, menu_root);
        g_object_unref(menu_root);
    }
    gtk_widget_destroy(tray.menu);
    g_object_unref(tray.menu);
    tray.menu = root;
    return 1;
}

WB_EXPORT int WB_CALL wb_tray_set_click(void* value, int enabled) {
    if (enabled != 0 && enabled != 1) return fail("Invalid tray click flag.");
    auto& tray = *static_cast<Tray*>(value);
    if (enabled && tray.indicator) {
        if (!start_item(tray)) return 0;
        app_indicator_set_status(tray.indicator, APP_INDICATOR_STATUS_PASSIVE);
        g_object_unref(tray.indicator);
        tray.indicator = nullptr;
    } else if (!enabled && !tray.indicator) {
        if (!start_indicator(tray)) return 0;
        stop_item(tray);
    }
    return 1;
}

WB_EXPORT int WB_CALL wb_tray_set_tooltip(void* value, const char* tooltip) {
    auto& tray = *static_cast<Tray*>(value);
    tray.tooltip = tooltip;
    if (tray.indicator) {
        app_indicator_set_title(tray.indicator, tooltip);
        app_indicator_set_icon_full(tray.indicator, tray.icon.c_str(), tooltip);
    } else {
        notify_item(tray, "NewTitle");
        notify_item(tray, "NewToolTip");
    }
    return 1;
}

WB_EXPORT int WB_CALL wb_tray_set_icon(void* value, const char* path, int) {
    if (!validate_image(path)) return 0;
    auto& tray = *static_cast<Tray*>(value);
    tray.icon = *path ? path : "applications-internet";
    if (tray.indicator)
        app_indicator_set_icon_full(tray.indicator, tray.icon.c_str(), tray.tooltip.c_str());
    else notify_item(tray, "NewIcon");
    return 1;
}

WB_EXPORT void WB_CALL wb_tray_destroy(void* value) {
    auto* tray = static_cast<Tray*>(value);
    if (tray->indicator) {
        app_indicator_set_status(tray->indicator, APP_INDICATOR_STATUS_PASSIVE);
        g_object_unref(tray->indicator);
    } else stop_item(*tray);
    gtk_widget_destroy(tray->menu);
    g_object_unref(tray->menu);
    delete tray;
}
