const menu = document.querySelectorAll('nav button');
const frames = new Map();

function select(button) {
  const page = button.dataset.page;
  for (const item of menu) item.removeAttribute('aria-current');
  button.setAttribute('aria-current', 'page');
  document.getElementById('current').textContent = button.textContent;

  if (!frames.has(page)) {
    const frame = document.createElement('iframe');
    frame.title = button.textContent;
    frame.src = `pages/${page}.html`;
    frames.set(page, frame);
    document.querySelector('main').append(frame);
  }
  for (const [id, frame] of frames) frame.hidden = id !== page;
}

for (const button of menu) button.addEventListener('click', () => select(button));
select(menu[0]);

window.addEventListener('message', event => {
  const settings = frames.get('settings');
  if (!settings) return;
  if (event.source === settings.contentWindow && event.data === 'host-info') {
    window.external.sendMessage('host-info');
  } else if (typeof event.data === 'string' && event.data.startsWith('C#:')) {
    settings.contentWindow.postMessage(event.data, '*');
  }
});
