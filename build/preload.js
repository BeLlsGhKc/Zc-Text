// 预加载脚本（安全沙箱）
// 如果需要与主进程通信，可以在这里暴露 API

const { contextBridge } = require('electron')

// 暴露安全的 API 给渲染进程
contextBridge.exposeInMainWorld('electronAPI', {
  platform: process.platform,
  versions: {
    node: process.versions.node,
    electron: process.versions.electron,
    chrome: process.versions.chrome
  }
})
