#pragma once
#include "common.h"
#include <map>
#include <vector>
#include <charconv>

struct SiteResource {
    std::string mime;
    std::vector<unsigned char> bytes;
    std::string file;
};

struct Site {
    std::string dev_origin;
    std::string origin;
    std::map<std::string, SiteResource> resources;

    int add(const char* base, const char* path, const char* mime,
            const unsigned char* bytes, int length, const char* file) {
        if (!base || !path || !mime || length < 0 || (length && !bytes))
            return fail("Invalid site resource.");
        if (origin.empty()) origin = base;
        if (origin != base) return fail("A site is already registered.");
        SiteResource asset{mime, {}, file ? file : ""};
        if (length) asset.bytes.assign(bytes, bytes + length);
        if (!resources.emplace(path, std::move(asset)).second)
            return fail(std::string("Duplicate site resource: ") + path);
        return 1;
    }

    bool contains(const std::string& url) const {
        return !origin.empty() && url.compare(0, origin.size(), origin) == 0;
    }

    bool is_internal(const std::string& url) const {
        return contains(url) || (!dev_origin.empty() && url.compare(0, dev_origin.size(), dev_origin) == 0);
    }

    // WebKit custom scheme tasks do not consistently include Sec-Fetch-Dest.
    std::string pending_document;

    void note_navigation(const std::string& url) {
        pending_document = contains(url) ? url.substr(0, url.find('#')) : "";
    }

    const SiteResource* find_webkit(const std::string& url, bool get) {
        bool document = !pending_document.empty() && pending_document == url.substr(0, url.find('#'));
        if (document) pending_document.clear();
        return find(url, document && get);
    }

    const SiteResource* find(const std::string& url, bool navigation) const {
        if (!contains(url)) return nullptr;
        std::string path;
        for (size_t i = origin.size(); i < url.size() && url[i] != '?' && url[i] != '#'; ++i) {
            if (url[i] != '%') path += url[i];
            else {
                if (i + 2 >= url.size()) return nullptr;
                unsigned int code = 0;
                const char* start = url.data() + i + 1;
                auto decoded = std::from_chars(start, start + 2, code, 16);
                if (decoded.ec != std::errc{} || decoded.ptr != start + 2) return nullptr;
                path += static_cast<char>(code);
                i += 2;
            }
        }
        // Only pre-registered names can resolve; never join request paths to a disk root.
        auto entry = resources.find(path.empty() ? "index.html" : path);
        if (entry == resources.end() && navigation &&
            path != "assets" && path.compare(0, 7, "assets/") != 0 &&
            path != "external" && path.compare(0, 9, "external/") != 0 &&
            path.find('.', path.find_last_of('/') + 1) == std::string::npos)
            entry = resources.find("index.html");
        return entry == resources.end() ? nullptr : &entry->second;
    }
};
