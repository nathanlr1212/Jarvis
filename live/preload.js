const { contextBridge, ipcRenderer } = require('electron')
contextBridge.exposeInMainWorld('jarvis', {
  call: (name, data) => ipcRenderer.invoke('live', name, data),
  on: (fn) => ipcRenderer.on('event', (_, ev) => fn(ev)),
  command: (fn) => ipcRenderer.on('command', (_, name) => fn(name)),
})
