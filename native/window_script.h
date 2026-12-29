#pragma once
#include <string>

inline std::string window_script(const std::string& origin, bool supported, const std::string& token = {}) {
    // Encode the configured authority as data, not JavaScript source.
    std::string encoded;
    constexpr char hex[] = "0123456789ABCDEF";
    for (unsigned char c : origin) {
        encoded += '%';
        encoded += hex[c >> 4];
        encoded += hex[c & 15];
    }
    return ";((origin, supported, token) => {" + std::string(R"JS(
  if (window !== top || !location.href.startsWith(origin)) return;
  const pending = new Map();
  const prefix = 'wd-window-v1:';
  const id = crypto.getRandomValues(new Uint32Array(4)).join('-') + ':';
  let sequence = 0;
  const receive = data => {
    if (typeof data !== 'string' || !data.startsWith(prefix + id)) return;
    const [key, result, ...reason] = data.slice(prefix.length + id.length).split(':');
    const item = pending.get(key);
    if (!item) return;
    pending.delete(key);
    clearTimeout(item.timer);
    if (result === 'error') item.reject(new Error(reason.join(':') || 'Window operation failed'));
    else item.resolve(result === 'ok' ? undefined : result === 'true');
  };
  let send;
  if (supported && token) {
    const handler = window.webkit.messageHandlers.external;
    const post = handler.postMessage.bind(handler);
    send = message => post(token + message);
    window.addEventListener('wd-window-reply', event => receive(event.detail));
  } else if (supported) {
    send = message => chrome.webview.postMessage(message);
    chrome.webview.addEventListener('message', event => receive(event.data));
  }
  async function request(action) {
    if (!supported) throw new DOMException('Requires a standalone window', 'NotSupportedError');
    const key = String(++sequence);
    return new Promise((resolve, reject) => {
      send(prefix + id + key + ':' + action);
      const timer = setTimeout(() => {
        pending.delete(key);
        reject(new Error('Window operation timed out: ' + action));
      }, 10000);
      pending.set(key, {resolve, reject, timer});
    });
  }
  const api = Object.freeze({
    minimize: () => request('minimize'),
    maximize: () => request('maximize'),
    restore: () => request('restore'),
    toggleMaximize: () => request('toggle-maximize'),
    isMaximized: () => request('is-maximized'),
    show: () => request('show'),
    hide: () => request('hide'),
    close: () => request('close'),
    beginDrag: () => request('begin-drag')
  });
  window.wivaryn = {window: api};
  const actions = new Map([
    ['minimize', api.minimize], ['maximize', api.maximize], ['restore', api.restore],
    ['toggle-maximize', api.toggleMaximize], ['close', api.close], ['hide', api.hide], ['show', api.show]
  ]);
  document.addEventListener('click', event => {
    const button = event.target.closest('[data-wivaryn-action]');
    if (!button || event.defaultPrevented) return;
    const action = actions.get(button.dataset.wivarynAction);
    if (!action) return console.error('Unknown window action:', button.dataset.wivarynAction);
    event.preventDefault();
    action().catch(console.error);
  });
  const draggable = event => event.button === 0 && !event.defaultPrevented &&
    event.target.closest('[data-wivaryn-drag]') &&
    !event.target.closest('[data-wivaryn-action],button,a,input,textarea,select,[contenteditable],[data-wivaryn-no-drag]');
  let start;
  document.addEventListener('dblclick', event => {
    if (draggable(event)) api.toggleMaximize().catch(console.error);
  });
  document.addEventListener('mousedown', event => {
    start = draggable(event) ? event : null;
    if (start) event.preventDefault();
  });
  window.addEventListener('mousemove', event => {
    if (!(event.buttons & 1)) start = null;
    if (!start || Math.hypot(event.screenX - start.screenX, event.screenY - start.screenY) < 4) return;
    start = null;
    api.beginDrag().catch(console.error);
  });
  window.addEventListener('mouseup', () => { start = null; });
  window.addEventListener('blur', () => { start = null; });
})(decodeURIComponent(')JS") + encoded + "')," + (supported ? "true" : "false") + ",'" + token + "');";
}
