const hint = document.getElementById('hint');
const initialHint = hint.textContent;
const maximize = document.getElementById('maximize');

async function updateWindowState() {
  const maximized = await wivaryn.window.isMaximized();
  document.body.classList.toggle('maximized', maximized);
  maximize.title = maximized ? '还原' : '最大化';
  maximize.setAttribute('aria-label', maximize.title);
  document.getElementById('maximize-icon').setAttribute('d', maximized
    ? 'M3.5 1.5h7v7h-2M1.5 3.5h7v7h-7z' : 'M1.5 1.5h9v9h-9z');
}

function refreshWindowState() {
  updateWindowState().catch(error => { hint.textContent = `读取窗口状态失败：${error.message}`; });
}

if (window.wivaryn) {
  refreshWindowState();
  window.addEventListener('resize', refreshWindowState);
  window.addEventListener('focus', refreshWindowState);
} else {
  hint.textContent = '请在 Wivaryn 桌面窗口中体验标题栏操作。';
}

// WebView2 only: the native system menu and explicit resize handles are Windows extensions.
if (window.chrome?.webview && window.wivaryn) {
  document.getElementById('menu-tip').hidden = false;
  document.querySelector('[data-wivaryn-drag]').addEventListener('contextmenu', event => {
    event.preventDefault();
    window.external.sendMessage('system-menu');
  });

  let start;
  for (const edge of ['left', 'right', 'top', 'bottom', 'top-left', 'top-right', 'bottom-left', 'bottom-right']) {
    const handle = document.createElement('div');
    handle.className = `resize ${edge}`;
    handle.addEventListener('mousedown', event => {
      if (event.button === 0) start = { x: event.screenX, y: event.screenY, edge };
    });
    document.body.append(handle);
  }
  window.addEventListener('mousemove', event => {
    if (!(event.buttons & 1)) start = null;
    if (!start || Math.abs(event.screenX - start.x) + Math.abs(event.screenY - start.y) < 3) return;
    window.external.sendMessage('resize-' + start.edge);
    start = null;
  });
  window.addEventListener('mouseup', () => { start = null; });
  window.addEventListener('blur', () => { start = null; });
}

document.getElementById('new-chat').addEventListener('click', () => {
  const input = document.getElementById('input');
  input.value = '';
  hint.textContent = initialHint;
  input.focus();
});
document.getElementById('send').addEventListener('click', () => {
  hint.textContent = '这是界面演示，未连接 AI 服务，消息不会发送。';
});
