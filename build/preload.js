// 预加载脚本（安全沙箱）
// 如果需要与主进程通信，可以在这里暴露 API

const { contextBridge, ipcRenderer } = require('electron')

// 暴露安全的 API 给渲染进程
contextBridge.exposeInMainWorld('electronAPI', {
  platform: process.platform,
  versions: {
    node: process.versions.node,
    electron: process.versions.electron,
    chrome: process.versions.chrome
  },
  saveFile: (options) => ipcRenderer.invoke('save-file', options),
  saveExistingFile: (options) => ipcRenderer.invoke('save-existing-file', options),
  openFile: (options) => ipcRenderer.invoke('open-file', options),
  // 监听从命令行传入的文件
  onOpenFilesFromCommandLine: (callback) => {
    ipcRenderer.on('open-files-from-command-line', (event, files) => {
      callback(files)
    })
  }
})
