const { app, BrowserWindow, Menu, dialog, ipcMain } = require('electron')
const path = require('path')
const fs = require('fs')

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

// IPC: 打开文件对话框
ipcMain.handle('open-file', async (event, { filters } = {}) => {
  const { canceled, filePaths } = await dialog.showOpenDialog(mainWindow, {
    properties: ['openFile', 'multiSelections'],
    filters: filters || [
      { name: '所有文件', extensions: ['*'] }
    ]
  })

  if (canceled || !filePaths.length) return { canceled: true }

  try {
    const results = filePaths.map(fp => ({
      name: fp.split(/[/\\]/).pop(),
      content: fs.readFileSync(fp, 'utf-8'),
      path: fp
    }))
    return { canceled: false, files: results }
  } catch (err) {
    return { canceled: true, error: err.message }
  }
})

// IPC: 保存文件对话框 + 写入
ipcMain.handle('save-file', async (event, { defaultName, content }) => {
  const { canceled, filePath } = await dialog.showSaveDialog(mainWindow, {
    defaultPath: defaultName || 'note.html',
    filters: [
      { name: 'HTML 文件', extensions: ['html', 'htm'] },
      { name: '所有文件', extensions: ['*'] }
    ]
  })

  if (canceled || !filePath) return { canceled: true }

  try {
    fs.writeFileSync(filePath, content, 'utf-8')
    return { canceled: false, filePath }
  } catch (err) {
    return { canceled: true, error: err.message }
  }
})

// IPC: 直接写回已打开的原文件
ipcMain.handle('save-existing-file', async (event, { filePath, content }) => {
  if (!filePath) return { canceled: true, error: '缺少文件路径' }

  try {
    fs.writeFileSync(filePath, content, 'utf-8')
    return { canceled: false, filePath }
  } catch (err) {
    return { canceled: true, error: err.message }
  }
})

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
