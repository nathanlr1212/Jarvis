const v = new Vision(
  document.querySelector('video'),
  document.querySelector('canvas'),
  window.jarvis.call,
  (m, e) => {
    if (e) window.jarvis.call('fault', e.message)
  },
)
window.jarvis.on(({ id }) =>
  v
    .start(id)
    .then((s) => window.jarvis.call('size', s))
    .catch((e) => window.jarvis.call('fault', e.message)),
)
