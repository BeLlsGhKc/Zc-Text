const { app, BrowserWindow, Menu } = require('electron')
const path = require('path')

// 禁用硬件加速（可选，减少资源占用）
// app.disableHardwareAcceleration()

let mainWindow

function createWindow() {
  mainWindow = new BrowserWindow({
    width: 1200,
    height: 800,
    minWidth: 800,
    minHeight: 600,
    icon: path.join(__dirname, 'icon.ico'),
    webPreferences: {
      preload: path.join(__dirname, 'preload.js'),
      nodeIntegration: false,
      contextIsolation: true
    },
    // 隐藏默认菜单栏
    autoHideMenuBar: true,
    // 窗口标题
    title: 'Zc-Text',
    // 背景色
    backgroundColor: '#eef3fb'
  })

  // 加载 HTML 文件
  mainWindow.loadFile('index.html')

  // 移除默认菜单
  Menu.setApplicationMenu(null)

  // 窗口关闭时触发
  mainWindow.on('closed', () => {
    mainWindow = null
  })
}

// Electron 完成初始化后创建窗口
app.whenReady().then(() => {
  createWindow()

  // macOS: 点击 dock 图标时重新创建窗口
  app.on('activate', () => {
    if (BrowserWindow.getAllWindows().length === 0) {
      createWindow()
    }
  })
})

// 所有窗口关闭时退出（macOS 除外）
app.on('window-all-closed', () => {
  if (process.platform !== 'darwin') {
    app.quit()
  }
})
